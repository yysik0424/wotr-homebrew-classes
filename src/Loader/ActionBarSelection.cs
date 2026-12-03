using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.FactLogic;

namespace HomebrewClasses.Loader
{
    internal static class ActionBarSelection
    {
        static readonly Dictionary<BlueprintAbility, Func<AbilityData, bool>> readers =
            new Dictionary<BlueprintAbility, Func<AbilityData, bool>>();
        static readonly Dictionary<Type, MethodInfo> methods = new Dictionary<Type, MethodInfo>();

        internal static void Install(Action<string> error)
        {
            var harmony = new Harmony("HomebrewClasses.ActionBarSelection");
            try
            {
                harmony.Patch(AccessTools.DeclaredMethod(typeof(MechanicActionBarSlot), "IsActive"),
                    postfix: new HarmonyMethod(typeof(ActionBarSelection), nameof(AbilityState)));
                harmony.Patch(AccessTools.DeclaredMethod(typeof(MechanicActionBarSlotActivableAbility), "IsActive"),
                    postfix: new HarmonyMethod(typeof(ActionBarSelection), nameof(VariantMenuState)));
            }
            catch (Exception e)
            {
                harmony.UnpatchAll(harmony.Id);
                error("Action bar selection: " + e);
            }
        }

        // Cache only blueprint metadata. Two party members can select different options on the same blueprint.
        static Func<AbilityData, bool> Reader(BlueprintAbility blueprint)
        {
            if (readers.TryGetValue(blueprint, out var reader)) return reader;
            foreach (var component in blueprint.ComponentsArray)
            {
                var type = component?.GetType();
                if (type == null) continue;
                if (!methods.TryGetValue(type, out var method))
                {
                    if (ModuleLedger.Modules.Any(m => m.Id == type.Assembly.GetName().Name))
                        method = type.GetMethod("IsActionBarSelectionActive", BindingFlags.Instance | BindingFlags.Public,
                            null, new[] { typeof(AbilityData) }, null);
                    methods[type] = method;
                }
                if (method == null || method.ReturnType != typeof(bool)) continue;
                reader = (Func<AbilityData, bool>)Delegate.CreateDelegate(typeof(Func<AbilityData, bool>), component, method);
                break;
            }
            readers[blueprint] = reader;
            return reader;
        }

        static void AbilityState(MechanicActionBarSlot __instance, ref bool __result)
        {
            if (__result) return;
            var ability = (__instance as MechanicActionBarSlotAbility)?.Ability ??
                (__instance as MechanicActionBarSlotSpontaneusConvertedSpell)?.Spell ??
                (__instance as MechanicActionBarSlotSpell)?.Spell;
            if (ability?.Blueprint != null && ability.Caster?.Unit != null)
                __result = Reader(ability.Blueprint)?.Invoke(ability) == true;
        }

        static void VariantMenuState(MechanicActionBarSlotActivableAbility __instance, ref bool __result)
        {
            if (__result) return;
            var toggle = __instance.ActivatableAbility;
            if (toggle?.Owner == null || toggle.Blueprint.Buff != null ||
                toggle.Blueprint.GetComponent<ActivatableAbilityVariants>() == null ||
                toggle.Blueprint.GetComponent<ActivationDisable>() == null) return;
            __result = toggle.GetConversions().Any(child => child?.IsOn == true);
        }
    }
}
