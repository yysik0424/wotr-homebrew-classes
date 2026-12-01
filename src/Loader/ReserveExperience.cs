using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.QA.Statistics;
using Kingmaker.UnitLogic.Parts;

namespace HomebrewClasses.Loader
{
    internal static class ReserveExperience
    {
        internal static readonly string[] Options = { "끄기 / Off", "25%", "50%", "75%" };
        const int QuartersPerPoint = 4;
        const string RemainderPrefix = "HomebrewClasses.ReserveExperience.";
        static LoaderSettings settings;
        static Action<string> report;

        internal static void Install(LoaderSettings current, Action<string> error)
        {
            settings = current;
            report = error;
            if (current.ReserveExperienceQuarters < 0 || current.ReserveExperienceQuarters >= Options.Length)
            {
                error("Invalid reserve XP setting: " + current.ReserveExperienceQuarters + ". Using Off.");
                current.ReserveExperienceQuarters = 0;
            }
            try
            {
                var award = AccessTools.DeclaredMethod(typeof(Player), nameof(Player.GainPartyExperience),
                    new[] { typeof(int), typeof(ExperienceGainStatistic.GainType) });
                new Harmony("HomebrewClasses.ReserveExperience").Patch(award,
                    transpiler: new HarmonyMethod(typeof(ReserveExperience), nameof(AfterActiveAward)));
            }
            catch (Exception e) { error("Reserve companion XP could not be enabled: " + e); }
        }

        // After paying the field party, the engine publishes shared ? inputXP : activeMemberXP.
        // Tap only the active-member arm, after the campaign, capital, and living-party checks.
        static IEnumerable<CodeInstruction> AfterActiveAward(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            int store = code.FindIndex(i => i.opcode == OpCodes.Stfld && i.operand is FieldInfo f &&
                f.Name == "eventExp" && f.FieldType == typeof(int));
            if (store < 5 || !code[store - 3].IsLdloc() || !code[store - 1].IsLdarg(1) ||
                !(code[store - 4].opcode == OpCodes.Brtrue || code[store - 4].opcode == OpCodes.Brtrue_S) ||
                !code[store - 1].labels.Contains((Label)code[store - 4].operand) ||
                !(code[store - 2].opcode == OpCodes.Br || code[store - 2].opcode == OpCodes.Br_S) ||
                !code[store].labels.Contains((Label)code[store - 2].operand))
                throw new InvalidOperationException("Unrecognized active-party XP distribution in Player.GainPartyExperience.");
            code.InsertRange(store - 2, new[] {
                new CodeInstruction(OpCodes.Dup), new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldarg_2),
                new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ReserveExperience), nameof(Grant)))
            });
            return code;
        }

        static void Grant(int activeShare, Player player, ExperienceGainStatistic.GainType source)
        {
            int quarters = settings.ReserveExperienceQuarters;
            if (quarters == 0 || activeShare <= 0 || player.ExperienceRatePercent <= 0) return;
            try
            {
                var paid = new HashSet<UnitEntityData>(player.Party);
                foreach (var unit in player.RemoteCompanions.ToArray())
                {
                    if (unit == null || unit.IsPet || unit.Descriptor.State.IsFinallyDead || !paid.Add(unit)) continue;
                    var pair = UnitPartDualCompanion.GetPair(unit);
                    if (pair != null && !paid.Add(pair)) continue;
                    // Paired companions share one XP total in the engine, including when one is active.
                    try { Pay(unit, pair, player.SettingsList, (long)activeShare * quarters, source); }
                    catch (Exception e) { report("Reserve XP for " + unit.UniqueId + ": " + e); }
                }
            }
            catch (Exception e) { report("Reserve XP distribution: " + e); }
        }

        static void Pay(UnitEntityData unit, UnitEntityData pair, Dictionary<string, object> saved,
            long quarters, ExperienceGainStatistic.GainType source)
        {
            string id = unit.UniqueId;
            if (pair != null && string.CompareOrdinal(pair.UniqueId, id) < 0) id = pair.UniqueId;
            if (string.IsNullOrEmpty(id)) throw new InvalidOperationException("Missing persistent companion ID.");
            string key = RemainderPrefix + id;
            if (saved.TryGetValue(key, out var value))
            {
                // JSON integers in the game's untyped save dictionary can reload as Int64.
                long remainder = value is int integer ? integer : value is long loaded ? loaded : -1;
                if (remainder < 0 || remainder >= QuartersPerPoint)
                    throw new InvalidOperationException("Invalid saved reserve XP remainder.");
                quarters += remainder;
            }
            int points = (int)(quarters / QuartersPerPoint);
            if (points > 0) unit.Progression.GainExperience(points, false, false, source);
            int next = (int)(quarters % QuartersPerPoint);
            if (next == 0) saved.Remove(key);
            else saved[key] = next;
        }
    }
}
