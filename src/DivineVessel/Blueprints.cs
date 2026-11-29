using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using UnityEngine;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace DivineVessel
{
    internal static class Blueprints
    {
        internal static BlueprintCharacterClass Cleric;
        internal static BlueprintArchetype Archetype;
        internal static BlueprintFeature Training;
        internal static BlueprintAbilityResource Pool;
        internal static BlueprintAbility HealLiving, HealUndead;
        internal static readonly HashSet<BlueprintAbility> Channels = new HashSet<BlueprintAbility>();

        internal static T Make<T>(string key, Action<T> init) where T : SimpleBlueprint, new()
            => Create<T>("DivineVessel_" + key, Rules.Id(key), init);

        internal static void Name(BlueprintUnitFact fact, string key, Sprite icon)
        {
            SetField(fact, "m_DisplayName", Strings.L(key + ".name"));
            SetField(fact, "m_Description", Strings.L(key + ".desc"));
            SetField(fact, "m_DescriptionShort", NoText());
            SetField(fact, "m_Icon", icon);
            if (fact is BlueprintAbility ability) ability.LocalizedDuration = ability.LocalizedSavingThrow = NoText();
        }

        internal static BlueprintFeature Feature(string key, Sprite icon)
            => Make<BlueprintFeature>(key, f => { Name(f, key, icon); f.Ranks = 1; f.IsClassFeature = true; });

        internal static void Grant(BlueprintFeature feature, params BlueprintUnitFact[] facts)
        {
            var grant = new AddFacts();
            SetField(grant, "m_Facts", facts.Select(f => Ref<BlueprintUnitFactReference>(f.AssetGuid.ToString())).ToArray());
            AddComponents(feature, grant);
        }

        static LevelEntry Row(int level, params BlueprintFeatureBase[] facts)
        {
            var row = new LevelEntry { Level = level };
            row.SetFeatures(facts);
            return row;
        }

        static BlueprintAbility Command(string key, bool personal)
        {
            var ability = Make<BlueprintAbility>(key + "Ability", a => {
                Name(a, key, HealLiving.Icon);
                a.ActionType = UnitCommand.CommandType.Free;
                a.Type = AbilityType.Supernatural;
                a.Range = personal ? AbilityRange.Personal : AbilityRange.Long;
                a.CanTargetSelf = true;
                a.CanTargetEnemies = a.CanTargetPoint = !personal;
                a.CanTargetFriends = !personal;
                a.SpellResistance = false;
            });
            AddComponents(ability, new ChangeChannelFocus { PrepareSwift = personal });
            return ability;
        }

        internal static void BuildAll()
        {
            Cleric = Get<BlueprintCharacterClass>(Rules.Cleric);
            Pool = Get<BlueprintAbilityResource>(Rules.ChannelPool);
            Channels.Add(HealLiving = Get<BlueprintAbility>(Rules.HealLiving));
            Channels.Add(HealUndead = Get<BlueprintAbility>(Rules.HealUndead));
            Channels.Add(Get<BlueprintAbility>(Rules.HarmLiving));
            Channels.Add(Get<BlueprintAbility>(Rules.HarmUndead));
            var progression = Cleric.Progression;
            var lost = new[] { Get<BlueprintFeature>(Rules.Orisons), Get<BlueprintFeature>(Rules.FullCaster) };
            if (lost.Any(f => !progression.LevelEntries.Single(r => r.Level == 1).Features.Contains(f)))
                throw new InvalidOperationException("Cleric starting features changed");
            Archetype = Make<BlueprintArchetype>("Archetype", a => {
                SetField(a, "m_ParentClass", Cleric);
                a.RemoveSpellbook = true;
                a.LocalizedName = Strings.L("Archetype.name");
                a.LocalizedDescription = a.LocalizedDescriptionShort = Strings.L("Archetype.desc");
                a.OverrideAttributeRecommendations = true;
                a.RecommendedAttributes = new[]{ StatType.Charisma };
                a.NotRecommendedAttributes = new StatType[0];
                a.RemoveFeatures = new[] { Row(1, lost) };
            });
            Training = Feature("Training", HealLiving.Icon);
            AddComponents(Training, new VesselChannel());
            Grant(Training, Command("Focus", false));
            Faith.Build();
            Doctrine.Build();
            var rows = new List<LevelEntry> { Row(1, Training, Doctrine.Selection(1)), Row(2, Feature("Hallowed", HealLiving.Icon)) };
            for (int tier = 2; tier <= 9; tier++) rows.Add(Row(tier * 2 - 1, Doctrine.Selection(tier)));
            var swift = Feature("Swift", HealLiving.Icon);
            Grant(swift, Command("Swift", true));
            rows.Add(Row(20, swift));
            Archetype.AddFeatures = rows.ToArray();
            RequireOwnLocalizedStrings();
            RequireOwnBuffFx(false);
            var existing = (BlueprintArchetypeReference[])FindField(typeof(BlueprintCharacterClass), "m_Archetypes").GetValue(Cleric);
            if (existing.Any(r => r.Guid == Archetype.AssetGuid)) throw new InvalidOperationException("Duplicate Divine Vessel");
            SetField(Cleric, "m_Archetypes", existing.Concat(new[] { Ref<BlueprintArchetypeReference>(Archetype.AssetGuid.ToString()) }).ToArray());
        }
    }
}
