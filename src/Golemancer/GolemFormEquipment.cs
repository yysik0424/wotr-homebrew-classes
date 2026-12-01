using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;

namespace Golemancer
{
    // The animation sequencer may permute AttackHandInfo objects after the full attack
    // has been assembled. Keep the normal per-slam animations and their set order.
    [HarmonyPatch(typeof(UnitAttack), "TryToReorder")]
    internal static class GolemSlamOrder
    {
        static bool Prefix(UnitAttack __instance, ref bool __result)
        {
            if (!GolemWeaponEligibility.IsGolem(__instance.Executor?.Descriptor)) return true;
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(ItemEntityWeapon), "CanBeEquippedInternal")]
    internal static class GolemWeaponEligibility
    {
        internal static bool IsGolem(UnitDescriptor unit)
        {
            return GolemUnit.Unit != null && unit != null &&
                ReferenceEquals(unit.OriginalBlueprint ?? unit.Blueprint, GolemUnit.Unit);
        }

        static void Postfix(UnitDescriptor __0, ref bool __result)
        {
            if (!__result && IsGolem(__0)) __result = true;
        }
    }

    // Keep the native polymorph combat hands and their locks. Only the lock taken
    // on each ordinary inventory slot, and the native armor/shield suppression,
    // need an exception on this pet. Other sources retain ownership of their locks.
    [HarmonyPatch]
    internal static class GolemFormEquipment
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var name in new[] { "GeneratePolymorphEquipment", "ClearPolymorphEquipment", "PostLoad" })
                yield return AccessTools.DeclaredMethod(typeof(UnitBody), name) ?? throw new MissingMethodException(name);
        }

        static void LockSlot(ItemSlot slot)
        {
            if (!GolemWeaponEligibility.IsGolem(slot.Owner)) slot.Lock.Retain();
        }

        static void UnlockSlot(ItemSlot slot)
        {
            if (!GolemWeaponEligibility.IsGolem(slot.Owner)) slot.Lock.Release();
        }

        static void Deactivate(ItemSlot slot)
        {
            if (!GolemWeaponEligibility.IsGolem(slot.Owner)) slot.RetainDeactivateFlag();
        }

        static void Reactivate(ItemSlot slot)
        {
            if (!GolemWeaponEligibility.IsGolem(slot.Owner)) slot.ReleaseDeactivateFlag();
        }

        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var code = instructions.ToList();
            bool closing = original.Name == "ClearPolymorphEquipment";
            var lockField = AccessTools.Field(typeof(ItemSlot), nameof(ItemSlot.Lock));
            var lockMethod = AccessTools.Method(typeof(CountableFlag), closing ? "Release" : "Retain");
            var deactivateMethod = AccessTools.Method(typeof(ItemSlot), closing ? "ReleaseDeactivateFlag" : "RetainDeactivateFlag");
            int equipmentLoops = 0, suppressions = 0;
            for (int i = 1; i < code.Count; i++)
            {
                var ins = code[i];
                if (ins.Calls(deactivateMethod))
                {
                    ins.opcode = OpCodes.Call;
                    ins.operand = AccessTools.Method(typeof(GolemFormEquipment), closing ? nameof(Reactivate) : nameof(Deactivate));
                    suppressions++;
                }
                else if (i >= 2 && ins.Calls(lockMethod) && code[i - 1].LoadsField(lockField) &&
                    code[i - 2].operand is MethodInfo current && current.Name == "get_Current" && current.ReturnType == typeof(ItemSlot))
                {
                    code[i - 1].opcode = OpCodes.Nop;
                    code[i - 1].operand = null;
                    ins.opcode = OpCodes.Call;
                    ins.operand = AccessTools.Method(typeof(GolemFormEquipment), closing ? nameof(UnlockSlot) : nameof(LockSlot));
                    equipmentLoops++;
                }
            }
            if (equipmentLoops != 1 || suppressions != (original.Name == "PostLoad" ? 1 : 2))
                throw new InvalidOperationException("Golemancer: unrecognized polymorph equipment flow in " + original);
            return code;
        }
    }
}
