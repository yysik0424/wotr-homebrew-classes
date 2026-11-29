using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using WotrClassMod.Common;

namespace Spellscribe
{
    internal static class Restrictions
    {
        internal static BlueprintFeature BardProficiencies;

        internal static void Build()
        {
            BardProficiencies = BlueprintUtil.Get<BlueprintFeature>("fa3d3b2211a51994785d85e753f612d3");
            RestrictionsMusic.Build();
        }

        internal static bool IsScribe(UnitDescriptor unit)
            => Blueprints.Archetype != null && unit?.Progression?.IsArchetype(Blueprints.Archetype) == true;

        internal static bool IsBook(Spellbook book)
            => book != null && Blueprints.Book != null && book.Blueprint == Blueprints.Book;

        internal static bool IsMetamagicFeat(BlueprintFeature feature)
        {
            if (feature == null) return false;
            if (feature.GetComponent<AddMetamagicFeat>() != null) return true;
            var tags = feature.GetComponent<FeatureTagsComponent>();
            return tags != null && (tags.FeatureTags & FeatureTag.Metamagic) != 0;
        }

        internal static bool BlocksFeat(UnitDescriptor unit, BlueprintFeature feature)
            => IsScribe(unit) && IsMetamagicFeat(feature);

        internal static bool IsWrittenMetamagic(AbilityData spell)
            => !ReferenceEquals(spell, null) && spell.MetamagicData != null && spell.MetamagicData.MetamagicMask != 0;

        internal static string BlockedReason(AbilityData ability)
        {
            if (ReferenceEquals(ability, null) || !IsScribe(ability.Caster)) return null;
            if (IsBook(ability.Spellbook) && IsWrittenMetamagic(ability)) return "Restrictions.Metamagic";
            return RestrictionsMusic.IsMusic(ability.Blueprint) ? "Restrictions.Music" : null;
        }
    }

    // LevelUpHelper checks this for automatic progression features, as does the normal feat picker.
    [HarmonyPatch(typeof(BlueprintFeature), nameof(BlueprintFeature.MeetsPrerequisites))]
    internal static class RestrictedPrerequisite
    {
        static void Postfix(BlueprintFeature __instance, UnitDescriptor __1, ref bool __result)
        {
            if (__result && Restrictions.BlocksFeat(__1, __instance)) __result = false;
        }
    }

    // Some bonus selections deliberately ignore prerequisites.
    [HarmonyPatch(typeof(BlueprintFeatureSelection), nameof(BlueprintFeatureSelection.CanSelect),
        new[] { typeof(UnitDescriptor), typeof(LevelUpState), typeof(FeatureSelectionState), typeof(IFeatureSelectionItem) })]
    internal static class RestrictedSelection
    {
        static void Postfix(UnitDescriptor __0, IFeatureSelectionItem __3, ref bool __result)
        {
            if (__result && Restrictions.BlocksFeat(__0, __3?.Feature)) __result = false;
        }
    }

    // EntityFactsManager.Add explicitly supports its processor refusing attachment by returning null.
    // This covers direct grants (including AddFacts). Existing facts remain attached and are never removed.
    [HarmonyPatch(typeof(FeatureCollection), "PrepareFactForAttach")]
    internal static class RestrictedFeatGrant
    {
        static bool Prefix(FeatureCollection __instance, Feature __0, ref Feature __result)
        {
            if (!Restrictions.BlocksFeat(__instance.Owner, __0.Blueprint)) return true;
            __result = null;
            return false;
        }
    }

    // The native mixer collects owned metamagic feats through this rule. Rods act later, directly on
    // RuleCalculateAbilityParams and RuleCastSpell, so disabling feat recipes never touches rod charges.
    [HarmonyPatch(typeof(RuleCollectMetamagic), nameof(RuleCollectMetamagic.AddMetamagic))]
    internal static class RestrictedRecipe
    {
        static bool Prefix(RuleCollectMetamagic __instance) => !Restrictions.IsBook(__instance.Spellbook);
    }

    [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.AddCustomSpell))]
    internal static class RestrictedRecipeWrite
    {
        static bool Prefix(Spellbook __instance, AbilityData __0)
            => !Restrictions.IsBook(__instance) || !Restrictions.IsWrittenMetamagic(__0);
    }

    [HarmonyPatch(typeof(AbilityData), "get_CanBeCastByCaster")]
    internal static class RestrictedCastAvailability
    {
        static void Postfix(AbilityData __instance, ref bool __result)
        {
            if (__result && Restrictions.BlockedReason(__instance) != null) __result = false;
        }
    }

    [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.GetUnavailableReason))]
    internal static class RestrictedCastReason
    {
        static void Postfix(AbilityData __instance, ref string __result)
        {
            var key = Restrictions.BlockedReason(__instance);
            if (key != null) __result = Strings.L(key).ToString();
        }
    }

    [HarmonyPatch(typeof(RuleCastSpell), nameof(RuleCastSpell.OnTrigger))]
    internal static class RestrictedCast
    {
        static void Prefix(RuleCastSpell __instance)
        {
            if (Restrictions.BlockedReason(__instance.Spell) != null) __instance.ForceFail = true;
        }
    }

    // The stock bard fact ignores armor for every book and includes tower shields. Only scope this
    // specific grant, leaving other classes' armor training and independent failure modifiers intact.
    [HarmonyPatch(typeof(ArcaneArmorProficiency), nameof(ArcaneArmorProficiency.OnEventAboutToTrigger))]
    internal static class ScopedBardArmor
    {
        static bool Prefix(ArcaneArmorProficiency __instance, RuleCalculateArcaneSpellFailureChance __0)
        {
            if (__instance.OwnerBlueprint != Restrictions.BardProficiencies || !Restrictions.IsScribe(__0.Initiator))
                return true;
            var cast = Rulebook.CurrentContext?.PreviousEvent as RuleCastSpell;
            if (cast == null || cast.Initiator != __0.Initiator) return true;
            if (Restrictions.IsBook(cast.Spell.Spellbook))
            {
                if (__0.Armor?.Blueprint.Type.ProficiencyGroup == ArmorProficiencyGroup.Light) __0.IgnoreArmor = true;
                var shield = __0.Shield?.Blueprint.Type.ProficiencyGroup;
                if (shield == ArmorProficiencyGroup.Buckler || shield == ArmorProficiencyGroup.LightShield ||
                    shield == ArmorProficiencyGroup.HeavyShield) __0.IgnoreShield = true;
            }
            return false;
        }
    }
}
