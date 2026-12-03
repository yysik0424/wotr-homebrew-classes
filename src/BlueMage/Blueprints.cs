using System;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Components;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace BlueMage
{
    internal static class Blueprints
    {
        internal static BlueprintArchetype Archetype;
        internal static BlueprintCharacterClass Druid;
        internal static BlueprintSpellbook Ordinary, Blue;
        internal static BlueprintFeature Observation;
        internal static T Make<T>(string key, Action<T> init) where T : SimpleBlueprint, new()
            => Create<T>("BlueMage_" + key, Rules.Id(key), init);

        internal static void CopyFields(object source, object target, Type stop)
        {
            for (var type = source.GetType(); type != stop; type = type.BaseType)
                foreach (var f in type.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    if (!f.IsNotSerialized && !f.IsInitOnly) f.SetValue(target, f.GetValue(source));
        }

        internal static void Label(BlueprintUnitFact fact, string key)
        {
            SetField(fact,"m_DisplayName",Strings.L(key));
            SetField(fact,"m_Description",Strings.L(key + ".desc"));
            SetField(fact,"m_DescriptionShort",NoText());
        }

        static BlueprintSpellbook Book(string key, BlueprintSpellbook native, BlueprintSpellList list, bool blue)
        {
            var slots = Make<BlueprintSpellsTable>(key + "Slots", t => {
                t.Levels = native.SpellsPerDay.Levels.Select(row => new SpellsLevelEntry {
                    Count = row.Count.Select((n,tier) => tier == 0 || n < 0 || tier > 9 ? n :
                        blue ? Rules.Slots : Math.Max(0, n - Rules.Slots)).ToArray()
                }).ToArray();
            });
            return Make<BlueprintSpellbook>(key, b => {
                CopyFields(native, b, typeof(BlueprintScriptableObject));
                b.Name = Strings.L(key);
                SetField(b,"m_SpellsPerDay",Ref<BlueprintSpellsTableReference>(slots.AssetGuid.ToString()));
                SetField(b,"m_SpellList",Ref<BlueprintSpellListReference>(list.AssetGuid.ToString()));
                if (blue) {
                    b.AllSpellsKnown = false;
                    b.IsIgnoreAddSpellKnownTemporary = true;
                }
            });
        }

        static LevelEntry Row(int level, params BlueprintFeatureBase[] features)
        {
            var row = new LevelEntry { Level = level };
            row.SetFeatures(features);
            return row;
        }

        internal static void BuildAll()
        {
            Druid = Get<BlueprintCharacterClass>(Rules.Druid);
            var native = Get<BlueprintSpellbook>(Rules.DruidBook);
            var collection = Catalogue.All;
            if (collection.Select(t => t.Source).Distinct().Count() != 45 ||
                Enumerable.Range(1,9).Any(i => collection.Count(t => t.Tier == i) != 5 || collection.Count(t => t.Tier == i && t.Boss != null) != 1))
                throw new InvalidOperationException("Invalid Blue Mage catalogue.");
            foreach (var t in collection)
            {
                if (t.LegacySource != null) {
                    t.Spell = MarketTechniques.Build(t);
                    var previous = Get<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>(t.LegacySource);
                    // The old Protection imprint and buff must resolve while an existing save is being deserialized.
                    t.LegacySpell = t.LegacySource == MarketTechniques.OldJudgment
                        ? Imprints.Build(new Technique(1,t.LegacySource,"보호의 심판","Judgment of Protection"),previous) : previous;
                    continue;
                }
                var source = Get<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>(t.Source);
                if (native.SpellList.GetLevel(source) >= 0) throw new InvalidOperationException("Druid spell in catalogue: " + source.name);
                t.Spell = Imprints.Build(t,source);
            }
            var list = Make<BlueprintSpellList>("List", b => {
                b.SpellsByLevel = Enumerable.Range(0,10).Select(level => {
                    var row = new SpellLevelList(level);
                    foreach (var t in collection.Where(t => t.Tier == level))
                        row.SpellsRefs.Add(Ref<BlueprintAbilityReference>(t.Spell.AssetGuid.ToString()));
                    return row;
                }).ToArray();
            });
            Ordinary = Book("Ordinary", native, native.SpellList, false);
            Blue = Book("Blue", native, list, true);
            Observation = Make<BlueprintFeature>("Observation", b => {
                b.Ranks = 1; b.IsClassFeature = true;
                Label(b,"Observation");
                SetField(b,"m_Icon",collection[1].Spell.Icon);
            });
            var grant = new AddSpellbook();
            SetField(grant,"m_Spellbook",Ref<BlueprintSpellbookReference>(Blue.AssetGuid.ToString()));
            SetField(grant,"m_CasterLevel",new ContextValue { ValueType = ContextValueType.Rank });
            var rank = new ContextRankConfig();
            SetField(rank,"m_BaseValueType",ContextRankBaseValueType.ClassLevel);
            SetField(rank,"m_Class",new[]{Ref<BlueprintCharacterClassReference>(Rules.Druid)});
            AddComponents(Observation,rank,grant,new Learning());
            var removed = Druid.Progression.LevelEntries.Select(r => Row(r.Level,
                r.Features.Where(f => WildShape.Contains(f.AssetGuid.ToString())).ToArray())).Where(r => r.Features.Any()).ToArray();
            if (removed.Sum(r => r.Features.Count()) != 16 || removed.SelectMany(r => r.Features).Distinct().Count() != WildShape.Length)
                throw new InvalidOperationException("Druid wild shape progression changed.");
            Archetype = Make<BlueprintArchetype>("Archetype", a => {
                SetField(a,"m_ParentClass",Druid);
                SetField(a,"m_ReplaceSpellbook",Ref<BlueprintSpellbookReference>(Ordinary.AssetGuid.ToString()));
                a.LocalizedName = Strings.L("Archetype");
                a.LocalizedDescription = a.LocalizedDescriptionShort = Strings.L("Archetype.desc");
                a.RemoveFeatures = removed;
                a.AddFeatures = new[]{Row(1,Observation)};
            });
            RequireOwnLocalizedStrings();
            RequireOwnBuffFx(true);
            var old = (BlueprintArchetypeReference[])FindField(typeof(BlueprintCharacterClass),"m_Archetypes").GetValue(Druid);
            if (old.Any(r => r.Guid == Archetype.AssetGuid)) throw new InvalidOperationException("Duplicate Blue Mage.");
            SetField(Druid,"m_Archetypes",old.Concat(new[]{Ref<BlueprintArchetypeReference>(Archetype.AssetGuid.ToString())}).ToArray());
        }

        // Native DruidProgression feature identities, including its recurring extra use.
        static readonly string[] WildShape = { "0f31b23c2ab39354bbde4e33e8151495",
            "1368c7ce69702444893af5ffd3226e19",
            "19bb148cb92db224abb431642d10efeb",
            "253c0c0d00e50a24797445f20af52dc8",
            "6e4b88e2a044c67469c038ac2f09d061",
            "bddd46a6f6a3e6e4b99008dcf5271c3b",
            "c4d651bc0d4eabd41b08ee81bfe701d8",
            "e66154511a6f9fc49a9de644bd8922db",
            "f78260b9a089ccc44b55f0fed08b1752",
            "fe58dd496a36e274b86958f4677071b2" };
    }
}
