using System;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Components;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.FactLogic;

namespace DivineVessel
{
    // Stock domain facts and the positive/negative channel choice explicitly demand a cleric
    // spellbook when activated. Those calls must not recreate a book on this archetype.
    internal static class SpellbookGuards
    {
        internal static readonly Func<UnitFactComponentDelegate, UnitEntityData> Owner =
            AccessTools.MethodDelegate<Func<UnitFactComponentDelegate, UnitEntityData>>(AccessTools.PropertyGetter(typeof(UnitFactComponentDelegate), "Owner"));

        internal static bool Vessel(UnitEntityData unit) =>
            unit != null && Blueprints.Archetype != null && unit.Progression.IsArchetype(Blueprints.Archetype);
    }

    [HarmonyPatch(typeof(AddSpecialSpellList), "OnActivate")]
    internal static class DomainSpellSlots
    {
        static bool Prefix(AddSpecialSpellList __instance) =>
            __instance.CharacterClass != Blueprints.Cleric || !SpellbookGuards.Vessel(SpellbookGuards.Owner(__instance));
    }

    [HarmonyPatch(typeof(LearnSpellList), "LearnList")]
    internal static class DomainLearnedSpells
    {
        static bool Prefix(LearnSpellList __instance) =>
            __instance.CharacterClass != Blueprints.Cleric || !SpellbookGuards.Vessel(SpellbookGuards.Owner(__instance));
    }

    [HarmonyPatch(typeof(SpontaneousSpellConversion), "OnTurnOn")]
    internal static class CureInflictConversion
    {
        internal static bool Prefix(SpontaneousSpellConversion __instance) =>
            __instance.CharacterClass != Blueprints.Cleric || !SpellbookGuards.Vessel(SpellbookGuards.Owner(__instance));
    }

    [HarmonyPatch(typeof(SpontaneousSpellConversion), "OnTurnOff")]
    internal static class RemoveCureInflictConversion
    {
        static bool Prefix(SpontaneousSpellConversion __instance) =>
            __instance.CharacterClass != Blueprints.Cleric || SpellbookGuards.Owner(__instance).GetSpellbook(Blueprints.Cleric) != null;
    }

    [HarmonyPatch(typeof(UIUtilityItem), nameof(UIUtilityItem.IsItemAbilityInSpellListOfUnit))]
    internal static class ClericScrolls
    {
        static void Postfix(BlueprintItemEquipmentUsable item, UnitDescriptor unit, ref bool __result)
        {
            if (__result || item.Type != UsableItemType.Scroll || !SpellbookGuards.Vessel(unit?.Unit)) return;
            var spell = item.GetComponent<CopyScroll>()?.CustomSpell ?? item.Ability;
            var list = Blueprints.Cleric.Spellbook.SpellList;
            for (; spell != null; spell = spell.Parent)
            {
                if (!spell.IsInSpellList(list)) continue;
                __result = true;
                return;
            }
        }
    }
}
