using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.MVVM._ConsoleView.ServiceWindows.Inventory;
using Kingmaker.UI.MVVM._PCView.ServiceWindows.Inventory;
using Kingmaker.UI.MVVM._VM.ContextMenu;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.AreaEffects;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;
using Newtonsoft.Json;
using WotrClassMod.Common;
using ModContext = WotrClassMod.Common.ModContext;
using static WotrClassMod.Common.BlueprintUtil;

namespace Deathdealer
{
    public sealed class WeaponCoating : EntityPart<ItemEntity>
    {
        [JsonProperty] public string AppliedBy;
        [JsonProperty] public BlueprintAbilityReference Potion;
        [JsonProperty] public AbilityParams Parameters;
        [JsonProperty] public int Remaining;
    }

    // Commands retain their own selection even if the player changes weapons or queues another action.
    public sealed class CoatingSelection : AbilityData
    {
        [JsonProperty] public string BottleId, WeaponId;
        [JsonConstructor] internal CoatingSelection(BlueprintAbility blueprint, UnitDescriptor caster) : base(blueprint,caster) { }
    }

    public sealed class ApplyCoating : AbilityApplyEffect
    {
        public bool Swift;
        public override void Apply(AbilityExecutionContext context, TargetWrapper target)
        {
            if (!(context.Ability is CoatingSelection choice) || choice.BottleId == null) return;
            var owner = context.Caster;
            var weapon = Coating.Weapons(owner).FirstOrDefault(w => w.UniqueId == choice.WeaponId);
            var pack = Game.Instance.Player.Inventory;
            var bottle = pack.Items.FirstOrDefault(i => i.UniqueId == choice.BottleId) ??
                owner.Inventory?.Items.FirstOrDefault(i => i.UniqueId == choice.BottleId);
            choice.BottleId = null;
            Coating.Apply(owner, weapon, bottle, Swift);
        }
    }

    internal static class Coating
    {
        internal const int SwiftLevel = 11;
        internal static BlueprintAbility Standard, Swift;
        internal static BlueprintFeature Training, SwiftTraining;
        static readonly RulebookEvent.CustomDataKey Delivered = new RulebookEvent.CustomDataKey("Deathdealer.WeaponCoating");
        static readonly Func<AbilityData,ItemEntity,AbilityParams> ItemParameters =
            (Func<AbilityData,ItemEntity,AbilityParams>)Delegate.CreateDelegate(typeof(Func<AbilityData,ItemEntity,AbilityParams>),
                typeof(AbilityData).GetMethod("GetParamsFromItem",BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(ItemEntity)},null));
        delegate void ApplyImpact(AbilityExecutionContext context, TargetWrapper target, AbilityApplyEffect effect);
        static readonly ApplyImpact Impact = (ApplyImpact)Delegate.CreateDelegate(typeof(ApplyImpact),
            typeof(AbilityExecutionProcess).GetMethod("DoApplyEffect",BindingFlags.Static|BindingFlags.NonPublic,null,
                new[]{typeof(AbilityExecutionContext),typeof(TargetWrapper),typeof(AbilityApplyEffect)},null));

        // Several harmless native potions (e.g. Good Hope and True Seeing) carry the Harmful targeting flag.
        // Use the contained spell: Wilcer's workshop assigns each crafted bottle its own item GUID.
        const string Enfeeblement = "450af0402422b0b4980d9c2175869612";
        const string Poison = "d797007a142a6c0409a74b064065a15e";
        const string Sickening = "fa3078b9976a5b24caf92e20ee9c0f54";
        static BlueprintBuff enfeeblementBuff, poisonBuff;
        static readonly HashSet<string> NativeEffects = new HashSet<string> {
            "e5af3674bb241f14b9a9f6b0c7dc3d27","65f0b63c45ea82a4f8b8325768a3832d",
            "bd5da98859cf2b3418f6d68ea66cabbe","651110ed4f117a948b41c05c5c7624c0",
            "143775c49ae6b7446b805d3b2e702298","6d490c80598f1d34bb277735b52d52c1",Enfeeblement,Poison,Sickening
        };
        // Native consumable abilities in the installed base game and DLC. Only their contact effects are run.
        const string CorrosionBomb = "b1214cb5ea8446f428f5d66e0a14a88a";
        const string CorrosionArea = "b7d7a7da64ccf3a4cb19c1b5188551ab";
        static readonly HashSet<string> ThrownEffects = new HashSet<string> {
            "7c5cdb61b35d72a40851e6f4171e0e44", // Acid Flask
            "3b3cbf88432eef046afd627d2b67142b", // Concentrated Acid Flask
            "ccecb2d7053d7d149bb1f295f54d1f30", // Alchemist's Fire
            "025d0baa863a21849846bd923b05a76e", // Holy Water
            "638a01423ad982b40ace97315d8c7c7c", // Blinding Bomb
            "3f6c6574339b6fc4390165230e5cf11c", // Stinky Bomb
            "223ebd2422f03e945a00f94926a01c2d", // Stun Bomb
            "b448c1a3b06c6954f9f2fe29959636a1", // Confusion Bomb
            "2f9f553fbeab6b74f95526bb875828b3", // Paralyzing Bomb
            CorrosionBomb
        };
        static AbilityEffectRunAction corrosionContact;

        internal static void Build(Action<int,BlueprintFeatureBase> add)
        {
            var icon = Get<BlueprintAbility>(Rules.Spells[0]).Icon;
            BlueprintAbility Create(string key, bool swift)
            {
                var feature = Blueprints.Feature(key+"Training",icon,key);
                if (swift) SwiftTraining = feature; else Training = feature;
                add(swift ? SwiftLevel : 1,feature);
                var ability = Blueprints.Make<BlueprintAbility>(key, a => {
                    Blueprints.Name(a,key,icon);
                    a.Type = AbilityType.Extraordinary; a.Range = AbilityRange.Personal; a.CanTargetSelf = true;
                    a.ActionType = swift ? UnitCommand.CommandType.Swift : UnitCommand.CommandType.Standard;
                    a.LocalizedDuration = a.LocalizedSavingThrow = NoText();
                });
                AddComponents(ability,new ApplyCoating {Swift=swift});
                return ability;
            }
            Standard = Create("Coat",false);
            Swift = Create("QuickCoat",true);
            enfeeblementBuff = Get<BlueprintBuff>("7dc2c05760ed40a49af10c1ce6ded033"); // RayOfEnfeeblementBuff
            poisonBuff = Get<BlueprintBuff>("ba1ae42c58e228c4da28328ea6b4ae34"); // PoisonBuff
            var onset = Get<BlueprintAbilityAreaEffect>(CorrosionArea).GetComponent<AbilityAreaEffectRunAction>()?.UnitEnter;
            if (onset?.Actions == null || onset.Actions.Length == 0)
                throw new InvalidOperationException("Deathdealer: corrosion bomb contact effect is missing.");
            corrosionContact = new AbilityEffectRunAction { Actions = onset };
            var contactAbility = Blueprints.Make<BlueprintAbility>("CorrosionContact", a => {
                Blueprints.Name(a,"Coat",icon);
                a.LocalizedDuration = a.LocalizedSavingThrow = NoText();
            });
            AddComponents(contactAbility,corrosionContact);
        }

        internal static IEnumerable<ItemEntityWeapon> Weapons(UnitEntityData owner)
        {
            if (owner?.Body == null || !owner.Body.HandsAreEnabled) yield break;
            var primary = owner.Body.PrimaryHand;
            var secondary = owner.Body.SecondaryHand;
            if (primary.Active && primary.MaybeItem is ItemEntityWeapon main && Reactions.IsOrdinaryWeapon(main.Blueprint))
                yield return main;
            if (secondary.Active && secondary.MaybeItem is ItemEntityWeapon off && off != primary.MaybeItem &&
                !off.IsSecondPartOfDoubleWeapon && Reactions.IsOrdinaryWeapon(off.Blueprint)) yield return off;
        }

        internal static BlueprintAbility Delivery(BlueprintAbility spell)
            => spell?.GetComponent<AbilityEffectStickyTouch>()?.TouchDeliveryAbility ?? spell;

        internal static bool Harmful(BlueprintAbility spell)
        {
            if (spell == null) return false;
            if (NativeEffects.Contains(spell.AssetGuid.ToString())) return true;
            // Also accept single-target mod potions whose whole effect directly applies hostile buffs.
            var delivery = Delivery(spell);
            if (!delivery.CanTargetEnemies || delivery.GetComponent<AbilityTargetsAround>() != null) return false;
            var effects = delivery.GetComponents<AbilityApplyEffect>().ToArray();
            if (effects.Length != 1 || !(effects[0] is AbilityEffectRunAction run)) return false;
            var actions = run.Actions?.Actions;
            return actions != null && actions.Length > 0 && actions.All(a =>
                a is ContextActionApplyBuff buff && !buff.ToCaster && buff.Buff?.Harmful == true);
        }

        internal static int Uses(int level, int intelligence, bool swift)
            => swift ? (level >= SwiftLevel ? 1 : 0) : (level >= 1 ? Math.Max(0,intelligence) : 0);

        internal static bool CanCoat(BlueprintItemEquipmentUsable item)
        {
            if (item?.Ability == null) return false;
            return item.Type == UsableItemType.Potion && Harmful(item.Ability) ||
                item.Type == UsableItemType.Other && ThrownEffects.Contains(item.Ability.AssetGuid.ToString());
        }

        internal static int Level(UnitEntityData owner)
        {
            if (Blueprints.Archetype == null || owner?.Descriptor == null) return 0;
            var data = owner.Progression.GetClassData(Blueprints.Slayer);
            return data?.Archetypes.Contains(Blueprints.Archetype) == true ? data.Level : 0;
        }

        static bool Available(UnitEntityData owner, ItemEntity bottle)
        {
            if (!(bottle?.Blueprint is BlueprintItemEquipmentUsable bp) || !CanCoat(bp) ||
                !bottle.IsIdentified || bottle.IsNonRemovable || bottle.Count < 1 || !bottle.IsSpendCharges ||
                bp.RestoreChargesOnRest || bottle.Charges < 1) return false;
            return bottle.Collection != null && (bottle.Collection == owner.Inventory || bottle.Collection == Game.Instance?.Player?.Inventory) &&
                (bottle.HoldingSlot == null || (bottle.HoldingSlot.Owner == owner.Descriptor && bottle.HoldingSlot.CanRemoveItem()));
        }

        internal static void Apply(UnitEntityData owner, ItemEntityWeapon weapon, ItemEntity bottle, bool swift)
        {
            int uses = Uses(Level(owner),owner.Stats.Intelligence.Bonus,swift);
            if (uses == 0 || weapon == null || !Weapons(owner).Contains(weapon) || !Available(owner,bottle)) return;
            var spell = ((BlueprintItemEquipmentUsable)bottle.Blueprint).Ability;
            var parameters = ItemParameters(new AbilityData(spell,owner.Descriptor),bottle);
            var reference = Ref<BlueprintAbilityReference>(spell.AssetGuid.ToString());
            var part = weapon.Ensure<WeaponCoating>();
            var collection = bottle.Collection;
            int before = bottle.Count;
            try { collection.Remove(bottle,1).Dispose(); }
            finally
            {
                if (bottle.Collection != collection || bottle.Count < before)
                {
                    part.AppliedBy = owner.UniqueId; part.Potion = reference;
                    part.Parameters = parameters; part.Remaining = uses;
                }
                else if (part.Remaining == 0) weapon.Remove<WeaponCoating>();
            }
        }

        internal static void OnHit(RuleAttackWithWeaponResolve evt)
        {
            var weapon = evt.AttackWithWeapon?.Weapon;
            if (weapon == null || weapon.Parts == null) return;
            if (weapon.IsSecondPartOfDoubleWeapon) weapon = weapon.MainWeapon;
            var part = weapon?.Get<WeaponCoating>();
            if (part == null || part.Remaining <= 0 || evt.Initiator.UniqueId != part.AppliedBy ||
                evt.AttackRoll == null || evt.AttackRoll.IsFake || !evt.AttackRoll.IsHit ||
                evt.Target == null || !evt.Initiator.IsEnemy(evt.Target) || Level(evt.Initiator)==0 ||
                evt.TryGetCustomData(Delivered,out bool used) && used) return;
            var bp = Delivery(part.Potion.Get());
            var effect = bp?.AssetGuid.ToString() == CorrosionBomb ? corrosionContact : bp?.GetComponent<AbilityEffectRunAction>();
            if (effect == null || part.Parameters == null) throw new InvalidOperationException("Deathdealer: missing coated potion effect.");
            var parameters = part.Parameters.Clone();
            evt.SetCustomData(Delivered,true);
            if (--part.Remaining == 0) weapon.Remove<WeaponCoating>();
            if (evt.Target.State.IsDead) return;
            string spellId = bp.AssetGuid.ToString();
            if (spellId == Poison && evt.Target.Buffs.GetBuff(poisonBuff) != null) return;
            var spell = new AbilityData(bp,evt.Initiator.Descriptor) {
                OverrideCasterLevel=parameters.CasterLevel, OverrideSpellLevel=parameters.SpellLevel, OverrideDC=parameters.DC
            };
            if (parameters.Metamagic != 0) { spell.MetamagicData = new MetamagicData(); spell.MetamagicData.Add(parameters.Metamagic); }
            TargetWrapper target = evt.Target;
            var context = spell.CreateExecutionContext(target,parameters);
            context.Recalculate();
            var prior = spellId == Enfeeblement ? evt.Target.Buffs.GetBuff(enfeeblementBuff) : null;
            // Native Replace discards the old roll before it rolls the new save. Capture the signed penalty first.
            int priorPenalty = prior?.Context[AbilitySharedValue.Damage] ?? 0;
            using(context.GetDataScope(target)) Impact(context,target,effect);
            if (priorPenalty < 0) KeepStrongerEnfeeblement(evt.Target,prior,priorPenalty);
        }

        static void KeepStrongerEnfeeblement(UnitEntityData target, Buff prior, int priorPenalty)
        {
            var applied = target.Buffs.GetBuff(enfeeblementBuff);
            if (applied == null || applied == prior || applied.Context[AbilitySharedValue.Damage] <= priorPenalty) return;
            var strength = target.Stats.Strength;
            var modifier = strength.Modifiers.SingleOrDefault(m => m.Source == applied && m.ModDescriptor == Kingmaker.Enums.ModifierDescriptor.NegativeEnergyPenalty);
            if (modifier == null) return; // Suppressed buffs have no active Strength modifier.
            applied.Context[AbilitySharedValue.Damage] = priorPenalty;
            modifier.ModValue = priorPenalty;
            strength.UpdateValue();
        }

        internal static IEnumerator<ContextMenuCollectionEntity> Options(IEnumerator<ContextMenuCollectionEntity> original,
            UnitEntityData owner, ItemEntity bottle)
        {
            using (original) while (original.MoveNext()) yield return original.Current;
            var level = Level(owner);
            if (level == 0 || !Available(owner,bottle)) yield break;
            foreach(var weapon in Weapons(owner))
            foreach(var ability in new[]{Standard,Swift})
            {
                int uses = Uses(level,owner.Stats.Intelligence.Bonus,ability == Swift);
                if (uses == 0) continue;
                var label = string.Format(Strings.Resolve(ModContext.StringPrefix+"coat.choice"),ability.Name,weapon.Name,uses);
                yield return new ContextMenuCollectionEntity(label,() => {
                    if (Game.Instance.SelectionCharacter.CurrentSelectedCharacter != owner || !Available(owner,bottle) ||
                        !Weapons(owner).Contains(weapon)) return;
                    var cast = new CoatingSelection(ability,owner.Descriptor) {BottleId=bottle.UniqueId,WeaponId=weapon.UniqueId};
                    owner.Commands.Run(UnitUseAbility.CreateCastCommand(cast,owner));
                },true);
            }
        }
    }

    // Progression does not normally revisit levels already completed in older saves.
    public sealed class CoatingProgression : UnitFactComponentDelegate, IAreaHandler
    {
        public void OnAreaBeginUnloading() { }
        public void OnAreaDidLoad()
        {
            int level = Coating.Level(Owner);
            if (level < 1) return;
            void Grant(BlueprintFeature feature, int at)
            {
                if (level >= at && !Owner.HasFact(feature))
                    Owner.Progression.Features.AddFeature(feature,null).SetSource(Blueprints.Slayer.Progression,at);
            }
            Grant(Coating.Training,1);
            Grant(Coating.SwiftTraining,Coating.SwiftLevel);
        }
    }

    [HarmonyPatch(typeof(ContextMenuCollection),nameof(ContextMenuCollection.GetEnumerator))]
    static class PotionMenu
    {
        static void Postfix(List<ContextMenuCollectionEntity> ___m_Entities, ref IEnumerator<ContextMenuCollectionEntity> __result)
        {
            foreach(var entry in ___m_Entities)
            {
                var slot = entry?.Command?.Target;
                var item = slot is InventorySlotView bag ? bag.Item : slot is InventoryEquipSlotView equipment ? equipment.Item : null;
                if (!(item?.Blueprint is BlueprintItemEquipmentUsable bp) ||
                    (bp.Type != UsableItemType.Potion && bp.Type != UsableItemType.Other)) continue;
                var actor = Game.Instance?.SelectionCharacter?.CurrentSelectedCharacter;
                if (actor != null) __result = Coating.Options(__result,actor,item);
                return;
            }
        }
    }

    [HarmonyPatch(typeof(ItemEntity), nameof(ItemEntity.CanBeMerged), typeof(ItemEntity))]
    static class CoatedWeaponStacking
    {
        static void Postfix(ItemEntity __instance, ItemEntity __0, ref bool __result)
        {
            if (__result && (HasCoating(__instance) || HasCoating(__0))) __result = false;
        }

        static bool HasCoating(ItemEntity item) =>
            item is ItemEntityWeapon weapon && weapon.Parts != null && weapon.Get<WeaponCoating>()?.Remaining > 0;
    }

    [HarmonyPatch(typeof(ItemEntity),nameof(ItemEntity.Name),MethodType.Getter)]
    static class CoatedWeaponName
    {
        static void Postfix(ItemEntity __instance, ref string __result)
        {
            if (!(__instance is ItemEntityWeapon weapon) || weapon.Parts == null) return;
            var part = weapon.Get<WeaponCoating>();
            if (part?.Remaining > 0 && part.Potion?.Get() is BlueprintAbility spell)
                __result += " (" + string.Format(Strings.Resolve(ModContext.StringPrefix+"coat.remaining"),spell.Name,part.Remaining) + ")";
        }
    }
}
