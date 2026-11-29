using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.FactLogic;

namespace DivineVessel
{
    internal static class FaithDomain
    {
        // This native domain power sets its own Wisdom DC but omits the native domain flag.
        static readonly BlueprintGuid scalykind = BlueprintGuid.Parse("8050cf5b55b04c1ca41705a9ed51ba2a");
        static readonly Dictionary<BlueprintGuid,HashSet<BlueprintGuid>> grants = new Dictionary<BlueprintGuid,HashSet<BlueprintGuid>>();

        internal static bool IsDomainPower(BlueprintAbility ability) => ability != null &&
            (ability.IsDomainAbility || ability.AssetGuid == scalykind || ability.Parent?.IsDomainAbility == true);

        static HashSet<BlueprintGuid> Grants(BlueprintGuid domain)
        {
            if (grants.TryGetValue(domain,out var result)) return result;
            result = new HashSet<BlueprintGuid>();
            void Visit(BlueprintUnitFact fact)
            {
                if (fact == null || !result.Add(fact.AssetGuid)) return;
                if (fact is BlueprintProgression progression)
                    foreach (var entry in progression.LevelEntries.SelectMany(e => e.Features)) Visit(entry);
                foreach (var resource in fact.GetComponents<AddAbilityResources>())
                    if (resource.Resource != null) result.Add(resource.Resource.AssetGuid);
                foreach (var feature in fact.GetComponents<AddFeatureOnClassLevel>()) Visit(feature.Feature);
                foreach (var entry in fact.GetComponents<AddFacts>().SelectMany(a => a.Facts)) Visit(entry);
                foreach (var spell in fact.GetComponents<ReplaceAbilitiesStat>().SelectMany(r => r.Ability)) Visit(spell);
                foreach (var variant in fact.GetComponents<AbilityVariants>().SelectMany(v => v.Variants)) Visit(variant);
            }
            Visit(ResourcesLibrary.BlueprintsCache.Load(domain) as BlueprintUnitFact);
            grants.Add(domain,result);
            return result;
        }

        internal static bool Selected(UnitDescriptor owner,BlueprintGuid id) => Faith.IsVessel(owner) &&
            Doctrine.DomainsOf(owner.Unit).Any(domain => Grants(domain).Contains(id));

        internal static StatType PowerStat(StatType original, RuleCalculateAbilityParams evt)
        {
            var ability = evt.Blueprint as BlueprintAbility;
            if (evt.ReplaceStat != StatType.Wisdom || !IsDomainPower(ability)) return original;
            return Selected(evt.Initiator?.Descriptor,ability.AssetGuid) ? StatType.Charisma : original;
        }

        internal static StatType ResourceStat(StatType original, BlueprintAbilityResource resource, UnitDescriptor owner)
        {
            if (!resource.IsDomainAbility || (original != StatType.Wisdom && original != StatType.Intelligence)) return original;
            return Selected(owner,resource.AssetGuid) ? StatType.Charisma : original;
        }

        // Both native implementations optionally substitute Intelligence for a Living Grimoire before
        // reading a stat. Change only the final stat operand, preserving subsequent clamps, class
        // scaling, temporary-stat rules, difficulty modifiers and external resource bonuses.
        internal static IEnumerable<CodeInstruction> AtStatRead(IEnumerable<CodeInstruction> instructions,bool resource)
        {
            int count = 0;
            var resolver = AccessTools.Method(typeof(FaithDomain),resource ? nameof(ResourceStat) : nameof(PowerStat));
            foreach (var code in instructions)
            {
                if (code.opcode == OpCodes.Callvirt && code.operand is MethodInfo call &&
                    call.DeclaringType == typeof(CharacterStats) && call.Name == nameof(CharacterStats.GetStat) &&
                    call.IsGenericMethod != resource)
                {
                    count++;
                    var argument = new CodeInstruction(OpCodes.Ldarg_0);
                    argument.labels.AddRange(code.labels);
                    code.labels.Clear();
                    yield return argument;
                    if (resource) yield return new CodeInstruction(OpCodes.Ldarg_1);
                    yield return new CodeInstruction(OpCodes.Call,resolver);
                }
                yield return code;
            }
            if (count != 1) throw new InvalidOperationException("Divine Vessel expected one domain stat read, found " + count);
        }
    }

    [HarmonyPatch(typeof(BlueprintAbilityResource),nameof(BlueprintAbilityResource.GetMaxAmount))]
    internal static class DomainDailyUses
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            => FaithDomain.AtStatRead(instructions,true);
    }

    [HarmonyPatch(typeof(RuleCalculateAbilityParams),nameof(RuleCalculateAbilityParams.OnTrigger))]
    internal static class DomainDC
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            => FaithDomain.AtStatRead(instructions,false);
    }
}
