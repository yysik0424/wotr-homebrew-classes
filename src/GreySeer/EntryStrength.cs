using HarmonyLib;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.UI.MVVM._VM.CharGen.Phases.AbilityScores;
using Kingmaker.UI.MVVM._VM.Tooltip.Templates;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
using Owlcat.Runtime.UI.Tooltips;
using WotrClassMod.Common;

namespace GreySeer
{
    public sealed class EntryStrength : Prerequisite
    {
        // The owner's Grey Seer entry requirement, 2026-11-27.
        internal const int Minimum = 16;

        internal static bool Qualified(UnitDescriptor unit) => unit.Stats.Strength.PermanentValue >= Minimum;

        internal static bool CanChoose(UnitDescriptor unit, LevelUpState state) =>
            state?.StatsDistribution?.Available == true || state?.AttributePoints > 0 ||
            state?.CanSelectRaceStat == true || Qualified(unit) ||
            (Blueprints.Archetype != null && unit.Progression.IsArchetype(Blueprints.Archetype));

        protected override bool CheckInternal(FeatureSelectionState selection, UnitDescriptor unit, LevelUpState state) =>
            CanChoose(unit, state);

        internal static string RequirementText => Strings.Resolve(ModContext.StringPrefix + "entryStrength");
        protected override string GetUITextInternal(UnitDescriptor unit) => RequirementText;

        // The class picker precedes point buy. Check the finished preview, and only on entry.
        internal static bool CanFinish(LevelUpState state) =>
            Blueprints.Archetype == null || state?.SelectedClass != Blueprints.Arcanist || state.NextClassLevel != 1 ||
            !state.Unit.Progression.IsArchetype(Blueprints.Archetype) || Qualified(state.Unit);
    }

    [HarmonyPatch(typeof(AddArchetype), nameof(AddArchetype.Check))]
    static class StrengthOnClassSelection
    {
        static void Postfix(AddArchetype __instance, LevelUpState __0, UnitDescriptor __1, ref bool __result)
        {
            if (__result && Blueprints.Archetype != null && __instance.Archetype == Blueprints.Archetype)
                __result = EntryStrength.CanChoose(__1, __0);
        }
    }

    [HarmonyPatch(typeof(CharGenAbilityScoresVM), nameof(CharGenAbilityScoresVM.SelectionStateIsCompleted))]
    static class StrengthOnAbilityScores
    {
        static void Postfix(LevelUpController __0, ref bool __result)
        {
            if (__result) __result = EntryStrength.CanFinish(__0.State);
        }
    }

    [HarmonyPatch(typeof(CharGenAbilityScoresVM), nameof(CharGenAbilityScoresVM.NotCompletedReasonTooltip), MethodType.Getter)]
    static class StrengthOnAbilityScoresTooltip
    {
        static void Postfix(LevelUpController ___m_LevelUpController, ref TooltipBaseTemplate __result)
        {
            if (!EntryStrength.CanFinish(___m_LevelUpController.State))
                __result = new TooltipTemplateSimple(EntryStrength.RequirementText);
        }
    }

    [HarmonyPatch(typeof(LevelUpState), nameof(LevelUpState.IsComplete))]
    static class StrengthOnLevelCompletion
    {
        static void Postfix(LevelUpState __instance, ref bool __result)
        {
            if (__result) __result = EntryStrength.CanFinish(__instance);
        }
    }

    [HarmonyPatch(typeof(LevelUpController), nameof(LevelUpController.Commit))]
    static class StrengthOnCommit
    {
        static bool Prefix(LevelUpController __instance)
        {
            if (EntryStrength.CanFinish(__instance.State)) return true;
            ModContext.LogError("Grey Seer level-up blocked: " + EntryStrength.RequirementText);
            return false;
        }
    }
}
