using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace GreySeer
{
    internal static class StaffStorage
    {
        // Grey Seer design, 2026-11-27. Class level controls the action; actual CL controls capacity.
        internal const int SwiftLevel = 15;
        internal const int ReservoirCost = 1;
        internal static BlueprintAbility Menu, Standard, Swift;
        internal static BlueprintBuff Loaded;

        internal static bool Fits(int slot, int casterLevel) =>
            slot >= 0 && casterLevel > 0 && slot <= casterLevel / 2;

        internal static void Build(UnityEngine.Sprite icon)
        {
            Standard = Ability("Store", Guids.StoreStandard, UnitCommand.CommandType.Standard, icon);
            Swift = Ability("StoreSwift", Guids.StoreSwift, UnitCommand.CommandType.Swift, icon);
            AddComponents(Standard, new StoreStaffSpell());
            AddComponents(Swift, new StoreStaffSpell());
            Menu = Ability("StaffMenu", Guids.StaffMenu, UnitCommand.CommandType.Standard, icon);
            var variants = new AbilityVariants();
            SetField(variants, "m_Variants", new[] { Ref<BlueprintAbilityReference>(Guids.StoreStandard), Ref<BlueprintAbilityReference>(Guids.StoreSwift) });
            AddComponents(Menu, variants, new StaffChargeIndicator());
            Loaded = Create<BlueprintBuff>("GreySeerLoadedStaff", Guids.LoadedStaff, buff => {
                Blueprints.Name(buff, "staffLoaded", icon);
                buff.Stacking = StackingType.Ignore;
                buff.FxOnStart = new Kingmaker.ResourceLinks.PrefabLink();
                EmptyFxOnRemove(buff);
            });
            AddComponents(Loaded, new ChargedStaff());
        }

        static BlueprintAbility Ability(string name, string id, UnitCommand.CommandType action, UnityEngine.Sprite icon)
        {
            return Create<BlueprintAbility>("GreySeer" + name, id, bp => {
                Blueprints.Name(bp, "staffMenu", icon);
                bp.Type = AbilityType.Supernatural;
                bp.Range = AbilityRange.Personal;
                bp.ActionType = action;
                bp.CanTargetSelf = true;
                bp.CanTargetEnemies = bp.CanTargetFriends = bp.CanTargetPoint = false;
                bp.SpellResistance = false;
                bp.LocalizedDuration = bp.LocalizedSavingThrow = NoText();
            });
        }

        internal static ItemEntityWeapon Equipped(UnitEntityData unit)
        {
            if (unit?.Body == null || !unit.Body.HandsAreEnabled) return null;
            foreach (var hand in new[] { unit.Body.PrimaryHand, unit.Body.SecondaryHand })
                if (hand.Active && hand.MaybeItem is ItemEntityWeapon w &&
                    w.Blueprint.Category == WeaponCategory.Quarterstaff && w.Blueprint.IsMelee) return w;
            return null;
        }

        internal static BlueprintAbility ChargeAction(int level) => level >= SwiftLevel ? Swift : Standard;

        internal static ItemEntityWeapon HitStaff(UnitEntityData owner, Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon evt)
        {
            if (evt.Initiator != owner || evt.Target == null || !owner.IsEnemy(evt.Target) ||
                evt.AttackRoll == null || evt.AttackRoll.IsFake || !evt.AttackRoll.IsHit) return null;
            var weapon = evt.Weapon;
            if (weapon == null || !weapon.Blueprint.IsMelee) return null;
            if (Weapons.IsStaff(weapon) && !weapon.IsSecondPartOfDoubleWeapon) return weapon;
            if (!weapon.IsSecondPartOfDoubleWeapon) return null;
            var staff = Equipped(owner);
            return staff != null && staff.Second == weapon ? staff : null;
        }

        // Menu options carry the actual prepared slot (including metamagic), and the selected curse/disease form.
        internal static IEnumerable<AbilityData> Options(AbilityData menu)
        {
            var unit = menu.Caster.Unit;
            var book = menu.Caster.GetSpellbook(Blueprints.Arcanist);
            if (book == null || Equipped(unit) == null || ChargedStaff.BlocksStorage(unit)) yield break;
            var charge = ChargeAction(unit.Progression.GetClassLevel(Blueprints.Arcanist));
            foreach (var source in StorableCantrips(unit, book))
                yield return Option(menu, charge, null, source.Blueprint);
            for (int level = 1; level <= book.MaxSpellLevel; ++level)
            {
                foreach (var slot in book.GetMemorizedSpellSlots(level))
                {
                    var source = slot?.SpellShell;
                    if (source == null || source.IsFromMythicSpellList || !StaffSpellCatalog.Contains(source.Blueprint) ||
                        !source.IsAvailableForCast || !book.CanSpend(source)) continue;
                    var forms = source.Blueprint.GetComponent<AbilityVariants>();
                    if (forms == null)
                    {
                        if (Fits(level, source.CalculateParams().CasterLevel)) yield return Option(menu, charge, slot, source.Blueprint);
                    }
                    else foreach (var form in forms.Variants)
                        if (Fits(level, new AbilityData(source, form).CalculateParams().CasterLevel))
                            yield return Option(menu, charge, slot, form);
                }
            }
        }

        // Arcanist LearnSpells writes to the spellbook. Some grants also put a cantrip in the ability list.
        static IEnumerable<AbilityData> StorableCantrips(UnitEntityData unit, Spellbook book)
        {
            var seen = new HashSet<BlueprintAbility>();
            foreach (var source in book.GetKnownSpells(0).Concat(unit.Abilities.Enumerable.Select(a => a.Data)))
            {
                if (source.Blueprint.IsCantrip && StaffSpellCatalog.Contains(source.Blueprint) &&
                    !source.IsFromMythicSpellList && SpellLink.SlotOfOwnSpell(unit, source) == 0 && seen.Add(source.Blueprint))
                    yield return source;
            }
        }

        // These are the native action-bar spell-selection fields. Owlcat exposes their getters publicly.
        static readonly System.Reflection.PropertyInfo SlotParam = AccessTools.Property(typeof(AbilityData), nameof(AbilityData.ParamSpellSlot));
        static readonly System.Reflection.PropertyInfo FormParam = AccessTools.Property(typeof(AbilityData), nameof(AbilityData.ParamUnitFact));
        static readonly System.Reflection.PropertyInfo IconParam = AccessTools.Property(typeof(AbilityData), nameof(AbilityData.SpellFoolIconOverrideSource));

        static AbilityData Option(AbilityData menu, BlueprintAbility charge, SpellSlot slot, BlueprintAbility form)
        {
            var choice = new AbilityData(menu, charge);
            SlotParam.SetValue(choice, slot, null);
            FormParam.SetValue(choice, form, null);
            IconParam.SetValue(choice, form, null);
            return choice;
        }

        internal static AbilityData Resolve(AbilityData choice) => CheckChoice(choice, out _);

        internal static AbilityData CheckChoice(AbilityData choice, out string reason)
        {
            var unit = choice.Caster.Unit;
            var form = choice.ParamUnitFact as BlueprintAbility;
            reason = "staff.missing";
            if (Equipped(unit) == null) return null;
            reason = "staff.occupied";
            if (ChargedStaff.BlocksStorage(unit)) return null;
            reason = "staff.reservoir";
            if (unit.Descriptor.Resources.GetResourceAmount(Blueprints.Reservoir) < ReservoirCost) return null;
            reason = "staff.choice";
            if (form == null || !unit.HasFact(Blueprints.Training) ||
                choice.Blueprint != ChargeAction(unit.Progression.GetClassLevel(Blueprints.Arcanist))) return null;
            var slot = choice.ParamSpellSlot;
            var book = choice.Caster.GetSpellbook(Blueprints.Arcanist);
            if (book == null) return null;
            var root = slot == null ? StorableCantrips(unit, book).FirstOrDefault(s => s.Blueprint == form) : slot.SpellShell;
            if (root == null || !StaffSpellCatalog.Contains(root.Blueprint) || root.IsFromMythicSpellList) return null;
            var level = SpellLink.SlotOfOwnSpell(unit, root);
            if (level == null || (slot == null && level != 0)) return null;
            reason = "staff.slot";
            if (slot != null && (root.Spellbook == null || !root.Spellbook.IsMemorized(root) ||
                !root.Spellbook.CanSpend(root) || slot.SpellLevel != level)) return null;
            reason = "staff.material";
            if (root.RequireMaterialComponent && !root.HasEnoughMaterialComponent) return null;
            reason = "staff.unavailable";
            if (!root.IsAvailableForCast) return null;
            reason = "staff.choice";
            var variants = root.Blueprint.GetComponent<AbilityVariants>();
            if (variants == null ? form != root.Blueprint : !variants.Variants.Contains(form)) return null;
            var source = variants == null ? root : new AbilityData(root, form);
            reason = "staff.level";
            if (!Fits(level.Value, source.CalculateParams().CasterLevel)) return null;
            reason = null;
            return source;
        }

    }

    [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.Name), MethodType.Getter)]
    static class StaffSpellName
    {
        static void Postfix(AbilityData __instance, ref string __result)
        {
            if (__instance.Blueprint != StaffStorage.Standard && __instance.Blueprint != StaffStorage.Swift) return;
            var slot = __instance.ParamSpellSlot;
            var meta = slot?.SpellShell?.MetamagicData;
            if (meta == null || !meta.NotEmpty) return;
            var names = new List<string>();
            uint remaining = unchecked((uint)meta.MetamagicMask);
            while (remaining != 0)
            {
                uint bit = remaining & (0u - remaining);
                var flag = (Metamagic)bit;
                names.Add(Kingmaker.UI.Common.UIUtilityTexts.GetMetamagicName(flag) ?? flag.ToString());
                remaining ^= bit;
            }
            __result += " (" + slot.SpellLevel + ", " + string.Join(", ", names) + ")";
        }
    }

    [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.GetConversions))]
    static class StaffMenuOptions
    {
        static bool Prefix(AbilityData __instance, ref IEnumerable<AbilityData> __result)
        {
            if (StaffStorage.Menu == null || __instance.Blueprint != StaffStorage.Menu) return true;
            __result = StaffStorage.Options(__instance).ToArray();
            return false;
        }
    }

    [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.GetUnavailableReason))]
    static class StaffFailureMessage
    {
        static void Postfix(AbilityData __instance, ref string __result)
        {
            if (StaffStorage.Standard == null || (__instance.Blueprint != StaffStorage.Standard &&
                __instance.Blueprint != StaffStorage.Swift)) return;
            if (__result != Strings.Resolve(WotrClassMod.Common.ModContext.StringPrefix + "staffRequired")) return;
            StaffStorage.CheckChoice(__instance, out var reason);
            if (reason != null) __result = Strings.Resolve(WotrClassMod.Common.ModContext.StringPrefix + reason);
        }
    }

    public sealed class StoreStaffSpell : AbilityApplyEffect, IAbilityRestriction
    {
        public bool IsAbilityRestrictionPassed(AbilityData ability)
        {
            return StaffStorage.Resolve(ability) != null;
        }

        public string GetAbilityRestrictionUIText() => Strings.Resolve(WotrClassMod.Common.ModContext.StringPrefix + "staffRequired");

        public override void Apply(AbilityExecutionContext context, TargetWrapper target)
        {
            var unit = context.Caster;
            var source = StaffStorage.Resolve(context.Ability);
            if (source == null || target.Unit != unit) return;
            var stats = source.CalculateParams();
            var level = SpellLink.SlotOfOwnSpell(unit, source);
            if (!level.HasValue || !StaffStorage.Fits(level.Value, stats.CasterLevel)) return;
            var staff = StaffStorage.Equipped(unit);
            var buff = unit.Buffs.AddBuff(StaffStorage.Loaded, unit, null);
            if (buff == null) return;
            var resources = unit.Descriptor.Resources;
            bool reserved = false, stored = false;
            try
            {
                var state = buff.SelectComponentsWithRuntime<ChargedStaff>().Single().GetData<ChargedStaff.State>();
                var parameters = stats.Clone();
                var payment = context.Ability.ParamSpellSlot?.SpellShell ?? source;
                if (resources.GetResourceAmount(Blueprints.Reservoir) < StaffStorage.ReservoirCost) return;
                resources.Spend(Blueprints.Reservoir, StaffStorage.ReservoirCost);
                reserved = true;
                if (level.Value > 0 && !payment.Spellbook.Spend(payment)) return;
                payment.SpendMaterialComponent();
                state.Spell = source;
                state.SlotLevel = level.Value;
                state.Parameters = parameters;
                state.StaffId = staff.UniqueId;
                stored = true;
            }
            finally
            {
                if (!stored)
                {
                    buff.Remove();
                    if (reserved) resources.Restore(Blueprints.Reservoir, StaffStorage.ReservoirCost);
                }
            }
        }
    }

    // While charged the menu offers no new spells. Mark the parent until the stored charge is discharged.
    public sealed class StaffChargeIndicator : BlueprintComponent
    {
        public bool IsActionBarSelectionActive(AbilityData ability) =>
            ability.Caster.Unit.Buffs.HasFact(StaffStorage.Loaded);
    }
}
