using System;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json;
using UnityEngine;
using WotrClassMod.Common;

namespace DivineVessel
{
    public sealed class ChannelState : UnitPart
    {
        [JsonProperty] public bool SwiftReady, SwiftUsed;
        [JsonProperty] public string TargetId, AreaId;
        [JsonProperty] public Vector3? Ground;
        [NonSerialized] internal AbilityData PendingPayment;

        internal void ClearTarget() { TargetId = AreaId = null; Ground = null; }
    }

    public sealed class ChangeChannelFocus : AbilityApplyEffect
    {
        public bool IsActionBarSelectionActive(AbilityData ability)
        {
            var owner = ability.Caster.Unit;
            var state = owner.Get<ChannelState>();
            if (PrepareSwift) return owner.IsInCombat && state?.SwiftReady == true;
            if (state?.AreaId == null || Game.Instance?.CurrentlyLoadedArea?.AssetGuid.ToString() != state.AreaId) return false;
            return state.Ground.HasValue || (state.TargetId != null &&
                VesselChannel.MarkedTarget(owner, state.TargetId) != null);
        }

        public bool PrepareSwift;
        public override void Apply(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context.Caster;
            var state = caster.Ensure<ChannelState>();
            if (PrepareSwift)
            {
                if (caster.IsInCombat && !state.SwiftUsed) state.SwiftReady = !state.SwiftReady;
                return;
            }
            state.ClearTarget();
            if (target == null || target.Unit == caster) return;
            state.AreaId = Game.Instance.CurrentlyLoadedArea.AssetGuid.ToString();
            if (target.Unit != null) state.TargetId = target.Unit.UniqueId;
            else state.Ground = target.Point;
        }
    }

    public sealed class VesselChannel : UnitFactComponentDelegate, IResourceAmountBonusHandler,
        IInitiatorRulebookHandler<RuleCastSpell>, IUnitCombatHandler
    {
        const SpellDescriptor Channels = SpellDescriptor.ChannelPositiveHeal | SpellDescriptor.ChannelPositiveHarm |
            SpellDescriptor.ChannelNegativeHeal | SpellDescriptor.ChannelNegativeHarm;

        internal static bool IsChannel(AbilityData data)
        {
            if (data == null || Blueprints.Pool == null) return false;
            return Blueprints.Channels.Contains(data.Blueprint) || (data.Blueprint.GetComponents<AbilityResourceLogic>().Any(r => r.RequiredResource == Blueprints.Pool) &&
                (data.SpellDescriptor & Channels) != 0);
        }

        internal static bool IsVesselChannel(AbilityData data)
            => IsChannel(data) && SpellbookGuards.Vessel(data.Caster?.Unit);

        internal static UnitEntityData MarkedTarget(UnitEntityData caster, string id) =>
            Game.Instance.State.Units.FirstOrDefault(u => u.UniqueId == id && u.IsInGame && (!u.State.IsDead || caster.IsAlly(u)));

        internal static TargetWrapper Focus(UnitEntityData caster, bool allied = false)
        {
            var state = caster.Get<ChannelState>();
            if (state != null && state.AreaId != null && state.AreaId == Game.Instance.CurrentlyLoadedArea?.AssetGuid.ToString())
            {
                if (state.TargetId != null)
                {
                    var marked = MarkedTarget(caster, state.TargetId);
                    if (marked != null) return new TargetWrapper(marked);
                    state.ClearTarget();
                }
                if (state.Ground.HasValue) return new TargetWrapper(state.Ground.Value);
            }
            if (allied) return caster;
            if (!caster.IsInCombat) return null;
            var target = Game.Instance.State.Units.Where(u => u.IsInGame && u.IsInCombat && !u.State.IsDead &&
                caster.IsEnemy(u) && caster.Memory.ContainsVisible(u)).OrderBy(u => caster.SqrDistanceTo(u)).ThenBy(u => u.UniqueId).FirstOrDefault();
            return target == null ? null : new TargetWrapper(target);
        }

        static TargetWrapper SelectedDomainTarget(UnitEntityData caster, Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility spell)
            => Delivery.DomainTarget(caster, spell, Focus(caster, Delivery.UsesAllyFocus(spell)));

        internal static bool CanSendPrepared(UnitEntityData caster)
        {
            var spell = Doctrine.Prepared(caster);
            if (spell == null) return true;
            if (!Doctrine.Memory(caster).LowerDomain) return Delivery.CanDeliver(caster, spell, Focus(caster));
            return !Doctrine.Payload(caster).Any(entry => entry.nativeDomain) || SelectedDomainTarget(caster, spell) != null;
        }

        public void CalculateMaxResourceAmount(BlueprintAbilityResource resource, ref int bonus)
        {
            if (resource != Blueprints.Pool) return;
            int levelBonus = Owner.Progression.GetClassLevel(Blueprints.Cleric);
            int baseUses = 3 + Owner.Stats.Charisma.BonusWithoutTemp;
            bonus += Math.Max(levelBonus, 1 - baseUses);
        }

        public void OnEventAboutToTrigger(RuleCastSpell evt)
        {
            if (!IsChannel(evt.Spell) || evt.IsDuplicateSpellApplied) return;
            if (!CanSendPrepared(Owner)) evt.ForceFail = true;
        }

        public void OnEventDidTrigger(RuleCastSpell evt)
        {
            if (!IsChannel(evt.Spell) || !evt.Success || evt.Result == null || evt.IsDuplicateSpellApplied || evt.IsCutscene) return;
            var state = Owner.Ensure<ChannelState>();
            if (state.SwiftReady && SwiftEligible(evt.Spell))
            {
                state.SwiftReady = false;
                state.SwiftUsed = true;
            }
            state.PendingPayment = Doctrine.Prepared(Owner) != null ? evt.Spell : null;
            var spells = Doctrine.Payload(Owner).ToArray();
            var focus = Focus(Owner);
            var radius = new Feet(Rules.ChannelRadiusFeet).Meters;
            var allies = Game.Instance.State.Units.Where(u => u.IsInGame && !u.Destroyed && Owner.IsAlly(u) &&
                Owner.DistanceTo(u) <= radius + u.Corpulence + Owner.Corpulence).Concat(new[]{ Owner }).Distinct().ToArray();
            foreach (var entry in spells)
            {
                if (entry.nativeDomain)
                {
                    var target = SelectedDomainTarget(Owner, entry.spell);
                    if (target != null) Delivery.CastDomain(Owner, entry.spell, entry.tier, target);
                }
                else if (Delivery.CanDeliver(Owner, entry.spell, focus))
                    Delivery.Cast(Owner, entry.spell, entry.tier, allies, focus);
            }
            Faith.Apply(Owner, allies.Where(u => !u.State.IsDead).ToArray(), focus?.Unit, evt.Context);
        }

        internal static bool SwiftEligible(AbilityData data) =>
            data.Caster.Unit.IsInCombat && data.Caster.Unit.Progression.GetClassLevel(Blueprints.Cleric) >= 20 &&
            (data.Blueprint == Blueprints.HealLiving || data.Blueprint == Blueprints.HealUndead);

        public void HandleUnitJoinCombat(UnitEntityData unit)
        {
            if (unit != Owner) return;
            var state = unit.Ensure<ChannelState>();
            state.SwiftReady = state.SwiftUsed = false;
        }
        public void HandleUnitLeaveCombat(UnitEntityData unit)
        {
            if (unit != Owner) return;
            var state = unit.Get<ChannelState>();
            if (state == null) return;
            state.SwiftReady = false;
            state.PendingPayment = null;
            state.ClearTarget();
        }
    }

    [HarmonyPatch(typeof(AbilityResourceLogic), nameof(AbilityResourceLogic.CalculateCost))]
    internal static class UpperChannelCost
    {
        static void Postfix(AbilityResourceLogic __instance, AbilityData __0, ref int __result)
        {
            if (__instance.RequiredResource == Blueprints.Pool && VesselChannel.IsVesselChannel(__0) && Doctrine.HasUpper(__0.Caster.Unit)) __result++;
        }
    }

    // UnitUseAbility spends the original ability after RuleCastSpell has returned. Keep the
    // selected greater spell through that native payment so both availability and spending see its cost.
    [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.Spend))]
    internal static class FinishUpperPayment
    {
        static void Postfix(AbilityData __instance)
        {
            if (!VesselChannel.IsVesselChannel(__instance)) return;
            var caster = __instance.Caster.Unit;
            var state = caster.Get<ChannelState>();
            if (state?.PendingPayment != __instance) return;
            state.PendingPayment = null;
            Doctrine.ClearPreparation(caster);
        }
    }

    [HarmonyPatch(typeof(AbilityData), "get_CanBeCastByCaster")]
    internal static class ChannelTargetAvailable
    {
        static void Postfix(AbilityData __instance, ref bool __result)
        {
            if (__result && VesselChannel.IsVesselChannel(__instance)) __result = VesselChannel.CanSendPrepared(__instance.Caster.Unit);
        }
    }

    [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.GetUnavailableReason))]
    internal static class ChannelTargetReason
    {
        static void Postfix(AbilityData __instance, ref string __result)
        {
            if (VesselChannel.IsVesselChannel(__instance) && !VesselChannel.CanSendPrepared(__instance.Caster.Unit))
                __result = Strings.L("MissingTarget").ToString();
        }
    }

    [HarmonyPatch(typeof(AbilityData), "get_ActionType")]
    internal static class SwiftChannelAction
    {
        static void Postfix(AbilityData __instance, ref UnitCommand.CommandType __result)
        {
            if (__result != UnitCommand.CommandType.Standard || !VesselChannel.IsVesselChannel(__instance)) return;
            var state = __instance.Caster.Unit.Get<ChannelState>();
            if (state?.SwiftReady == true && !state.SwiftUsed && VesselChannel.SwiftEligible(__instance)) __result = UnitCommand.CommandType.Swift;
        }
    }
}
