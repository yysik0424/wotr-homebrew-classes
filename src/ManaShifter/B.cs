using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using UnityEngine;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace ManaShifter
{
    internal static class StringsTable
    {
        internal static readonly Dictionary<string, (string ko, string en)> Table =
            new Dictionary<string, (string ko, string en)> {
                { "Archetype.name", ("마나 쉬프터", "Mana Shifter") },
                { "Archetype.desc", ("마법 야수의 모습을 배우고 자연 무기에 원소 마력을 담습니다. 성장하면서 다섯 형상과 네 가지 메타매직 변이를 고릅니다. 17레벨에는 스스로 마나 결정체가 됩니다.",
                    "Assume the forms of magical beasts and imbue your natural weapons with elemental power. Choose five aspects and four metamorphic techniques as you advance. At level 17, become a living mana crystal.") }
            };

        static StringsTable()
        {
            Mutations.RegisterText();
            BeastEffects.RegisterText();
            Forms.RegisterText();
        }
    }

    internal static class B
    {
        internal static BlueprintCharacterClass Shifter;

        internal static void Text(string key, string ko, string en, string descKo, string descEn)
        {
            AddText(key + ".name", ko, en);
            AddText(key + ".desc", descKo, descEn);
        }

        internal static void AddText(string key, string ko, string en)
        {
            var value = (ko, en);
            if (string.IsNullOrWhiteSpace(ko) || string.IsNullOrWhiteSpace(en))
                throw new ArgumentException("Empty Mana Shifter localization: " + key);
            if (StringsTable.Table.TryGetValue(key, out var previous) && !previous.Equals(value))
                throw new InvalidOperationException("Conflicting Mana Shifter localization: " + key);
            StringsTable.Table[key] = value;
        }

        internal static T Make<T>(string key, Action<T> init) where T : SimpleBlueprint, new()
            => Create<T>("ManaShifter_" + key, Rules.Id(key), init);

        internal static void Name(BlueprintUnitFact fact, string key, Sprite icon)
        {
            SetField(fact, "m_DisplayName", Strings.L(key + ".name"));
            SetField(fact, "m_Description", Strings.L(key + ".desc"));
            SetField(fact, "m_DescriptionShort", NoText());
            SetField(fact, "m_Icon", icon);
            if (fact is BlueprintAbility ability)
                ability.LocalizedDuration = ability.LocalizedSavingThrow = NoText();
        }

        internal static BlueprintFeature Feature(string key, Sprite icon)
            => Make<BlueprintFeature>(key, f => { Name(f, key, icon); f.Ranks = 1; f.IsClassFeature = true; });

        internal static BlueprintBuff Buff(string key, Sprite icon)
            => Make<BlueprintBuff>(key, b => {
                Name(b, key, icon);
                b.FxOnStart = new PrefabLink();
                EmptyFxOnRemove(b);
            });

        internal static void Grant(BlueprintFeature feature, params BlueprintUnitFact[] facts)
        {
            var grant = new AddFacts();
            SetField(grant, "m_Facts", facts.Select(f => Ref<BlueprintUnitFactReference>(f.AssetGuid.ToString())).ToArray());
            AddComponents(feature, grant);
        }

        internal static BlueprintFeatureSelection Selection(string key, Sprite icon, params BlueprintFeature[] choices)
            => Make<BlueprintFeatureSelection>(key, f => {
                Name(f, key, icon);
                f.Ranks = 1;
                f.IsClassFeature = true;
                var refs = choices.Select(c => Ref<BlueprintFeatureReference>(c.AssetGuid.ToString())).ToArray();
                SetField(f, "m_AllFeatures", refs);
                SetField(f, "m_Features", refs);
            });
    }
}
