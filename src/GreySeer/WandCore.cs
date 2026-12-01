using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.MVVM._ConsoleView.ServiceWindows.Inventory;
using Kingmaker.UI.MVVM._PCView.ServiceWindows.Inventory;
using Kingmaker.UI.MVVM._VM.ContextMenu;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.Utility;
using Newtonsoft.Json;
using WotrClassMod.Common;

namespace GreySeer
{
    // Like CraftedItemPart, this part is saved on the individual item, including in a backpack.
    public sealed class WandCore : EntityPart<ItemEntity>
    {
        [JsonProperty] public BlueprintAbilityReference Spell;
        [JsonProperty] public AbilityParams Parameters;
        [JsonProperty] public int Remaining;

        internal static readonly RulebookEvent.CustomDataKey Discharged = new RulebookEvent.CustomDataKey("GreySeer.StaffDischarged");
        // Owlcat uses the same calculator for the original wand, including crafted items.
        static readonly Func<AbilityData, ItemEntity, AbilityParams> WandParameters =
            AccessTools.MethodDelegate<Func<AbilityData, ItemEntity, AbilityParams>>(AccessTools.DeclaredMethod(typeof(AbilityData), "GetParamsFromItem"));

        internal static bool CanImplant(UnitEntityData seer, ItemEntityWeapon staff, ItemEntity wand)
        {
            if (staff == null || wand == null || seer == null || Blueprints.Training == null ||
                !seer.HasFact(Blueprints.Training) || staff != StaffStorage.Equipped(seer) || staff.Get<WandCore>() != null ||
                wand.Collection == null || (wand.Collection != seer.Inventory && wand.Collection != Game.Instance?.Player?.Inventory) ||
                (wand.HoldingSlot != null && (wand.HoldingSlot.Owner != seer.Descriptor || !wand.HoldingSlot.CanRemoveItem()))) return false;
            var bp = wand.Blueprint as BlueprintItemEquipmentUsable;
            return bp != null && bp.Type == UsableItemType.Wand && wand.IsIdentified && !wand.IsNonRemovable &&
                wand.IsSpendCharges && !bp.RestoreChargesOnRest && wand.Charges > 0 && bp.Ability != null;
        }

        internal static IEnumerable<BlueprintAbility> Forms(BlueprintAbility root)
        {
            var variants = root.GetComponent<AbilityVariants>();
            return variants == null ? new[] { root } : variants.Variants;
        }

        internal static void Implant(UnitEntityData seer, ItemEntityWeapon staff, ItemEntity wand, BlueprintAbility form)
        {
            if (!CanImplant(seer, staff, wand)) return;
            var root = ((BlueprintItemEquipmentUsable)wand.Blueprint).Ability;
            if (!Forms(root).Contains(form) || !Eligible(form)) return;
            var stats = WandParameters(new AbilityData(form, seer.Descriptor), wand);
            var spell = BlueprintUtil.Ref<BlueprintAbilityReference>(form.AssetGuid.ToString());
            var collection = wand.Collection;
            int count = wand.Count;
            var core = staff.Ensure<WandCore>();
            core.Spell = spell;
            core.Parameters = stats;
            core.Remaining = wand.Charges;
            try
            {
                // Remove exactly one physical wand, even for a stack of identical unused wands.
                var spent = collection.Remove(wand, 1);
                spent.Dispose();
            }
            catch
            {
                // Collection notifications may fail after extraction. Keep the paid-for core in that case.
                if (wand.Collection == collection && wand.Count == count) staff.Remove<WandCore>();
                throw;
            }
        }

        internal static bool Eligible(BlueprintAbility spell)
        {
            return spell != null && (spell.CanTargetEnemies || spell.CanTargetPoint || spell.CanTargetSelf ||
                spell.Range == AbilityRange.Personal);
        }

        internal static TargetWrapper Target(AbilityData spell, UnitEntityData caster, UnitEntityData enemy)
        {
            var bp = spell.Blueprint;
            if (bp.CanTargetPoint) return new TargetWrapper(enemy.Position);
            if (bp.Range == AbilityRange.Personal || !bp.CanTargetEnemies ||
                (bp.EffectOnAlly == AbilityEffectOnUnit.Helpful && bp.EffectOnEnemy != AbilityEffectOnUnit.Harmful))
                return caster;
            return enemy;
        }

        internal static void OnHit(UnitEntityData seer, RuleAttackWithWeapon evt)
        {
            var staff = StaffStorage.HitStaff(seer, evt);
            if (staff == null) return;
            var core = staff.Get<WandCore>();
            if (core == null || core.Remaining <= 0 || evt.TryGetCustomData(Discharged, out bool used) && used) return;
            // The prepared spell handler may run before or after us on the same attack.
            var prepared = seer.Buffs.GetBuff(StaffStorage.Loaded);
            if (prepared != null && prepared.SelectComponentsWithRuntime<ChargedStaff>()
                .Any(c => c.GetData<ChargedStaff.State>().StaffId == staff.UniqueId)) return;

            var bp = core.Spell?.Get();
            if (bp == null || core.Parameters == null) return;
            var parameters = core.Parameters.Clone();
            var spell = new AbilityData(bp, seer.Descriptor) {
                OverrideSpellLevel = parameters.SpellLevel,
                OverrideCasterLevel = parameters.CasterLevel,
                OverrideDC = parameters.DC
            };
            if (parameters.Metamagic != 0)
            {
                spell.MetamagicData = new MetamagicData();
                spell.MetamagicData.Add(parameters.Metamagic);
            }
            var target = Target(spell, seer, evt.Target);
            // Some bursts (Bless, Bane, Haste) normally select a creature as their origin.
            // Validate that native anchor, then center the engine's area selector on the impact.
            var areaCenter = !bp.CanTargetPoint && bp.GetComponent<AbilityTargetsAround>() != null
                ? new TargetWrapper(evt.Target.Position) : null;
            evt.SetCustomData(Discharged, true);
            if (--core.Remaining == 0) staff.Remove<WandCore>();
            ChargedStaff.Release(spell, parameters, target, evt.AttackRoll, areaCenter);
        }
    }

    // Slot views cache their menu when bound. Resolve the item and the selected character when
    // the game enumerates the opened menu, including after a staff swap or a party selection change.
    [HarmonyPatch(typeof(ContextMenuCollection), nameof(ContextMenuCollection.GetEnumerator))]
    static class WandCoreMenu
    {
        static string Label(string key, params object[] values) =>
            string.Format(Strings.Resolve(WotrClassMod.Common.ModContext.StringPrefix + key), values);

        static ItemEntity InventoryItem(List<ContextMenuCollectionEntity> entries)
        {
            // PC menus can be hosted on a child control. Native UseItem / Equip / Unequip
            // commands on both input layouts are bound to the inventory slot that owns the item.
            foreach (var entry in entries)
            {
                var slot = entry?.Command?.Target;
                if (slot is InventorySlotPCView || slot is InventorySlotConsoleView) return ((InventorySlotView)slot).Item;
                if (slot is InventoryEquipSlotPCView || slot is InventoryEquipSlotConsoleView) return ((InventoryEquipSlotView)slot).Item;
            }
            return null;
        }

        static void Postfix(List<ContextMenuCollectionEntity> ___m_Entities, ref IEnumerator<ContextMenuCollectionEntity> __result)
        {
            var item = InventoryItem(___m_Entities);
            if (!(item?.Blueprint is BlueprintItemEquipmentUsable bp) || bp.Type != UsableItemType.Wand) return;
            var seer = Game.Instance.SelectionCharacter.CurrentSelectedCharacter;
            var staff = StaffStorage.Equipped(seer);
            if (!WandCore.CanImplant(seer, staff, item)) return;
            __result = WithWandChoices(__result, seer, staff, item, bp);
        }

        internal static IEnumerator<ContextMenuCollectionEntity> WithWandChoices(IEnumerator<ContextMenuCollectionEntity> original,
            UnitEntityData seer, ItemEntityWeapon staff, ItemEntity item, BlueprintItemEquipmentUsable bp)
        {
            using (original)
                while (original.MoveNext()) yield return original.Current;
            foreach (var form in WandCore.Forms(bp.Ability).Where(WandCore.Eligible))
            {
                var choice = form;
                yield return new ContextMenuCollectionEntity(Label("core.implant", choice.Name, item.Charges, staff.Name),
                    () => {
                        if (Game.Instance.SelectionCharacter.CurrentSelectedCharacter == seer)
                            WandCore.Implant(seer, staff, item, choice);
                    }, true);
            }
        }
    }

    [HarmonyPatch(typeof(ItemEntity), nameof(ItemEntity.Name), MethodType.Getter)]
    static class StaffCoreName
    {
        static void Postfix(ItemEntity __instance, ref string __result)
        {
            if (!(__instance is ItemEntityWeapon staff) || staff.Parts == null) return;
            var core = staff.Get<WandCore>();
            if (core?.Spell?.Get() is BlueprintAbility spell)
                __result += " (" + string.Format(Strings.Resolve(WotrClassMod.Common.ModContext.StringPrefix + "core.remaining"),
                    spell.Name, core.Remaining) + ")";
        }
    }
}
