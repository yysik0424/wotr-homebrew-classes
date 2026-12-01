using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Utility;
using Newtonsoft.Json;
using TurnBased.Controllers;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace ChimeraMonk
{
    internal static class AdvancedMutations
    {
        internal static BlueprintBuff Hook, Slow, Echo;
        internal static bool Boosted(UnitEntityData unit) => Mutagen.Buffs.Any(b => unit.Buffs.HasFact(b));
        internal static bool Hooked(UnitEntityData unit) => Hook != null && unit != null && unit.Buffs.HasFact(Hook);

        internal static void Build()
        {
            Hook = Fab.Buff("ChimeraHooked", Guids.TendonMark, "mut.HookedTendons", false);
            Slow = Fab.Buff("ChimeraHookedSlow", Guids.TendonSlow, "mut.HookedTendons", false);
            AddComponents(Slow, new AddCondition { Condition = UnitCondition.Slowed });
            Echo = Fab.Buff("ChimeraEchoMark", Guids.EchoMark, "mut.EchoOrgan", false);
            AddComponents(Echo, new AddCondition { Condition = UnitCondition.StealthForbidden },
                new AddConditionImmunity { Condition = UnitCondition.Invisible },
                new AddConditionImmunity { Condition = UnitCondition.GreaterInvisibility });
            AddComponents(Mutations.Get("HookedTendons"), new TendonHit());
            AddComponents(Mutations.Get("ShockCartilage"), new CartilageAbsorption());
            var source = Get<BlueprintAbility>(Guids.Game.ScaledFistRedBreath);
            var echo = Ability("EchoOrgan", Guids.EchoAbility, Guids.EchoResource, true);
            var cone = (AbilityDeliverProjectile)CloneBoundary.CopyComponent(source.GetComponent<AbilityDeliverProjectile>(), BlueprintClone.KeepShared);
            SetField(cone, "m_Length", new Feet(ChimeraRules.Dials.EchoFeet));
            AddComponents(echo, cone, new OrganEffect { Reveal = true });
            Grant("EchoOrgan", Guids.EchoResource, echo);
            var gland = Gland(Guids.GlandAbility, false);
            var boostedGland = Gland(Guids.GlandStrongAbility, true);
            Grant("GlandBurst", Guids.GlandResource, gland, boostedGland);
        }

        static BlueprintAbility Gland(string guid, bool boosted)
        {
            var a = Ability("GlandBurst", guid, Guids.GlandResource, false);
            var targets = new AbilityTargetsAround();
            SetField(targets, "m_Radius", new Feet(boosted ? ChimeraRules.Dials.BoostedGlandFeet : ChimeraRules.Dials.GlandFeet));
            SetField(targets, "m_TargetType", TargetType.Enemy);
            SetField(targets, "m_Condition", new ConditionsChecker { Conditions = new Condition[0] });
            var dc = new ContextCalculateAbilityParamsBasedOnClass { StatType = StatType.Wisdom };
            SetField(dc, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Guids.Game.MonkClass));
            AddComponents(a, targets, new GlandState { Boosted = boosted }, dc, new OrganEffect());
            return a;
        }

        static BlueprintAbility Ability(string id, string guid, string resource, bool cone)
        {
            var a = Fab.Ability("Chimera" + id + (guid == Guids.GlandStrongAbility ? "Boosted" : "") + "Ability", guid, "mut." + id, x =>
            {
                x.Type = AbilityType.Supernatural;
                x.ActionType = UnitCommand.CommandType.Standard;
                x.Range = cone ? AbilityRange.Projectile : AbilityRange.Personal;
                x.CanTargetPoint = cone; x.CanTargetSelf = !cone; x.CanTargetEnemies = cone;
                x.CanTargetFriends = false; x.SpellResistance = false;
                x.ShouldTurnToTarget = cone;
                x.Animation = Get<BlueprintAbility>(Guids.Game.ScaledFistRedBreath).Animation;
            });
            var spend = Fab.Comp(new AbilityResourceLogic { Amount = 1 });
            SetField(spend, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(resource));
            SetField(spend, "m_IsSpendResource", true);
            AddComponents(a, spend);
            return a;
        }

        static void Grant(string id, string guid, params BlueprintAbility[] abilities)
        {
            Create<BlueprintAbilityResource>("Chimera" + id + "Resource", guid, r =>
            {
                r.LocalizedName = Strings.L("mut." + id + ".name"); r.LocalizedDescription = Strings.L("mut." + id + ".desc");
                var value = Activator.CreateInstance(FindField(r.GetType(), "m_MaxAmount").FieldType);
                Fab.FillEmpty(value); SetField(value, "BaseValue", ChimeraRules.Dials.OrganDailyUses); SetField(r, "m_MaxAmount", value);
            });
            var resource = new AddAbilityResources { RestoreAmount = true };
            SetField(resource, "m_Resource", Ref<BlueprintAbilityResourceReference>(guid));
            var grant = new AddFacts();
            SetField(grant, "m_Facts", abilities.Select(a => Ref<BlueprintUnitFactReference>(a.AssetGuid.ToString())).ToArray());
            AddComponents(Mutations.Get(id), resource, grant);
        }
    }

    public sealed class GlandState : BlueprintComponent, IAbilityVisibilityProvider, IAbilityCasterRestriction
    {
        public bool Boosted;
        public bool IsAbilityVisible(AbilityData ability) => IsCasterRestrictionPassed(ability.Caster.Unit);
        public bool IsCasterRestrictionPassed(UnitEntityData caster) => AdvancedMutations.Boosted(caster) == Boosted;
        public string GetAbilityCasterRestrictionUIText() => Strings.L("mut.GlandBurst.desc");
    }

    public sealed class OrganEffect : AbilityApplyEffect
    {
        public bool Reveal;
        public override void Apply(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context.Caster;
            var foe = target.Unit;
            if (foe == null || foe.State.IsDead || !caster.IsEnemy(foe)) return;
            bool boosted = AdvancedMutations.Boosted(caster);
            if (Reveal)
            {
                foe.Buffs.AddBuff(AdvancedMutations.Echo, context, new Rounds(boosted ? ChimeraRules.Dials.OrganLongRounds : ChimeraRules.Dials.OrganShortRounds).Seconds);
                return;
            }
            bool saved = context.TriggerRule(new RuleSavingThrow(foe, SavingThrowType.Fortitude, context.Params.DC)).IsPassed;
            if (!saved || boosted)
                foe.Buffs.AddBuff(Get<BlueprintBuff>("4e42460798665fd4cb9173ffa7ada323"), context, new Rounds(saved ? ChimeraRules.Dials.OrganShortRounds : ChimeraRules.Dials.OrganLongRounds).Seconds);
        }
    }

    public sealed class MutationRound { [JsonProperty] public bool Used; }

    public sealed class TendonHit : UnitFactComponentDelegate<MutationRound>, IInitiatorRulebookHandler<RuleAttackWithWeapon>,
        IUnitNewCombatRoundHandler, IUnitCombatHandler
    {
        public void HandleUnitJoinCombat(UnitEntityData unit) { if (unit == Owner) Data.Used = false; }
        public void HandleUnitLeaveCombat(UnitEntityData unit) { if (unit == Owner) Data.Used = false; }
        public void HandleNewCombatRound(UnitEntityData unit) { if (unit == Owner) Data.Used = false; }
        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            var weapon = evt.Weapon?.Blueprint;
            if (Data.Used || weapon == null || !weapon.IsMelee || (!weapon.IsNatural && !weapon.IsUnarmed) ||
                evt.AttackRoll == null || !evt.AttackRoll.IsHit || evt.AttackRoll.IsFake || !Owner.IsEnemy(evt.Target)) return;
            if (CombatController.IsInTurnBasedCombat())
            {
                var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
                if (turn == null || (turn.Rider != Owner && turn.Mount != Owner)) return;
            }
            else if (evt.IsAttackOfOpportunity) return;
            Data.Used = true;
            evt.Target.Buffs.AddBuff(AdvancedMutations.Hook, Owner, new Rounds(ChimeraRules.Dials.OrganShortRounds).Seconds);
            if (AdvancedMutations.Boosted(Owner))
                evt.Target.Buffs.AddBuff(AdvancedMutations.Slow, Owner, new Rounds(ChimeraRules.Dials.OrganShortRounds).Seconds);
        }
    }

    public sealed class CartilageAbsorption : UnitFactComponentDelegate<MutationRound>, ITargetRulebookHandler<RuleCalculateDamage>,
        IUnitNewCombatRoundHandler, IUnitCombatHandler
    {
        public void HandleUnitJoinCombat(UnitEntityData unit) { if (unit == Owner) Data.Used = false; }
        public void HandleUnitLeaveCombat(UnitEntityData unit) { if (unit == Owner) Data.Used = false; }
        public void HandleNewCombatRound(UnitEntityData unit) { if (unit == Owner) Data.Used = false; }
        public void OnEventAboutToTrigger(RuleCalculateDamage evt) { }
        public void OnEventDidTrigger(RuleCalculateDamage evt)
        {
            var hit = evt.ParentRule?.AttackRoll;
            if (Data.Used || evt.ParentRule == null || evt.ParentRule.IsFake || evt.ParentRule.IgnoreDamageReduction ||
                hit == null || hit.IsFake || !hit.IsHit || evt.DamageBundle.Weapon == null) return;
            int budget = Owner.Progression.GetClassLevel(Get<BlueprintCharacterClass>(Guids.Game.MonkClass));
            if (AdvancedMutations.Boosted(Owner)) budget += Math.Max(0, Owner.Stats.Wisdom.Bonus);
            Data.Used = ReducePhysical(evt.CalculatedDamage, budget);
        }

        internal static bool ReducePhysical(IEnumerable<DamageValue> damage, int budget)
        {
            int remaining = budget;
            foreach (var part in damage)
            {
                if (!(part.Source is PhysicalDamage) || part.FinalValue <= 0) continue;
                int absorb = Math.Min(remaining, part.FinalValue);
                part.Source.SetMaximum(part.FinalValue - absorb);
                remaining -= absorb;
                if (remaining == 0) break;
            }
            return remaining < budget;
        }
    }

    [HarmonyPatch(typeof(TurnController), nameof(TurnController.HasFiveFootStep))]
    static class HookedStepAvailable
    {
        static void Postfix(UnitEntityData __0, ref bool __result) { if (__result && AdvancedMutations.Hooked(__0)) __result = false; }
    }

    [HarmonyPatch(typeof(TurnController), nameof(TurnController.GetEnabledFiveFootStep))]
    static class HookedStepEnabled
    {
        static void Postfix(UnitEntityData __0, ref bool __result) { if (__result && AdvancedMutations.Hooked(__0)) __result = false; }
    }
}
