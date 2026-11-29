using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic.FactLogic;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace Spellscribe
{
    internal static class Blueprints
    {
        internal static BlueprintCharacterClass Bard;
        internal static BlueprintArchetype Archetype;
        internal static BlueprintSpellbook Book;
        internal static BlueprintFeature TranscriptionFeature;

        internal static T Make<T>(string key, Action<T> init) where T : SimpleBlueprint, new()
            => Create<T>("Spellscribe_" + key, Rules.Id(key), init);

        internal static void BuildAll()
        {
            Bard = Get<BlueprintCharacterClass>(Rules.Bard);
            Book = BuildBook(Get<BlueprintSpellbook>(Rules.WizardBook));
            var cantrips = BuildCantrips(Get<BlueprintFeature>(Rules.WizardCantrips));
            var scrolls = Get<BlueprintFeature>(Rules.ScrollFeat);
            TranscriptionFeature = Feature("Transcription", Get<BlueprintFeature>(Rules.GrimoireTraining));
            Transcription.Build(TranscriptionFeature);
            Archetype = Make<BlueprintArchetype>("Archetype", a => {
                SetField(a, "m_ParentClass", Bard);
                SetField(a, "m_ReplaceSpellbook", Ref<BlueprintSpellbookReference>(Book.AssetGuid.ToString()));
                a.LocalizedName = Strings.L("Archetype.name");
                a.LocalizedDescription = a.LocalizedDescriptionShort = Strings.L("Archetype.desc");
                a.OverrideAttributeRecommendations = true;
                a.RecommendedAttributes = new[] { StatType.Intelligence };
                a.NotRecommendedAttributes = new StatType[0];
                a.RemoveFeatures = RemovedRows();
                a.AddFeatures = new[] { Row(1, cantrips, scrolls, TranscriptionFeature) };
            });
            Restrictions.Build();
            RequireOwnLocalizedStrings();
            RequireOwnBuffFx(false);
            var original = (BlueprintArchetypeReference[])FindField(typeof(BlueprintCharacterClass), "m_Archetypes").GetValue(Bard);
            if (original.Any(r => r.Guid == Archetype.AssetGuid))
                throw new InvalidOperationException("Spellscribe already registered on Bard");
            SetField(Bard, "m_Archetypes", original.Concat(new[] {
                Ref<BlueprintArchetypeReference>(Archetype.AssetGuid.ToString())
            }).ToArray());
        }

        static BlueprintSpellbook BuildBook(BlueprintSpellbook wizard)
        {
            if (!wizard.IsArcane || wizard.Spontaneous || wizard.AllSpellsKnown || !wizard.CanCopyScrolls ||
                wizard.CastingAttribute != StatType.Intelligence || wizard.SpellsPerLevel <= 0 ||
                wizard.SpellsPerDay == null || wizard.SpellList == null || wizard.SpellsPerDay.GetCount(17, 9) < 1 ||
                wizard.SpellsPerDay.GetCount(16, 9) > 0)
                throw new InvalidOperationException("Spellscribe requires a prepared, nine-level wizard spellbook");
            var slots = Make<BlueprintSpellsTable>("DailySlots", table => {
                table.Levels = wizard.SpellsPerDay.Levels.Select(row => new SpellsLevelEntry {
                    Count = row.Count.Select((count, tier) => tier >= 1 && tier <= 9
                        ? Math.Min(count, Rules.MaxBaseSlotsPerTier) : count).ToArray()
                }).ToArray();
            });
            return Make<BlueprintSpellbook>("Book", b => {
                b.Name = Strings.L("Book.name");
                SetField(b, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Rules.Bard));
                SetField(b, "m_SpellsPerDay", Ref<BlueprintSpellsTableReference>(slots.AssetGuid.ToString()));
                SetField(b, "m_SpellList", Ref<BlueprintSpellListReference>(wizard.SpellList.AssetGuid.ToString()));
                b.CastingAttribute = wizard.CastingAttribute;
                b.CantripsType = wizard.CantripsType;
                b.SpellsPerLevel = wizard.SpellsPerLevel;
                b.CanCopyScrolls = true;
                b.IsArcane = true;
                // The wizard's school slots are granted by specialist features, which a bard does not gain.
                b.HasSpecialSpellList = false;
                b.SpecialSpellListName = NoText();
            });
        }

        static BlueprintFeature Feature(string key, BlueprintFeature iconSource)
            => Make<BlueprintFeature>(key, f => {
                f.Ranks = 1;
                f.IsClassFeature = true;
                SetField(f, "m_DisplayName", Strings.L(key + ".name"));
                SetField(f, "m_Description", Strings.L(key + ".desc"));
                SetField(f, "m_DescriptionShort", NoText());
                SetField(f, "m_Icon", iconSource.Icon);
            });

        static BlueprintFeature BuildCantrips(BlueprintFeature wizard)
        {
            // The wizard's starting grants are narrower than the entire level-zero list (e.g. Ignition).
            var native = wizard.GetComponents<LearnSpells>().SelectMany(c => c.Spells).Distinct().ToArray();
            if (native.Length == 0 || native.Any(s => s == null || Book.SpellList.GetLevel(s) != 0))
                throw new InvalidOperationException("Could not resolve the wizard's starting cantrips");
            var cantrips = Feature("Cantrips", Get<BlueprintFeature>(Rules.BardCantrips));
            var grant = new LearnSpells();
            SetField(grant, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Rules.Bard));
            SetField(grant, "m_Spells", native.Select(s => Ref<BlueprintAbilityReference>(s.AssetGuid.ToString())).ToArray());
            AddComponents(cantrips, grant);
            return cantrips;
        }

        static LevelEntry Row(int level, params BlueprintFeatureBase[] facts)
        {
            var row = new LevelEntry { Level = level };
            row.SetFeatures(facts);
            return row;
        }

        static LevelEntry[] RemovedRows()
        {
            var remove = new HashSet<BlueprintGuid>(Rules.RemovedFeatures.Select(BlueprintGuid.Parse));
            var found = new HashSet<BlueprintGuid>();
            var rows = new List<LevelEntry>();
            foreach (var row in Bard.Progression.LevelEntries)
            {
                var replaced = row.Features.Where(f => remove.Contains(f.AssetGuid)).ToArray();
                if (replaced.Length == 0) continue;
                rows.Add(Row(row.Level, replaced));
                found.UnionWith(replaced.Select(f => f.AssetGuid));
            }
            if (!found.SetEquals(remove))
                throw new InvalidOperationException("Missing Bard features: " + string.Join(", ", remove.Except(found)));
            return rows.ToArray();
        }
    }
}
