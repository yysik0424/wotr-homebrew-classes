using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Stats;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace ManaShifter
{
    internal static class Blueprints
    {
        internal static BlueprintArchetype Archetype;

        internal static void BuildAll()
        {
            var cls = B.Shifter = Get<BlueprintCharacterClass>(Rules.Shifter);
            Mutations.Build();
            Forms.Build();
            var removed = new SortedDictionary<int, List<BlueprintFeatureBase>>();
            var added = new SortedDictionary<int, List<BlueprintFeatureBase>>();
            foreach (var level in Rules.FormLevels)
            {
                Remove(level, Rules.Aspect);
                Add(level, Forms.Selection);
            }
            foreach (var level in Rules.MutationLevels) Add(level, Mutations.Selection);
            Remove(2, Rules.Track);
            Remove(3, Rules.Woodland);
            Remove(4, Rules.Major);
            Remove(6, Rules.Fury);
            Remove(9, Rules.Two);
            Remove(14, Rules.Three);
            Remove(17, Rules.CriticalClaws);
            Remove(19, Rules.PenetratingClaws);
            Remove(20, Rules.Final);
            Add(1, Mutations.Elemental, Forms.MinorPool);
            Add(Rules.MajorFormLevel, Forms.MajorUnlock);
            Add(9, Forms.CombineTwo);
            Add(14, Forms.CombineThree);
            Add(17, Get<BlueprintFeature>(Rules.RetainedClaws), Mutations.Crystal);
            Add(20, Forms.CombineFive, Mutations.Perfect);

            Archetype = B.Make<BlueprintArchetype>("Archetype", a => {
                SetField(a, "m_ParentClass", cls);
                a.LocalizedName = Strings.L("Archetype.name");
                a.LocalizedDescription = a.LocalizedDescriptionShort = Strings.L("Archetype.desc");
                a.OverrideAttributeRecommendations = true;
                a.RecommendedAttributes = new[] { StatType.Strength, StatType.Wisdom };
                a.NotRecommendedAttributes = new StatType[0];
                a.RemoveFeatures = Rows(removed);
                a.AddFeatures = Rows(added);
            });
            RequireOwnLocalizedStrings();
            RequireOwnBuffFx(true);
            var original = (BlueprintArchetypeReference[])FindField(typeof(BlueprintCharacterClass), "m_Archetypes").GetValue(cls);
            if (original.Any(r => r.Guid == Archetype.AssetGuid))
                throw new InvalidOperationException("Mana Shifter already registered");
            SetField(cls, "m_Archetypes", original.Concat(new[] { Ref<BlueprintArchetypeReference>(Archetype.AssetGuid.ToString()) }).ToArray());

            void Add(int level, params BlueprintFeatureBase[] facts) => Append(added, level, facts);
            void Remove(int level, string guid)
            {
                var fact = Get<BlueprintFeature>(guid);
                if (!cls.Progression.LevelEntries.Any(row => row.Level == level && row.Features.Contains(fact)))
                    throw new InvalidOperationException("Shifter level " + level + " lacks expected feature " + guid);
                Append(removed, level, new[] { fact });
            }
        }

        static void Append(SortedDictionary<int, List<BlueprintFeatureBase>> rows, int level, BlueprintFeatureBase[] facts)
        {
            if (!rows.TryGetValue(level, out var list)) rows.Add(level, list = new List<BlueprintFeatureBase>());
            foreach (var fact in facts)
            {
                if (fact == null || list.Contains(fact))
                    throw new InvalidOperationException("Missing or duplicate Mana Shifter feature at level " + level);
                list.Add(fact);
            }
        }

        static LevelEntry[] Rows(SortedDictionary<int, List<BlueprintFeatureBase>> rows)
            => rows.Select(pair => {
                var row = new LevelEntry { Level = pair.Key };
                row.SetFeatures(pair.Value.ToArray());
                return row;
            }).ToArray();
    }
}
