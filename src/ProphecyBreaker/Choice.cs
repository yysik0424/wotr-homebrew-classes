using System.Linq;
using HarmonyLib;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
using Kingmaker.UI.MVVM._VM.ServiceWindows.Spellbook;
using Newtonsoft.Json;

namespace ProphecyBreaker
{
    // Earlier saves can contain serialized level-up actions of this type.
    public sealed class ResearchSelection : SelectSpell, ILevelUpAction
    {
        [JsonProperty] public string Outgoing;
        bool ILevelUpAction.Check(LevelUpState state, UnitDescriptor unit) =>
            Outgoing == null && base.Check(state,unit) && Study.CanLearn(unit.GetSpellbook(Spellbook),SpellLevel,Spell);
        void ILevelUpAction.Apply(LevelUpState state, UnitDescriptor unit)
        {
            if (((ILevelUpAction)this).Check(state,unit)) base.Apply(state,unit);
        }
    }

    [HarmonyPatch(typeof(SelectSpell), nameof(SelectSpell.Check))]
    internal static class PermanentChoice
    {
        static void Postfix(SelectSpell __instance, UnitDescriptor __1, ref bool __result)
        {
            if (__result && Study.Own(__instance.Spellbook))
                __result = Study.CanLearn(__1.GetSpellbook(__instance.Spellbook),__instance.SpellLevel,__instance.Spell);
        }
    }

    // Old characters, including level 20, may have fewer than four inscriptions.
    // Selecting the book offers an empty spot only. Existing choices and uses are untouched.
    [HarmonyPatch(typeof(SpellbookVM), "OnSpellbookSelected")]
    internal static class MissingResearch
    {
        static void Postfix(SpellbookVM __instance, Spellbook __0)
        {
            if (!Study.Own(__0?.Blueprint) || __0.Owner.Unit.IsInCombat) return;
            int tier = Enumerable.Range(1, Rules.MaxTier(Study.Level(__0)))
                .FirstOrDefault(i => Study.Entries(__0,i).Length < Rules.Capacity);
            if (tier == 0) return;
            var options = __0.Blueprint.SpellList.SpellsByLevel[tier].Spells.Distinct()
                .Where(s => !__0.IsKnownOnLevel(s,tier)).OrderBy(s => s.Name).ToArray();
            bool Active() => __instance.CurrentSpellbook.Value == __0 && !__0.Owner.Unit.IsInCombat &&
                __0.Owner.GetSpellbook(Blueprints.Research) == __0 && Study.Entries(__0,tier).Length < Rules.Capacity;
            ReplacementPicker.Open(tier, options, Active, spell => {
                if (Study.CanLearn(__0,tier,spell)) __0.AddKnown(tier,spell);
            });
        }
    }
}
