using HarmonyLib;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;

namespace GreySeer
{
    internal static class Weapons
    {
        internal static bool IsStaff(ItemEntity item)
        {
            return item is ItemEntityWeapon weapon && weapon.Blueprint.IsMelee && weapon.Blueprint.Category == WeaponCategory.Quarterstaff;
        }

        internal static HandSlot StrikeHand(UnitEntityData unit)
        {
            if (unit == null || !unit.Body.HandsAreEnabled) return null;
            var first = unit.Body.PrimaryHand;
            var second = unit.Body.SecondaryHand;
            if (!first.Active || !second.Active) return null;
            var a = first.MaybeItem as ItemEntityWeapon;
            var b = second.MaybeItem as ItemEntityWeapon;
            if (IsStaff(b) && WeaponChoices.Matches(unit, a)) return first;
            if (IsStaff(a) && WeaponChoices.Matches(unit, b) && !b.Blueprint.IsTwoHanded) return second;
            return null;
        }
    }

    [HarmonyPatch(typeof(ItemEntityWeapon), nameof(ItemEntityWeapon.CanTakeOneHand))]
    internal static class StaffGrip
    {
        static void Postfix(ItemEntityWeapon __instance, UnitEntityData unit, ref bool __result)
        {
            if (__result || unit == null || Blueprints.Training == null) return;
            var bp = __instance.Blueprint;
            if (bp == null)
            {
                WotrClassMod.Common.ModContext.LogError("Grey Seer: weapon has no blueprint: " + __instance.UniqueId);
                return;
            }
            if (!bp.IsTwoHanded || !bp.IsMelee || !unit.Descriptor.HasFact(Blueprints.Training)) return;
            if (Weapons.IsStaff(__instance))
            {
                __result = true;
                return;
            }
            if (HeavyGripPreview.WithOffHandStaff(unit, __instance) && WeaponChoices.Matches(unit, __instance))
                __result = true;
        }
    }

    // Native inventory checks both grips before inserting either item. Scope the prospective
    // pair to that query, including inactive equipment sets and nested UI previews.
    [HarmonyPatch]
    static class HeavyGripPreview
    {
        internal struct Pair
        {
            internal UnitDescriptor Owner;
            internal ItemEntityWeapon Incoming, Main;
        }
        [System.ThreadStatic] static Pair pending;

        static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(ItemSlot), nameof(ItemSlot.CanInsertItem));
            yield return AccessTools.DeclaredMethod(typeof(HandSlot), nameof(HandSlot.IsItemSupported));
            yield return AccessTools.DeclaredMethod(typeof(HandsEquipmentSet), nameof(HandsEquipmentSet.GetSuitableSlot));
        }

        internal static bool WithOffHandStaff(UnitEntityData unit, ItemEntityWeapon weapon)
        {
            if (pending.Owner == unit.Descriptor && (pending.Incoming == weapon || pending.Main == weapon))
                return pending.Main == weapon;
            var hand = weapon.HoldingSlot as HandSlot;
            return hand != null && hand.Owner == unit.Descriptor && hand.IsPrimaryHand && Weapons.IsStaff(hand.PairSlot.MaybeItem);
        }

        static void Prefix(object __instance, ItemEntity __0, out Pair __state)
        {
            __state = pending;
            pending = default;
            if (Blueprints.Training == null || !(__0 is ItemEntityWeapon weapon) || weapon.Blueprint == null ||
                !weapon.Blueprint.IsMelee || (!Weapons.IsStaff(weapon) && !weapon.Blueprint.IsTwoHanded)) return;
            var slot = __instance as HandSlot;
            var set = __instance as HandsEquipmentSet;
            var owner = slot?.Owner ?? set?.PrimaryHand.Owner;
            if (owner == null || !owner.HasFact(Blueprints.Training)) return;
            pending.Owner = owner;
            pending.Incoming = weapon;
            if (set != null)
            {
                // Auto-equip a staff to the free off hand when the chosen heavy weapon is already held.
                if (Weapons.IsStaff(weapon)) pending.Main = set.PrimaryHand.MaybeItem as ItemEntityWeapon;
                return;
            }
            if (slot.IsPrimaryHand && Weapons.IsStaff(slot.PairSlot.MaybeItem))
                pending.Main = weapon;
            else if (!slot.IsPrimaryHand && Weapons.IsStaff(weapon))
                pending.Main = slot.PairSlot.MaybeItem as ItemEntityWeapon;
        }

        static void Finalizer(Pair __state) { pending = __state; }
    }

    public class HeavyGripPenalty : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleCalculateAttackBonusWithoutTarget>
    {
        // GiantWeaponWielderFeature applies this modifier per attacking weapon.
        const int GiantWeaponAttackPenalty = -2;

        public void OnEventAboutToTrigger(RuleCalculateAttackBonusWithoutTarget evt)
        {
            var weapon = evt.Weapon;
            if (weapon == null || !weapon.Blueprint.IsTwoHanded || Weapons.IsStaff(weapon) ||
                Weapons.StrikeHand(Owner)?.MaybeItem != weapon || weapon.HoldInTwoHands ||
                Owner.Descriptor.HasFact(Blueprints.GiantWeaponWielder)) return;
            evt.AddModifier(GiantWeaponAttackPenalty, Fact, ModifierDescriptor.UntypedStackable);
        }

        public void OnEventDidTrigger(RuleCalculateAttackBonusWithoutTarget evt) { }
    }

    public class WeaponAccuracy : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleCalculateAttackBonusWithoutTarget>,
        IInitiatorRulebookHandler<RuleAttackWithWeapon>
    {
        void IRulebookHandler<RuleAttackWithWeapon>.OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
        void IRulebookHandler<RuleAttackWithWeapon>.OnEventDidTrigger(RuleAttackWithWeapon evt) => WandCore.OnHit(Owner, evt);

        public void OnEventAboutToTrigger(RuleCalculateAttackBonusWithoutTarget evt)
        {
            var sword = Weapons.StrikeHand(Owner);
            if (sword == null || evt.Weapon == null ||
                (!ReferenceEquals(evt.Weapon, sword.MaybeItem) && !ReferenceEquals(evt.Weapon, sword.PairSlot.MaybeItem))) return;
            if (!Owner.Progression.IsArchetype(Blueprints.Archetype)) return;
            int level = Owner.Progression.GetClassLevel(Blueprints.Arcanist);
            int delta = Blueprints.Fighter.BaseAttackBonus.GetBonus(level) - Blueprints.Arcanist.BaseAttackBonus.GetBonus(level);
            if (delta != 0) evt.AddModifier(delta, Fact, ModifierDescriptor.UntypedStackable);
        }

        public void OnEventDidTrigger(RuleCalculateAttackBonusWithoutTarget evt) { }
    }
}
