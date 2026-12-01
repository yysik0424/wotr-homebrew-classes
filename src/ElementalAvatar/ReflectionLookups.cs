using WotrClassMod.Common;

namespace ElementalAvatar
{
    public static class ReflectionLookups
    {
        static ReflectionLookup F(string type, string member) =>
            new ReflectionLookup("Assembly-CSharp", type, member, LookupKind.Field, LookupMode.Walk);

        public static readonly ReflectionLookup[] All = {
            F("Kingmaker.Blueprints.Classes.BlueprintCharacterClass", "m_Archetypes"),
            F("Kingmaker.Blueprints.Classes.BlueprintArchetype", "m_ParentClass"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_DisplayName"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_Description"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_DescriptionShort"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_Icon"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource", "m_Icon"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource", "m_MaxAmount"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "BaseValue"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "IncreasedByLevelStartPlusDivStep"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "StartingLevel"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "StartingIncrease"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "LevelStep"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "PerStepIncrease"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "m_ClassDiv"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "m_Class"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "m_Archetypes"),
            F("Kingmaker.Blueprints.BlueprintAbilityResource/Amount", "m_ArchetypesDiv"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_KeepSlots"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_Prefab"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_PrefabFemale"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_MainHand"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_OffHand"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_AdditionalLimbs"),
            F("Kingmaker.UnitLogic.Buffs.Polymorph", "m_Facts"),
            F("Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility", "m_Parent"),
            F("Kingmaker.UnitLogic.Abilities.Components.AbilityResourceLogic", "m_RequiredResource"),
            F("Kingmaker.UnitLogic.Abilities.Components.AbilityResourceLogic", "m_IsSpendResource"),
            F("Kingmaker.UnitLogic.Abilities.Components.AbilityVariants", "m_Variants"),
            F("Kingmaker.Designers.Mechanics.Facts.AddAbilityResources", "m_Resource"),
            F("Kingmaker.UnitLogic.FactLogic.AddFacts", "m_Facts")
        };
    }
}
