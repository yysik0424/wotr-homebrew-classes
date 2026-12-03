using System;
using System.Linq;
using HarmonyLib;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;

namespace ProphecyBreaker
{
    internal static class Study
    {
        internal static bool Own(BlueprintSpellbook bp) => bp != null && ReferenceEquals(bp,Blueprints.Research);
        internal static int Level(Spellbook b) => b.Owner.Progression.GetClassLevel(Blueprints.Oracle);
        internal static bool Open(Spellbook b,int tier) => tier >= 1 && tier <= Rules.MaxTier(Level(b));
        internal static BlueprintAbility[] Entries(Spellbook b,int tier) => b.GetKnownSpells(tier)
            .Where(s => !s.IsTemporary).Select(s => s.Blueprint).Distinct().ToArray();

        internal static bool CanLearn(Spellbook book, int tier, BlueprintAbility spell) =>
            book != null && Own(book.Blueprint) && Open(book,tier) && spell != null &&
            !book.IsKnownOnLevel(spell,tier) && Entries(book,tier).Length < Rules.Capacity &&
            book.Blueprint.SpellList.SpellsByLevel[tier].Spells.Contains(spell);
    }

    public sealed class ResearchParameters : UnitFactComponentDelegate,IInitiatorRulebookHandler<RuleCalculateAbilityParams>
    {
        public void OnEventAboutToTrigger(RuleCalculateAbilityParams evt)
        {
            var b = evt.AbilityData?.Spellbook ?? evt.Spellbook;
            if (!Study.Own(b?.Blueprint)) return;
            evt.ReplaceCasterLevel = Study.Level(b);
        }
        public void OnEventDidTrigger(RuleCalculateAbilityParams evt) {}
    }

    [HarmonyPatch(typeof(Spellbook),"GetSpellsPerDay")]
    internal static class DailyPool
    {
        static bool Prefix(Spellbook __instance,int __0,ref int __result)
        {
            return FixedSlots(__instance,__0,ref __result);
        }
        // Only actual oracle levels unlock research. Prestige and mythic levels can advance
        // the divine book ahead of it. Keep the native per-day calculation for those tiers.
        static void Postfix(Spellbook __instance, int __0, ref int __result)
        {
            if (__result > 0 && ReferenceEquals(__instance.Blueprint, Blueprints.Divine) && Study.Open(__instance, __0))
                __result = Math.Max(0, __result - Rules.Slots);
        }

        internal static bool FixedSlots(Spellbook book,int tier,ref int result)
        {
            if (!Study.Own(book.Blueprint)) return true;
            result = Study.Open(book,tier) ? Rules.Slots : 0;
            return false;
        }
    }

    // Spontaneous uses remaining are serialized independently of the daily capacity.
    public sealed class DivineSlotMigration : UnitFactComponentDelegate<DivineSlotMigration.State>, IAreaHandler, IGlobalSubscriber
    {
        public sealed class State { [Newtonsoft.Json.JsonProperty] public bool Reviewed; }

        public void OnAreaBeginUnloading() { }
        public void OnAreaDidLoad()
        {
            if (Data.Reviewed) return;
            var divine = Owner.GetSpellbook(Blueprints.Divine);
            if (divine == null) return;
            for (int tier = 1; tier <= Rules.MaxTier(Study.Level(divine)); tier++)
                ClampRemaining(divine, tier);
            Data.Reviewed = true;
        }

        internal static void ClampRemaining(Spellbook divine, int tier)
        {
            // Restoring zero uses applies the engine's current cap without giving back a cast.
            divine.RestoreSpontaneousSlots(tier, 0);
        }
    }

    [HarmonyPatch(typeof(Spellbook),"GetMaxSpellLevel")]
    internal static class MaxResearchTier
    {
        static bool Prefix(Spellbook __instance,ref int __result)
        {
            if (!Study.Own(__instance.Blueprint)) return true;
            __result = Rules.MaxTier(Study.Level(__instance)); return false;
        }
    }

    [HarmonyPatch(typeof(Spellbook),"AddKnown")]
    internal static class InscriptionLimit
    {
        static bool Prefix(Spellbook __instance,int __0,BlueprintAbility __1) =>
            !Study.Own(__instance.Blueprint) || (__1 != null && __instance.IsKnownOnLevel(__1,__0)) || Study.CanLearn(__instance,__0,__1);
    }

    [HarmonyPatch(typeof(ApplySpellbook),"Apply")]
    internal static class OfferResearch
    {
        static void Postfix(LevelUpState __0,UnitDescriptor __1)
        {
            if (Blueprints.Archetype == null || __0.SelectedClass != Blueprints.Oracle ||
                __1.Progression.GetClassData(Blueprints.Oracle)?.Archetypes.Contains(Blueprints.Archetype) != true) return;
            var book = __1.DemandSpellbook(Blueprints.Research);
            int level = Study.Level(book);
            while (book.BaseLevel < level) {
                int previous = book.BaseLevel;
                book.AddBaseLevel();
                if (book.BaseLevel <= previous) throw new InvalidOperationException("Research book level did not advance");
            }
            int highest = Rules.MaxTier(level);
            if (highest > Rules.MaxTier(level - 1))
            {
                var divine = __1.GetSpellbook(Blueprints.Divine);
                if (divine != null) DivineSlotMigration.ClampRemaining(divine, highest);
            }
            for (int tier = 1; tier <= highest; tier++) {
                int missing = Rules.Capacity - Study.Entries(book,tier).Length;
                if (missing > 0)
                    __0.DemandSpellSelection(book.Blueprint,book.Blueprint.SpellList).SetLevelSpells(tier, missing);
            }
        }
    }
}
