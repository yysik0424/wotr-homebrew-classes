using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using static WotrClassMod.Common.BlueprintUtil;

namespace ShadowSorcerer
{
    public sealed class RetireChosenBloodline : UnitFactComponentDelegate, IAreaHandler, IGlobalSubscriber
    {
        public void OnAreaBeginUnloading() { }
        public void OnAreaDidLoad() => Migrate(Owner);

        internal static void Migrate(UnitEntityData owner)
        {
            var unit = owner.Progression;
            var selection = Get<BlueprintFeatureSelection>(Guids.Game.SorcererBloodlineSelection);
            if (!unit.Selections.TryGetValue(selection, out var original)) return;
            var sorcerer = Archetype.SorcererClass;
            if (unit.GetClassData(sorcerer)?.Archetypes.Contains(Archetype.Bp) != true) return;
            var source = original.Source.Blueprint;
            if (source == null)
            {
                WotrClassMod.Common.ModContext.Log("Shadow Sorcerer: kept a bloodline selection with no recorded source on " + owner.UniqueId);
                return;
            }
            if (original.IsMythic || (source != sorcerer && source != sorcerer.Progression)) return;
            if (!original.SelectionsByLevel.TryGetValue(1, out var picks)) return;

            var oldLines = picks.OfType<BlueprintProgression>().Distinct().ToArray();
            foreach (var line in oldLines)
            {
                // A second bloodline, a class feature or another progression can grant the same root.
                if (!HasOtherGrant(owner, line, line, selection, original))
                    RetireLine(owner, line, selection, original);
                // Commit each root last so an interrupted pass can retry it.
                original.RemoveSelection(1, line);
            }
            if (oldLines.Length == 0 || original.SelectionsByLevel.Values.Any(row => row.Count != 0)) return;
            unit.Selections.Remove(selection);
            var oldSelection = owner.GetFact(selection) as Feature;
            if (oldSelection != null && !HasOtherGrant(owner, selection, null, selection, original))
                owner.RemoveFact(oldSelection);
        }

        static bool HasOtherGrant(UnitEntityData owner, BlueprintFeature feature, BlueprintProgression line,
            BlueprintFeatureSelection originalSelection, FeatureSelectionData original)
        {
            var unit = owner.Progression;
            if (original.SelectionsByLevel.Any(row => row.Key != 1 && row.Value.Contains(feature))) return true;
            if (unit.Selections.Any(pair => pair.Key != originalSelection && pair.Value.Source.Blueprint != line &&
                pair.Value.SelectionsByLevel.Values.Any(row => row.Contains(feature)))) return true;
            if (unit.GetAllProgressions.Any(pair => pair.Key != line && pair.Value.LevelEntries.Any(row =>
                row.Level <= pair.Value.Level && row.Features.Contains(feature)))) return true;
            var fact = owner.GetFact(feature) as Feature;
            if (fact != null && (fact.SourceItem != null || fact.MythicSource != null ||
                (fact.Source.HasValue && fact.Source.Value.Blueprint != line && fact.Source.Value.Blueprint != original.Source.Blueprint) ||
                fact.RankToSource?.Any(rank => rank.Blueprint != line && rank.Blueprint != original.Source.Blueprint) == true))
                return true;
            return owner.Facts.List.OfType<Feature>().Any(f => f.Blueprint != line && f.SourceProgression != line &&
                f.Blueprint.GetComponents<AddFacts>().Any(grant => grant.Facts.Contains(feature)));
        }

        static void RetireLine(UnitEntityData owner, BlueprintProgression line, BlueprintFeatureSelection selection,
            FeatureSelectionData original)
        {
            var unit = owner.Progression;
            var sorcerer = Archetype.SorcererClass;
            var book = owner.Descriptor.GetSpellbook(sorcerer);
            if (book == null) throw new InvalidOperationException("Shadow Sorcerer: missing sorcerer spellbook during bloodline migration");
            var progressions = (IDictionary<BlueprintProgression, ProgressionData>)unit.GetAllProgressions;
            int level = progressions.TryGetValue(line, out var data) ? data.Level : unit.GetClassLevel(sorcerer);
            var nested = unit.Selections.Where(pair => pair.Value.Source.Blueprint == line).ToArray();
            var chosen = new HashSet<BlueprintFeature>(nested.SelectMany(pair => pair.Value.SelectionsByLevel.Values)
                .SelectMany(row => row));
            var grants = new HashSet<BlueprintFeature>(line.LevelEntries.Where(row => row.Level <= level)
                .SelectMany(row => row.Features).OfType<BlueprintFeature>());
            var retired = unit.Features.Enumerable.Where(f => (f.SourceProgression == line || chosen.Contains(f.Blueprint))
                && !HasOtherGrant(owner, f.Blueprint, line, selection, original)).ToArray();
            grants.UnionWith(chosen);
            foreach (var f in retired) grants.Add(f.Blueprint);

            var spells = SpellsForBook(grants, owner, book);
            var survivingFacts = unit.Features.Enumerable.Except(retired).Where(f => f.Blueprint != line).ToArray();
            var retained = SpellsForBook(survivingFacts.Select(f => f.Blueprint), owner, book);
            spells.UnionWith(SelectedSpells(retired, owner, book));
            retained.UnionWith(SelectedSpells(survivingFacts, owner, book));
            // A save can load before every new level feature has reapplied.
            retained.UnionWith(BonusSpellPlan.Rows.Where(row => row.SorcererLevel <= unit.GetClassLevel(sorcerer))
                .Select(row => Get<BlueprintAbility>(row.SpellGuid)));
            RemoveObsoleteSpells(book, spells, retained);
            foreach (var f in retired)
                if (unit.Features.Enumerable.Contains(f)) owner.RemoveFact(f);
            foreach (var pair in nested) unit.Selections.Remove(pair.Key);
            progressions.Remove(line);
            var root = owner.GetFact(line);
            if (root != null) owner.RemoveFact(root);
        }

        static HashSet<BlueprintAbility> SpellsForBook(IEnumerable<BlueprintFeature> features, UnitEntityData owner, Spellbook book)
        {
            var spells = new HashSet<BlueprintAbility>();
            foreach (var grant in features.SelectMany(f => f.GetComponents<AddKnownSpell>()))
            {
                var cls = owner.Progression.GetClassData(grant.CharacterClass);
                if (cls == null || cls.Spellbook != book.Blueprint) continue;
                if (grant.Archetype != null && !cls.Archetypes.Contains(grant.Archetype)) continue;
                if (grant.ExcludeArchetype != null && cls.Archetypes.Contains(grant.ExcludeArchetype)) continue;
                spells.Add(grant.Spell);
            }
            return spells;
        }

        static IEnumerable<BlueprintAbility> SelectedSpells(IEnumerable<Feature> facts, UnitEntityData owner, Spellbook book)
        {
            foreach (var fact in facts)
            {
                if (!(fact.Param?.Blueprint is BlueprintAbility spell)) continue;
                if (fact.Blueprint.GetComponents<LearnSpellParametrized>().Any(c =>
                    owner.Progression.GetClassData(c.SpellcasterClass)?.Spellbook == book.Blueprint))
                    yield return spell;
            }
        }

        internal static void RemoveObsoleteSpells(Spellbook book, HashSet<BlueprintAbility> oldSpells, HashSet<BlueprintAbility> retained)
        {
            // AddKnownSpell and manual learning create identical permanent entries. Retire both.
            // RemoveSpell also clears variants across levels, so protect explicit grants before calling it.
            foreach (var spell in oldSpells)
            {
                if (retained.Contains(spell)) continue;
                var known = book.GetKnownSpells(spell);
                if (known.Count == 0 || known.Any(s => s.IsFromMythicSpellList || s.IsTemporary)) continue;
                if (book.SpecialLists.Any(list => list.SpellsByLevel.Any(row => row.Spells.Contains(spell)))) continue;
                book.RemoveSpell(spell);
            }
        }
    }
}
