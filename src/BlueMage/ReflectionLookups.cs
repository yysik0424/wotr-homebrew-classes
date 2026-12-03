using WotrClassMod.Common;

namespace BlueMage
{
    public static class ReflectionLookups
    {
        static ReflectionLookup F(string type, string member) =>
            new ReflectionLookup("Assembly-CSharp", type, member, LookupKind.Field, LookupMode.Walk);

        public static readonly ReflectionLookup[] All = {
            F("Kingmaker.UnitLogic.SpellSlot", "Spell"),
            F("Kingmaker.UnitLogic.Abilities.Components.AbilityTargetsAround", "m_Radius"),
            F("Kingmaker.UnitLogic.Abilities.Components.AbilityTargetsAround", "m_TargetType"),
            F("Kingmaker.UnitLogic.Abilities.Components.AbilityTargetsAround", "m_Condition"),
            F("Kingmaker.UnitLogic.Abilities.Components.AbilityDeliverTouch", "m_TouchWeapon"),
            F("Kingmaker.Blueprints.Classes.BlueprintCharacterClass", "m_Archetypes"),
            F("Kingmaker.Blueprints.Classes.BlueprintArchetype", "m_ParentClass"),
            F("Kingmaker.Blueprints.Classes.BlueprintArchetype", "m_ReplaceSpellbook"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_DisplayName"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_Description"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_DescriptionShort"),
            F("Kingmaker.Blueprints.Facts.BlueprintUnitFact", "m_Icon"),
            F("Kingmaker.Blueprints.Classes.Spells.BlueprintSpellbook", "m_SpellsPerDay"),
            F("Kingmaker.Blueprints.Classes.Spells.BlueprintSpellbook", "m_SpellList"),
            F("Kingmaker.UnitLogic.Mechanics.Actions.ContextActionApplyBuff", "m_Buff"),
            F("Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility", "m_Parent"),
            F("Kingmaker.Designers.Mechanics.Facts.AddSpellbook", "m_Spellbook"),
            F("Kingmaker.Designers.Mechanics.Facts.AddSpellbook", "m_CasterLevel"),
            F("Kingmaker.UnitLogic.Mechanics.Components.ContextRankConfig", "m_BaseValueType"),
            F("Kingmaker.UnitLogic.Mechanics.Components.ContextRankConfig", "m_Class")
        };
    }
}
