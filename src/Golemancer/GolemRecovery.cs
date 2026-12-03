using System;
using HarmonyLib;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;

namespace Golemancer
{
    // Damage is serialized directly. Changes through the live property also cover
    // rest and abilities which restore HP without raising a healing rule.
    internal sealed class GolemRecovery : IDisposable
    {
        [ThreadStatic] static GolemRecovery current;
        readonly GolemRecovery previous;
        readonly UnitDescriptor target;
        readonly bool repair;

        internal GolemRecovery(UnitDescriptor target, bool repair)
        {
            this.target = target;
            this.repair = repair;
            previous = current;
            current = this;
        }

        public void Dispose() { current = previous; }
        internal static bool Permitted(UnitDescriptor unit, bool revive)
        {
            return current != null && ReferenceEquals(current.target, unit) && (!revive || current.repair);
        }
    }

    [HarmonyPatch(typeof(UnitDescriptor), "set_Damage")]
    internal static class GolemDamageRecovery
    {
        static bool Prefix(UnitDescriptor __instance, int __0) =>
            __0 >= __instance.Damage || !GolemWeaponEligibility.IsGolem(__instance) || GolemRecovery.Permitted(__instance, false);
    }

    [HarmonyPatch(typeof(UnitDescriptor), nameof(UnitDescriptor.Resurrect), typeof(UnitEntityData), typeof(float), typeof(bool), typeof(bool))]
    internal static class GolemRevival
    {
        static bool Prefix(UnitDescriptor __instance) =>
            !GolemWeaponEligibility.IsGolem(__instance) || GolemRecovery.Permitted(__instance, true);
    }

    [HarmonyPatch(typeof(RuleHealDamage), nameof(RuleHealDamage.OnTrigger))]
    internal static class GolemHealingRule
    {
        static bool Prefix(RuleHealDamage __instance, out GolemRecovery __state)
        {
            __state = null;
            var target = __instance.Target.Descriptor;
            if (!GolemWeaponEligibility.IsGolem(target)) return true;
            if (!ReferenceEquals(__instance.Initiator, __instance.Target)) return false;
            var id = __instance.SourceFact?.Blueprint.AssetGuid.ToString();
            if (id != Guids.Game.FastHealing5 && id != Guids.Game.FastHealing20 && id != Guids.OverdriveEffectConjuration) return false;
            __state = new GolemRecovery(target, false);
            return true;
        }

        static void Finalizer(GolemRecovery __state) { __state?.Dispose(); }
    }
}
