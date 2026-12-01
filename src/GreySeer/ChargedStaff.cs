using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.Utility;
using Newtonsoft.Json;
using UnityEngine;

namespace GreySeer
{
    public sealed class ChargedStaff : UnitFactComponentDelegate<ChargedStaff.State>,
        IInitiatorRulebookHandler<RuleAttackWithWeapon>, IRestFinishedHandler, IRemoveItemFromSlotHandler,
        IUnitActiveEquipmentSetHandler, IAreaHandler, IGlobalSubscriber
    {
        public sealed class State
        {
            [JsonProperty] public string StaffId;
            [JsonProperty] public AbilityData Spell;
            [JsonProperty] public AbilityParams Parameters;
            [JsonProperty] public int SlotLevel;

            internal AbilityData GetSpell(UnitEntityData owner)
            {
                if (Spell == null || Spell.Caster == owner.Descriptor) return Spell;
                // Owlcat serializes the spell and its variants, but reattaches the caster
                // and spellbook separately when loading memorized spells.
                var book = owner.Descriptor.GetSpellbook(Blueprints.Arcanist);
                if (book == null) return null;
                for (var entry = Spell; entry != null; entry = entry.ConvertedFrom)
                    entry.PostLoad(book, SlotLevel - (entry.MetamagicData?.SpellLevelCost ?? 0));
                return Spell;
            }
        }

        static bool LoadingSave => Kingmaker.Game.HasInstance && Kingmaker.Game.Instance.IsLoadingSave;

        static void Clear(Buff buff, State charge)
        {
            charge.StaffId = null;
            buff.Remove();
        }

        static bool CheckHands(UnitEntityData owner, Buff buff, State charge)
        {
            // Apply adds the buff before it has paid for and assigned the spell.
            if (charge.StaffId == null) return true;
            var body = owner.Body;
            if (body == null || body.IsInitializing) return true;
            // Check the physical set even when a temporary polymorph hides both weapons.
            var sets = body.HandsEquipmentSets;
            int index = body.CurrentHandEquipmentSetIndex;
            if (sets == null || index < 0 || index >= sets.Count || sets[index] == null) return true;
            var set = sets[index];
            if (set.PrimaryHand.MaybeItem?.UniqueId == charge.StaffId ||
                set.SecondaryHand.MaybeItem?.UniqueId == charge.StaffId) return true;
            Clear(buff, charge);
            return false;
        }

        internal static bool BlocksStorage(UnitEntityData owner)
        {
            var buff = owner.Buffs.GetBuff(StaffStorage.Loaded);
            if (buff == null) return false;
            if (LoadingSave) return true;
            var charge = buff.SelectComponentsWithRuntime<ChargedStaff>().Single().GetData<State>();
            return CheckHands(owner, buff, charge);
        }

        public void HandleItemRemovedFromSlot(ItemSlot slot, ItemEntity item)
        {
            if (slot is HandSlot && slot.Owner?.Unit == Owner && Data.StaffId != null &&
                item?.UniqueId == Data.StaffId && !LoadingSave)
                Clear((Buff)Fact, Data);
        }

        public void HandleUnitChangeActiveEquipmentSet(UnitDescriptor unit)
        {
            if (unit?.Unit == Owner && !LoadingSave) CheckHands(Owner, (Buff)Fact, Data);
        }

        public void OnAreaBeginUnloading() { }
        public void OnAreaDidLoad() => CheckHands(Owner, (Buff)Fact, Data);

        public void HandleRestFinished(RestStatus status)
        {
            if (status.RestSucceeded) Clear((Buff)Fact, Data);
        }

        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            var staff = StaffStorage.HitStaff(Owner, evt);
            if (Data.StaffId == null || staff == null || staff.UniqueId != Data.StaffId) return;
            evt.SetCustomData(WandCore.Discharged, true);
            var stored = Data;
            var caster = Owner;
            var roll = evt.AttackRoll;
            // Retire the charge before any spell effect can trigger another attack.
            Clear((Buff)Fact, stored);
            var spell = stored.GetSpell(caster);
            if (spell == null || stored.Parameters == null)
            {
                WotrClassMod.Common.ModContext.LogError("Grey Seer: the charged staff lost its saved spell parameters.");
                return;
            }
            Release(spell, stored.Parameters, evt.Target, roll);
        }

        internal static void Release(AbilityData source, AbilityParams parameters, TargetWrapper target, RuleAttackRoll hit,
            TargetWrapper areaCenter = null)
        {
            var sticky = source.Blueprint.StickyTouch;
            // Use one delivery directly. Creating the sticky casting effect would grant a second
            // held charge and, for multiple-touch spells, the remaining touches.
            var spell = sticky == null ? source : new AbilityData(source, sticky.TouchDeliveryAbility);
            if (!source.CanTarget(target) || (sticky != null && !spell.CanTarget(target))) return;
            var context = spell.CreateExecutionContext(areaCenter ?? target, parameters);
            if (sticky != null)
            {
                context.AttackRoll = hit;
                context.Recalculate();
                var effects = spell.Blueprint.GetComponent<AbilityApplyEffect>();
                if (effects == null) throw new InvalidOperationException("Grey Seer: missing touch effect on " + spell.Blueprint.name);
                var delivery = new AbilityDeliveryTarget(target) { AttackRoll = hit };
                using (context.GetDataScope(target)) Impact(context, delivery, effects, null, 0, 0);
                return;
            }
            var projectile = spell.Blueprint.GetComponent<AbilityDeliverProjectile>();
            if (projectile != null && projectile.NeedAttackRoll)
                source.Caster.Unit.Ensure<StaffRayPart>().First.Add(context, hit);
            try { spell.Cast(context); }
            catch { StaffRayPart.Forget(context); throw; }
        }

        internal delegate void ApplyImpact(AbilityExecutionContext context, AbilityDeliveryTarget target,
            AbilityApplyEffect effect, AbilitySelectTarget selector, int layer, int index);
        static readonly ApplyImpact Impact = (ApplyImpact)Delegate.CreateDelegate(typeof(ApplyImpact),
            AccessTools.DeclaredMethod(typeof(Kingmaker.Controllers.AbilityExecutionProcess), "ApplyEffect",
                new[] { typeof(AbilityExecutionContext), typeof(AbilityDeliveryTarget), typeof(AbilityApplyEffect),
                        typeof(AbilitySelectTarget), typeof(int), typeof(int) }));
    }

    public sealed class StaffRayPart : UnitPart
    {
        [NonSerialized] internal readonly Dictionary<AbilityExecutionContext, RuleAttackRoll> First =
            new Dictionary<AbilityExecutionContext, RuleAttackRoll>();

        internal static void Forget(AbilityExecutionContext context)
        {
            var unit = context.MaybeCaster;
            var part = unit?.Get<StaffRayPart>();
            if (part == null || !part.First.Remove(context)) return;
            if (part.First.Count == 0) unit.Remove<StaffRayPart>();
        }
    }

    // Owlcat's outer coroutine numbers projectiles from zero. Each inner coroutine uses
    // context.AttackRoll if supplied, otherwise it makes its own normal ranged touch roll.
    [HarmonyPatch(typeof(AbilityDeliverProjectile), nameof(AbilityDeliverProjectile.Deliver),
        new[] { typeof(AbilityExecutionContext), typeof(Vector3), typeof(TargetWrapper), typeof(BlueprintProjectile), typeof(int), typeof(bool) })]
    static class FirstStaffRay
    {
        static void Postfix(AbilityExecutionContext __0, int __4, ref IEnumerator<AbilityDeliveryTarget> __result)
        {
            if (__4 != 0) return;
            var part = __0.MaybeCaster?.Get<StaffRayPart>();
            if (part == null || !part.First.TryGetValue(__0, out var hit)) return;
            StaffRayPart.Forget(__0);
            __result = Deliver(__result, __0, hit);
        }

        internal static IEnumerator<AbilityDeliveryTarget> Deliver(IEnumerator<AbilityDeliveryTarget> native,
            AbilityExecutionContext context, RuleAttackRoll hit)
        {
            using (native)
            {
                while (true)
                {
                    var old = context.AttackRoll;
                    bool moved;
                    try { context.AttackRoll = hit; moved = native.MoveNext(); }
                    finally { context.AttackRoll = old; }
                    if (!moved) yield break;
                    yield return native.Current;
                }
            }
        }
    }
}
