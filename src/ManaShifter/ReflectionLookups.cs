using WotrClassMod.Common;

namespace ManaShifter
{
    public static class ReflectionLookups
    {
        static ReflectionLookup F(string type, string member)
            => new ReflectionLookup("Assembly-CSharp", type, member, LookupKind.Field, LookupMode.Walk);

        public static readonly ReflectionLookup[] All = {
            F("Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection", "m_Features"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource", "m_Icon"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource", "m_MaxAmount"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource", "m_Min"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "BaseValue"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "m_Class"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "m_Archetypes"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "m_ClassDiv"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "m_ArchetypesDiv"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "IncreasedByLevelStartPlusDivStep"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "StartingLevel"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "LevelStep"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "PerStepIncrease"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "IncreasedByStat"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "ResourceBonusStat"),
            F("Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility", "m_Parent"),
            F("Kingmaker.UnitLogic.Abilities.Components.AbilityVariants", "m_Variants"),
            F("Kingmaker.UnitLogic.Abilities.Components.AbilityResourceLogic", "m_RequiredResource"),
            F("Kingmaker.UnitLogic.Abilities.Components.AbilityResourceLogic", "m_IsSpendResource"),
            F("Kingmaker.Designers.Mechanics.Facts.AddAbilityResources", "m_Resource"),
            F("Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteNoFeature", "m_Feature"),
            F("Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteClassLevel", "m_CharacterClass"),
            F("Kingmaker.Designers.Mechanics.Facts.AddFeatureOnClassLevel", "m_Class"),
            F("Kingmaker.Designers.Mechanics.Facts.AddFeatureOnClassLevel", "m_Feature"),
            F("Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility", "m_Buff"),
            F("Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility", "m_ActivateWithUnitCommand"),
            F("Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbilityResourceLogic", "m_FreeBlueprint"),
            F("Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbilitySet", "m_SetId"),
            F("Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbilitySet", "m_SubordinateAbilities"),
            F("Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbilitySetItem", "m_SetId"),
            F("Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbilitySetItem", "m_ActivatableAbility"),
            F("Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbilitySetSwitch", "m_SetId"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_Prefab"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_PrefabFemale"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_Portrait"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_AdditionalLimbs"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_SecondaryAdditionalLimbs"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_Facts"),
            F("Kingmaker.UnitLogic.Abilities.Components.TargetCheckers.AbilityTargetHasFact", "m_CheckedFacts"),
            F("Kingmaker.UnitLogic.Abilities.Components.TargetCheckers.AbilityTargetHasFact", "m_FactCache"),
            F("Kingmaker.UnitLogic.Mechanics.Conditions.ContextConditionCasterHasFact", "m_Fact"),
            F("Kingmaker.UnitLogic.Mechanics.Actions.ContextActionApplyBuff", "m_Buff"),
            F("Kingmaker.Blueprints.BlueprintUnit", "m_Portrait"),
            F("Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff", "m_Flags"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_DisplayName"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_Description"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_DescriptionShort"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_Icon"),
            F("Kingmaker.Blueprints.Classes.BlueprintArchetype", "m_ParentClass"),
            F("Kingmaker.Blueprints.Classes.BlueprintCharacterClass", "m_Archetypes"),
            F("Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection", "m_AllFeatures"),
            F("Kingmaker.UnitLogic.FactLogic.AddFacts", "m_Facts")
        };
    }
}
