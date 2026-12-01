using System.Linq;
using HarmonyLib;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;

namespace SingingSword
{
    // The native level-up UI can recover choices missed on characters created before 0.22.1.
    // The class owns the selection record; its options use the same weapon facts as the rogue.
    [HarmonyPatch(typeof(ApplyClassMechanics), nameof(ApplyClassMechanics.Apply))]
    internal static class RestoreFinesseTraining
    {
        static void Postfix(LevelUpState state, UnitDescriptor unit)
        {
            var training = Blueprints.FinesseTraining;
            if (training == null) return;
            var skald = unit.Progression.GetClassData(Blueprints.Skald);
            if (skald == null || !skald.Archetypes.Contains(Blueprints.Archetype)) return;
            var learned = unit.Progression.GetSelectionData(training).SelectionsByLevel;
            foreach (int level in Rules.TrainingLevels)
            {
                if (level > skald.Level) break;
                if (learned.TryGetValue(level, out var choices) && choices.Count > 0) continue;
                if (state.Selections.Any(s => s.Selection == training && s.Level == level)) continue;
                state.AddSelection(null, Blueprints.Skald.Progression, training, level);
            }
        }
    }
}
