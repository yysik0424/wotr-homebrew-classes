using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UI;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace DivineVessel
{
    internal static class DoctrineMenu
    {
        static readonly FieldInfo name = FindField(typeof(BlueprintUnitFact), "m_DisplayName");
        static readonly FieldInfo description = FindField(typeof(BlueprintUnitFact), "m_Description");

        internal static void UseSpellText(BlueprintUnitFact fact, BlueprintAbility source)
        {
            name.SetValue(fact, name.GetValue(source));
            description.SetValue(fact, description.GetValue(source));
            SetField(fact, "m_DescriptionShort", NoText());
            SetField(fact, "m_Icon", source.Icon);
        }

        internal static void Build(List<Doctrine.Entry> entries)
        {
            foreach (bool greater in new[] { false, true })
            {
                string key = greater ? "DoctrineUpper" : "DoctrineLower";
                var root = Ability(key, null);
                var choices = new List<BlueprintAbility>();
                var candidates = entries.Where(e => greater ? e.Tier > 6 || e.Domains.Count > 0 : e.Tier <= 6 && e.Leaves.Length > 1).ToArray();
                if (greater)
                {
                    var clear = Ability("DoctrineClear", null);
                    AddComponents(clear, new DoctrineChoice { Greater = true, Clear = true });
                    choices.Add(clear);
                }
                foreach (var group in candidates.GroupBy(e => (e.Root, Domain: greater && e.Tier <= 6)))
                {
                    var sources = group.ToArray();
                    foreach (var leaf in sources[0].Leaves)
                    {
                        var choice = Ability((group.Key.Domain ? "DoctrineDomain" : key) + group.Key.Root.AssetGuid + leaf.AssetGuid, leaf);
                        AddComponents(choice, new DoctrineChoice { Greater = greater && !group.Key.Domain, Domain = group.Key.Domain, Sources = sources, Leaf = leaf });
                        choices.Add(choice);
                    }
                }
                foreach (var choice in choices)
                    SetField(choice, "m_Parent", Ref<BlueprintAbilityReference>(root.AssetGuid.ToString()));
                var variants = new AbilityVariants();
                SetField(variants, "m_Variants", choices.Select(c => Ref<BlueprintAbilityReference>(c.AssetGuid.ToString())).ToArray());
                AddComponents(root, variants, new DoctrineMenuVisibility { Candidates = candidates, Preparation = greater });
                Blueprints.Grant(Blueprints.Training, root);
            }
        }

        static BlueprintAbility Ability(string key, BlueprintAbility source)
        {
            return Blueprints.Make<BlueprintAbility>(key, a => {
                if (source == null) Blueprints.Name(a, key, Blueprints.HealLiving.Icon);
                else UseSpellText(a, source);
                a.Type = AbilityType.Supernatural;
                a.ActionType = UnitCommand.CommandType.Free;
                a.Range = AbilityRange.Personal;
                a.CanTargetSelf = true;
                a.CanTargetEnemies = a.CanTargetFriends = a.CanTargetPoint = false;
                a.SpellResistance = false;
                a.LocalizedSavingThrow = a.LocalizedDuration = NoText();
            });
        }
    }

    public sealed class DoctrineMenuVisibility : BlueprintComponent, IAbilityVisibilityProvider
    {
        internal Doctrine.Entry[] Candidates;
        internal bool Preparation;
        public bool IsAbilityVisible(AbilityData ability)
        {
            var owner = ability.Caster?.Unit;
            if (owner == null) return false;
            int tier = Doctrine.Tier(owner);
            var domains = Doctrine.DomainsOf(owner);
            return Candidates.Any(e => e.Tier <= tier && (Preparation ? e.Tier > 6 ? e.Available(owner, tier, domains) : e.Domains.Overlaps(domains) : e.IsGeneral(owner)));
        }
    }

    public sealed class DoctrineChoice : AbilityApplyEffect, IAbilityVisibilityProvider, IAbilityRestriction
    {
        internal Doctrine.Entry[] Sources;
        internal BlueprintAbility Leaf;
        internal bool Greater, Domain, Clear;

        bool Available(UnitEntityData owner)
        {
            if (owner == null) return false;
            if (Clear) return !string.IsNullOrEmpty(Doctrine.Memory(owner)?.UpperRoot);
            int tier = Doctrine.Tier(owner);
            var domains = Doctrine.DomainsOf(owner);
            return Sources.Any(e => e.Tier <= tier && (Domain ? e.Domains.Overlaps(domains) : Greater ? e.Available(owner, tier, domains) : e.IsGeneral(owner)));
        }

        bool Current(DoctrineMemory.Preparation memory)
        {
            if (Clear) return string.IsNullOrEmpty(memory.UpperRoot);
            var e = Sources[0];
            return Greater || Domain ? memory.LowerDomain == Domain && memory.UpperRoot == e.Root.AssetGuid.ToString() && memory.UpperLeaf == Leaf.AssetGuid.ToString()
                : Doctrine.Resolve(e, memory) == Leaf;
        }

        public bool IsAbilityVisible(AbilityData ability) => Available(ability.Caster?.Unit);
        public bool IsAbilityRestrictionPassed(AbilityData ability)
        {
            var owner = ability.Caster?.Unit;
            var state = Doctrine.Memory(owner);
            return state != null && Available(owner) && !Current(state);
        }
        public string GetAbilityRestrictionUIText() => Strings.L("Doctrine.Selected").ToString();

        public override void Apply(AbilityExecutionContext context, TargetWrapper target)
        {
            var owner = context.MaybeCaster;
            var state = Doctrine.Memory(owner);
            if (state == null || !Available(owner)) return;
            if (Clear) Doctrine.ClearPreparation(owner);
            else if (Greater || Domain)
            {
                state.LowerDomain = Domain;
                state.UpperRoot = Sources[0].Root.AssetGuid.ToString();
                state.UpperLeaf = Leaf.AssetGuid.ToString();
            }
            else state.Variants[Sources[0].Root.AssetGuid.ToString()] = Leaf.AssetGuid.ToString();
            EventBus.RaiseEvent<IUnitActionBarUpdateHandler>(h => h.HandleActionBarUpdated());
        }
    }
}
