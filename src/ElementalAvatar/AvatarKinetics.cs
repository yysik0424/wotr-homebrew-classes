using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Class.Kineticist;

namespace ElementalAvatar
{
    internal static class AvatarKinetics
    {
        // Base-game BurnFeature's daily resource. The per-round resource is independent.
        static readonly BlueprintGuid DailyBurn = BlueprintGuid.Parse("066ac4b762e32be4b953703174ed925c");

        // Each pair is a parent blast and its separate, parentless kinetic blade payment ability.
        // The first four rows are from blueprints.zip; the last three from KEE 3.3.2 blueprints.txt.
        // Only simple and same-focus composite families belong here, including both blast choices
        // within Water, Air, Wood and Void. GUID comparison requires no optional assembly or cache load.
        static readonly Dictionary<BlueprintGuid,int> BlastElements = BuildFamilies();

        static Dictionary<BlueprintGuid,int> BuildFamilies()
        {
            var families = new Dictionary<BlueprintGuid,int>();
            void Family(int element, string parent, string blade)
            {
                families.Add(BlueprintGuid.Parse(parent), element);
                families.Add(BlueprintGuid.Parse(blade), element);
            }

            Family(0, "83d5873f306ac954cad95b6aeeeb2d8c", "879b666ce3247ed4b8aa379d5946c38e"); // fire
            Family(0, "d29186edb20be6449b23660b39435398", "1c35c032bb452014090d05130fa653df"); // blue flame
            Family(1, "d663a8d40be1e57478f34d6477a67270", "cf09fb24e432a5c49a1bd9add89699ee"); // water
            Family(1, "7980e876b0749fc47ac49b9552e259c1", "2312fb9314d9a99489ec32f8be57a87c"); // cold
            Family(1, "403bcf42f08ca70498432cf62abee434", "9b8ea70f14970f946ad6c26694062a3f"); // ice
            Family(2, "e53f34fb268a7964caf1566afb82dadd", "d386e82ad6ef52a4ab5251bc2dc6d93f"); // earth
            Family(2, "6276881783962284ea93298c1fe54c48", "b66add7c13a8398488ed3e915ade09d3"); // metal
            Family(3, "0ab1552e2ebdacf44bb7b20f5393366d", "77cb8c607b263194894a929c8ac59708"); // air
            Family(3, "45eb571be891c4c4581b6fcddda72bcd", "8d351d2c4af133a41b103aa25f0c38cc"); // electric
            Family(3, "b813ceb82d97eed4486ddd86d3f7771b", "4f6847c9d896da946b6d86bd513e76a9"); // thunderstorm
            // AirBlastBase lists this 2-burn arrow variant, but the native leaf's Parent points to EarthBlastBase.
            families.Add(BlueprintGuid.Parse("fea5c544704a4dd29a654316c52982c0"), 3);
            Family(4, "c7451e98f60f4f4fa46b0a5fedea29c1", "e7c2a4e7dcae40b09dda30a879123483"); // wood
            Family(4, "64e7aabc2b55441d8a2513533fff7eb8", "22d5001563c74bdfa6e0c5602fd11eef"); // positive
            Family(4, "815b096429ca401faa7c5979833a37de", "2846063b5b6e4fea9bee612c1e24dd60"); // verdant
            Family(5, "d927b99fb8a946c0831edfb97eb749a4", "1ec348ed9dcb437eb601f20b98f25181"); // gravity
            Family(5, "036de5238a1447a293e4e4749b6724eb", "4471efdc8c1440faba7110675ddb31af"); // negative
            Family(5, "ec30ffe2d10543d9a2bb04b11e5b1e3d", "6b2bed26fcd847c1a571b5f2ea6cea0a"); // void
            Family(6, "ac038f9898ef4ba7b46bfcafdbc77818", "5d81270056d24a2e88df79dfb983cbcd"); // telekinetic
            Family(6, "8dacff62b4a8413bbfb299458cf94839", "0b8bc0ee998a41508052ca7ff31c14f8"); // force
            return families;
        }

        internal static bool IsAvatar(UnitDescriptor owner) =>
            Blueprints.Archetype != null && owner?.Progression?.IsArchetype(Blueprints.Archetype) == true;

        internal static StatType BurnResourceStat(StatType original, BlueprintAbilityResource resource, UnitDescriptor owner) =>
            original == StatType.Constitution && resource.AssetGuid == DailyBurn && IsAvatar(owner)
                ? StatType.Charisma : original;

        internal static void ReduceBlastBase(int element, BlueprintAbility ability, ref KineticistAbilityBurnCost cost)
        {
            if (cost.BlastBase <= 0 || ability == null) return;
            int family;
            if (!BlastElements.TryGetValue(ability.AssetGuid, out family))
            {
                var parent = ability.Parent;
                if (parent == null || !BlastElements.TryGetValue(parent.AssetGuid, out family)) return;
            }
            if (family == element) cost.Decrease(cost.BlastBase, KineticistBurnType.Blast);
        }
    }

    // This event is raised globally for a tooltip, affordability checks and payment alike.
    // The subscription exists only for the duration of this particular owner's form buff.
    public sealed class AvatarBurnReduction : UnitBuffComponentDelegate, IKineticistCalculateAbilityCostHandler
    {
        public int Element;
        public void HandleKineticistCalculateAbilityCost(UnitDescriptor caster, BlueprintAbility ability, ref KineticistAbilityBurnCost cost)
        {
            if (cost.BlastBase > 0 && caster != null && caster.Unit == Owner && AvatarKinetics.IsAvatar(caster))
                AvatarKinetics.ReduceBlastBase(Element, ability, ref cost);
        }
    }

    [HarmonyPatch(typeof(UnitPartKineticist), nameof(UnitPartKineticist.Setup))]
    internal static class AvatarPartSettings
    {
        static readonly BlueprintGuid BurnFeature = BlueprintGuid.Parse("57e3577a0eb53294e9d7cc649d5239a3");
        static readonly MethodInfo CloneSettings = typeof(object).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance);

        // Both initial activation and native OnPostLoad call Setup. The type getter is small
        // enough for Mono to inline, and the bonus getter also reads the settings field directly.
        // Copy this owner's settings at the point of use, after any expansion has added its blasts.
        static void Prefix(UnitPartKineticist __instance, ref AddKineticistPart __0)
        {
            if (__0.MainStat != StatType.Constitution || __0.OwnerBlueprint == null ||
                __0.OwnerBlueprint.AssetGuid != BurnFeature || !AvatarKinetics.IsAvatar(__instance.Owner)) return;
            __0 = (AddKineticistPart)CloneSettings.Invoke(__0, null);
            __0.MainStat = StatType.Charisma;
        }
    }

    [HarmonyPatch(typeof(BlueprintAbilityResource), nameof(BlueprintAbilityResource.GetMaxAmount))]
    internal static class AvatarBurnCapacity
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var resolve = AccessTools.DeclaredMethod(typeof(AvatarKinetics), nameof(AvatarKinetics.BurnResourceStat));
            int reads = 0;
            foreach (var code in instructions)
            {
                if (code.opcode == OpCodes.Callvirt && code.operand is MethodInfo call &&
                    call.DeclaringType == typeof(CharacterStats) && call.Name == nameof(CharacterStats.GetStat) && !call.IsGenericMethod)
                {
                    // Substitute the stat immediately before the engine applies its normal permanent
                    // bonus, minimum, cap and resource modifiers. Other resources use the same IL.
                    var resource = new CodeInstruction(OpCodes.Ldarg_0);
                    resource.labels.AddRange(code.labels);
                    code.labels.Clear();
                    yield return resource;
                    yield return new CodeInstruction(OpCodes.Ldarg_1);
                    yield return new CodeInstruction(OpCodes.Call, resolve);
                    reads++;
                }
                yield return code;
            }
            if (reads != 1) throw new InvalidOperationException("Elemental Avatar expected one resource stat lookup, found " + reads);
        }
    }
}
