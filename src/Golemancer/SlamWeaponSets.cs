using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Mechanics;

namespace Golemancer
{
    // The inventory exposes HandsEquipmentSets. The attack command uses the separate
    // polymorph primary hand followed by AdditionalLimbs. Never equip a donor in those slots.
    public sealed class SlamWeaponSets : UnitBuffComponentDelegate, IUnitEquipmentHandler,
        IGlobalSubscriber, ITickEachRound, IInitiatorRulebookHandler<RuleAttackWithWeapon>,
        IInitiatorRulebookHandler<RuleCalculateAttacksCount>, IInitiatorRulebookHandler<RuleCalculateAttacksCountLimbs>
    {
        public string MaterialKey;

        // Vanilla Weapons/Enchantments/*.jbp. Unique on-hit and attack-count effects require
        // separate review before admission. A unique item may still carry these ordinary properties.
        static readonly HashSet<string> Standard = new HashSet<string>
        {
            "30f90becaaac51f41bf56641966c4121", // Flaming
            "421e54078b7719d40915ce0672511d0b", // Frost
            "7bda5277d36ad114f9f9fd21d0dab658", // Shock
            "633b38ff1d11de64a91d490c683ab1c8", // Corrosive
            "690e762f7704e1f4aa1ac69ef0ce6a96", // Thundering
            "3f032a3cd54e57649a0cdad0434bf221", // FlamingBurst
            "564a6924b246d254c920a7c44bf2a58b", // IcyBurst
            "914d7ee77fb09d846924ca08bccee0ff", // ShockingBurst
            "0cf34703e67e37b40905845ca14b1380", // CorrosiveBurst
            "83bd616525288b34a8f34976b2759ea1", // ThunderingBurst
            "28a9964d81fedae44bae3ca45710c140", // Holy
            "d05753b8df780fc4bb55b318f06af453", // Unholy
            "57315bc1e1f62a741be0efde688087e9", // Anarchic
            "0ca43051edefcad4b9b2240aa36dc8d4", // Axiomatic
            "102a9c8c9b7a75e4fb5844e79deaf4c0", // Keen
            "47857e1a5a3ec1a46adf6491b1423b4f", // GhostTouch
            "66e9e299c9002ea4bb65b6f300e43770", // BrilliantEnergy
            "a36ad92c51789b44fa8a1c5c116a1328", // Agile
            "ee71cc8848219c24b8418a628cc3e2fa", // BaneAberration
            "78cf9fabe95d3934688ea898c154d904", // BaneAnimal
            "73d30862f33cc754bb5a5f3240162ae6", // BaneConstruct
            "e5cb46a0a658b0a41854447bea32d2ee", // BaneDragon
            "b6948040cdb601242884744a543050d4", // BaneFey
            "a286a93eaeee466db974ad2c3d450624", // BaneHumanoid
            "dcecb5f2ffacfd44ead0ed4f8846445d", // BaneHumanoidGiant
            "c4b9cce255d1d6641a6105a255934e2e", // BaneHumanoidReptilian
            "97d477424832c5144a9413c64d818659", // BaneMagicalBeast
            "c5f84a79ad154c84e8d2e9fe0dd49350", // BaneMonstrousHumanoid
            "234177d5807909f44b8c91ed3c9bf7ac", // BaneOutsiderChaotic
            "20ba9055c6ae1e44ca270c03feacc53b", // BaneOutsiderEvil
            "a876de94b916b7249a77d090cb9be4f3", // BaneOutsiderGood
            "3a6f564c8ea2d1941a45b19fa16e59f5", // BaneOutsiderLawful
            "4e30e79c500e5af4b86a205cc20436f2", // BaneOutsiderNeutral
            "0b761b6ed6375114d8d01525d44be5a9", // BanePlant
            "eebb4d3f20b8caa43af1fed8f2773328", // BaneUndead
            "c3428441c00354c4fabe27629c6c64dd", // BaneVermin
        };
        static readonly HashSet<string> Enhancement = new HashSet<string>
        {
            "d42fc23b92c640846ac137dc26e000d4", // Enhancement1
            "eb2faccc4c9487d43b3575d7e77ff3f5", // Enhancement2
            "80bb8a737579e35498177e1e3c75899b", // Enhancement3
            "783d7d496da6ac44f9511011fc5f1979", // Enhancement4
            "bdba267e951851449af552aa9f9e3992", // Enhancement5
            "0326d02d2e24d254a9ef626cc7a3850f", // Enhancement6
            "f8125dcb57d3463a9a039e4631204cbe", // Enhancement7
            "b337af3a2c2a46d0bd0683e983f9d94e", // Enhancement8
        };

        // Native temporary enchantments have Stack=true. Mirror their ordinary counterpart
        // so a weapon set supplies just its single highest enhancement.
        static readonly Dictionary<string, string> Temporary = new Dictionary<string, string>
        {
            { "d704f90f54f813043a525f304f6c0050", "d42fc23b92c640846ac137dc26e000d4" },
            { "9e9bab3020ec5f64499e007880b37e52", "eb2faccc4c9487d43b3575d7e77ff3f5" },
            { "d072b841ba0668846adeb007f623bd6c", "80bb8a737579e35498177e1e3c75899b" },
            { "6a6a0901d799ceb49b33d4851ff72132", "783d7d496da6ac44f9511011fc5f1979" },
            { "746ee366e50611146821d61e391edf16", "bdba267e951851449af552aa9f9e3992" },
        };

        protected override void OnActivate() { Refresh(); }
        protected override void OnPostLoad() { Refresh(); }
        public void OnNewRound() { Refresh(); }
        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { if (evt.Initiator == Owner) Refresh(); }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt) { }

        public void OnEventAboutToTrigger(RuleCalculateAttacksCount evt) { }
        public void OnEventDidTrigger(RuleCalculateAttacksCount evt)
        {
            if (evt.Initiator != Owner || Owner.Body.PrimaryHand.MaybeItem?.Blueprint != Materials.SlamOf(MaterialKey)) return;
            LimitToOne(evt.Result.PrimaryHand);
        }

        public void OnEventAboutToTrigger(RuleCalculateAttacksCountLimbs evt) { }
        public void OnEventDidTrigger(RuleCalculateAttacksCountLimbs evt)
        {
            if (evt.Initiator != Owner) return;
            var slam = Materials.SlamOf(MaterialKey);
            for (int i = 0; i < evt.Slots.Count; i++)
                if (evt.Slots[i].MaybeItem?.Blueprint == slam) LimitToOne(evt.AttacksCounts[i]);
        }

        // Each set contributes at most one attack. Keep a filtered-out attack at zero.
        static void LimitToOne(RuleCalculateAttacksCount.AttacksCount count)
        {
            if (count.AdditionalAttacks + count.PenalizedAttacks + count.HasteAttacks <= 1) return;
            count.AdditionalAttacks = 1;
            count.PenalizedAttacks = 0;
            count.HasteAttacks = 0;
        }

        public void HandleEquipmentSlotUpdated(ItemSlot slot, ItemEntity previousItem)
        {
            if (slot is HandSlot && ReferenceEquals(slot.Owner.Unit, Owner)) Refresh();
        }

        void Refresh()
        {
            Apply(Owner, MaterialKey, Context);
        }

        internal static void Apply(UnitEntityData pet, string key, MechanicsContext context)
        {
            var body = pet.Body;
            if (body == null || body.IsInitializing || !body.IsPolymorphed) return;
            var primary = body.PrimaryHand.MaybeItem as ItemEntityWeapon;
            var slam = Materials.SlamOf(key);
            // During a material transition the old and new components can both receive events.
            if (primary == null || !ReferenceEquals(primary.Blueprint, slam)) return;
            var sets = body.HandsEquipmentSets;
            if (sets == null || sets.Count != 4 || context == null)
                throw new InvalidOperationException("Golemancer: missing slam weapon sets or material context");
            Place(primary, sets[0], context);
            int index = 1;
            foreach (var limb in body.AdditionalLimbs)
            {
                var weapon = limb.MaybeItem as ItemEntityWeapon;
                if (weapon == null || !ReferenceEquals(weapon.Blueprint, slam)) continue;
                if (index == sets.Count) throw new InvalidOperationException("Golemancer: too many material slams");
                Place(weapon, sets[index++], context);
            }
        }

        static void ReadWeapon(ItemEntityWeapon source, HashSet<BlueprintItemEnchantment> wanted,
            ref BlueprintItemEnchantment best, ref int highest)
        {
            if (source == null) return;
            foreach (var bp in source.Blueprint.Enchantments.Concat(source.Enchantments.Select(f => f.Blueprint)))
            {
                string id = bp.AssetGuid.ToString();
                if (Standard.Contains(id)) wanted.Add(bp);
                var candidate = bp;
                if (Temporary.TryGetValue(id, out string ordinary))
                    candidate = WotrClassMod.Common.BlueprintUtil.Get<BlueprintItemEnchantment>(ordinary);
                else if (!Enhancement.Contains(id)) continue;
                var effect = candidate.GetComponent<WeaponEnhancementBonus>();
                if (effect == null || effect.Stack)
                    throw new InvalidOperationException("Golemancer: invalid enhancement blueprint " + bp.name);
                int bonus = effect.EnhancementBonus;
                if (bonus > highest)
                {
                    highest = bonus;
                    best = candidate;
                }
            }
        }

        static void Place(ItemEntityWeapon slam, HandsEquipmentSet set, MechanicsContext context)
        {
            var wanted = new HashSet<BlueprintItemEnchantment>();
            BlueprintItemEnchantment best = null;
            int highest = 0;
            var primary = set.PrimaryHand.MaybeItem as ItemEntityWeapon;
            ReadWeapon(primary, wanted, ref best, ref highest);
            ReadWeapon(primary?.Second, wanted, ref best, ref highest);
            ReadWeapon(set.SecondaryHand.MaybeItem as ItemEntityWeapon, wanted, ref best, ref highest);
            if (best != null) wanted.Add(best);

            var facts = slam.Enchantments.ToArray();
            foreach (var fact in facts)
                if (!Ours(fact, context)) wanted.Remove(fact.Blueprint);
            foreach (var fact in facts)
                if (Ours(fact, context) && !wanted.Remove(fact.Blueprint)) slam.RemoveEnchantment(fact);
            foreach (var bp in wanted)
            {
                var attached = slam.AddEnchantment(bp, context, null);
                if (attached == null || !Ours(attached, context))
                    throw new InvalidOperationException("Golemancer: could not mirror " + bp.name + " on " + slam.UniqueId);
                attached.RemoveOnUnequipItem = true;
            }
        }

        static bool Ours(ItemEnchantment fact, MechanicsContext context)
        {
            return ReferenceEquals(fact.ParentContext, context) ||
                (context.AssociatedBlueprint != null && fact.ParentContext?.AssociatedBlueprint == context.AssociatedBlueprint &&
                 ReferenceEquals(fact.ParentContext.MaybeCaster, context.MaybeCaster));
        }
    }
}
