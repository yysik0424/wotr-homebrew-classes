using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using HarmonyLib;
using Kingmaker.UI;
using Kingmaker.UI.MVVM._VM.ActionBar;
using Kingmaker.UI.UnitSettings;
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
                var candidates = entries.Where(e => greater ? e.Tier > 6 || e.Domains.Count > 0 : e.Tier <= 6 && (e.Lesson != null || e.Leaves.Length > 1)).ToArray();
                var clear = Ability(greater ? "DoctrineClear" : "DoctrineNoSupport", null);
                AddComponents(clear, new DoctrineChoice { Greater = greater, Clear = true });
                choices.Add(clear);
                foreach (var group in candidates.GroupBy(e => (e.Root, Domain: greater && e.Tier <= 6)))
                {
                    var sources = group.ToArray();
                    foreach (var leaf in sources[0].Leaves)
                    {
                        var choice = Ability((group.Key.Domain ? "DoctrineDomain" : key) + group.Key.Root.AssetGuid + leaf.AssetGuid, leaf);
                        AddComponents(choice, new DoctrineChoice { Greater = greater && !group.Key.Domain, Domain = group.Key.Domain, Support = !greater && sources.Any(e => e.Lesson != null), Sources = sources, Leaf = leaf });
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
        public bool IsActionBarSelectionActive(AbilityData ability)
        {
            var owner = ability.Caster.Unit;
            return Preparation ? Doctrine.Prepared(owner) != null :
                Doctrine.ActiveSupport(owner, Doctrine.Memory(owner), Doctrine.Tier(owner)) != null;
        }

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
        public bool IsActionBarSelectionActive(AbilityData ability)
        {
            if (Clear) return false;
            var owner = ability.Caster.Unit;
            var memory = Doctrine.Memory(owner);
            return memory != null && Current(owner, memory) && Available(owner);
        }

        internal Doctrine.Entry[] Sources;
        internal BlueprintAbility Leaf;
        internal bool Greater, Domain, Support, Clear;

        bool Available(UnitEntityData owner)
        {
            if (owner == null) return false;
            if (Clear) return Greater ? !string.IsNullOrEmpty(Doctrine.Memory(owner)?.UpperRoot)
                : Doctrine.ActiveSupport(owner, Doctrine.Memory(owner), Doctrine.Tier(owner)) != null;
            int tier = Doctrine.Tier(owner);
            var domains = Doctrine.DomainsOf(owner);
            return Sources.Any(e => e.Tier <= tier && (Domain ? e.Domains.Overlaps(domains) : Greater ? e.Available(owner, tier, domains) : e.IsGeneral(owner)));
        }

        bool Current(UnitEntityData owner, DoctrineMemory.Preparation memory)
        {
            if (Clear) return false;
            var e = Sources[0];
            if (Support && Doctrine.ActiveSupport(owner, memory, Doctrine.Tier(owner))?.Root != e.Root) return false;
            return Greater || Domain ? memory.LowerDomain == Domain && memory.UpperRoot == e.Root.AssetGuid.ToString() && memory.UpperLeaf == Leaf.AssetGuid.ToString()
                : Doctrine.Resolve(e, memory) == Leaf;
        }

        public bool IsAbilityVisible(AbilityData ability) => Available(ability.Caster?.Unit);
        public bool IsAbilityRestrictionPassed(AbilityData ability)
        {
            var owner = ability.Caster?.Unit;
            var state = Doctrine.Memory(owner);
            return state != null && Available(owner) && !Current(owner, state);
        }
        public string GetAbilityRestrictionUIText() => Strings.L("Doctrine.Selected").ToString();

        public override void Apply(AbilityExecutionContext context, TargetWrapper target) => Select(context.MaybeCaster);

        internal void Select(UnitEntityData owner)
        {
            var state = Doctrine.Memory(owner);
            if (state == null || !Available(owner) || Current(owner, state)) return;
            if (Clear)
            {
                if (Greater) Doctrine.ClearPreparation(owner);
                else state.SupportRoot = string.Empty;
            }
            else if (Greater || Domain)
            {
                state.LowerDomain = Domain;
                state.UpperRoot = Sources[0].Root.AssetGuid.ToString();
                state.UpperLeaf = Leaf.AssetGuid.ToString();
            }
            else
            {
                string rootId = Sources[0].Root.AssetGuid.ToString();
                if (Support) state.SupportRoot = rootId;
                if (Sources[0].Leaves.Length > 1) state.Variants[rootId] = Leaf.AssetGuid.ToString();
            }
            EventBus.RaiseEvent<IUnitActionBarUpdateHandler>(h => h.HandleActionBarUpdated());
        }
    }

    // These free configuration choices take effect on click, including while the game is paused.
    [HarmonyPatch(typeof(ActionBarSlotVM), nameof(ActionBarSlotVM.OnMainClick))]
    internal static class DoctrineClick
    {
        static bool Prefix(ActionBarSlotVM __instance)
        {
            if (!TrySelect(__instance.MechanicActionBarSlot)) return true;
            EventBus.RaiseEvent<IActionBarConvertedCloseHandler>(h => h.ActionBarConvertedConfirmRequest());
            return false;
        }

        internal static bool TrySelect(MechanicActionBarSlot slot)
        {
            var data = (slot as MechanicActionBarSlotSpontaneusConvertedSpell)?.Spell ??
                (slot as MechanicActionBarSlotAbility)?.Ability;
            var choice = data?.Blueprint.GetComponent<DoctrineChoice>();
            if (choice == null || data.Caster?.Unit == null) return false;
            choice.Select(data.Caster.Unit);
            return true;
        }
    }

    // QuickCast calls the mechanic slot directly, including while paused.
    [HarmonyPatch]
    internal static class DoctrineSlotClick
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(MechanicActionBarSlotAbility), nameof(MechanicActionBarSlot.OnClick));
            yield return AccessTools.DeclaredMethod(typeof(MechanicActionBarSlotSpontaneusConvertedSpell), nameof(MechanicActionBarSlot.OnClick));
        }
        static bool Prefix(MechanicActionBarSlot __instance) => !DoctrineClick.TrySelect(__instance);
    }
}
