using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Kingmaker.Controllers.MapObjects;
using Kingmaker.Designers;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.View.MapObjects;
using Kingmaker.View.MapObjects.Traps;
using Kingmaker.UI.Models.Log.CombatLog_ThreadSystem;
using Kingmaker.UI.Models.Log.CombatLog_ThreadSystem.LogThreads.Combat;

namespace HomebrewClasses.Loader
{
    internal static class TigerRelic
    {
        internal const string Item = "bcc767d66c7d2c74f9fe70b73c83c286";
        const string CatBuff = "d70ebe40ac1fc914694aadbb03c7ac30";
        static BlueprintBuff familiar;
        internal static bool IsCat(ItemEntity item) => item?.Blueprint?.AssetGuid.ToString() == Item;
        internal static void Build()
        {
            familiar = BismuthDialogue.Get<BlueprintBuff>(CatBuff);
            if (!familiar.ComponentsArray.Any(c => c is TigerInstincts)) {
                familiar.ComponentsArray = familiar.ComponentsArray.Concat(new[] { new TigerInstincts { name = "$HomebrewTigerInstincts" } }).ToArray();
                familiar.OnEnable();
            }
        }
        internal static StorytellerRestoration Source(UnitEntityData owner, Buff buff)
        {
            if (buff == null || buff.Blueprint != familiar) return null;
            var item = buff.SourceItem ?? buff.MaybeContext?.SourceItem;
            if (!IsCat(item))
                item = owner.Body?.QuickSlots?.Select(slot => slot?.MaybeItem).FirstOrDefault(i => IsCat(i) &&
                    (i.ActivatableAbility?.AppliedBuff == buff || i.ActivatableAbility?.IsOn == true));
            return IsCat(item) ? item.Get<StorytellerRestoration>() : null;
        }
        static StorytellerRestoration Active(UnitEntityData owner) =>
            familiar != null && owner?.Buffs != null ? Source(owner, owner.Buffs.GetBuff(familiar)) : null;

        internal static void Refresh(UnitEntityData owner)
        {
            var buff = owner.Buffs.GetBuff(familiar);
            if (buff == null) return;
            foreach (var c in buff.SelectComponentsWithRuntime<TigerInstincts>())
                using (c.RequestEventContext()) c.Component.Apply();
        }
        static void Message(string ko, string en)
        {
            string text = BismuthText.Korean ? ko : en;
            EventBus.RaiseEvent<ILogMessageUIHandler>(h => h.HandleLogMessage(text));
        }

        // This is the actual discovery check. Hand the second roll back to Owlcat before
        // it records which character checked the object or reveals it to the party.
        [HarmonyPatch(typeof(PartyPerceptionController), "RollPerception")]
        internal static class Perception
        {
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var code = instructions.ToList();
                var trigger = AccessTools.Method(typeof(GameHelper), nameof(GameHelper.TriggerSkillCheck),
                    new[]{typeof(RuleSkillCheck), typeof(Kingmaker.UnitLogic.Mechanics.MechanicsContext), typeof(bool)});
                int call = code.FindIndex(i => i.Calls(trigger));
                if (call < 0 || code.Count(i => i.Calls(trigger)) != 1) throw new InvalidOperationException("Unrecognized discovery roll");
                code.Insert(call + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(TigerRelic), nameof(Retry))));
                return code;
            }
        }
        static RuleSkillCheck Retry(RuleSkillCheck original)
        {
            if (original.Success || original.StatType != StatType.SkillPerception ||
                !(original.Reason?.SourceEntity is StaticEntityData subject) || subject.IsPerceptionCheckPassed ||
                (!(subject is TrapObjectData) && subject.Get<InteractionDoorPart>() == null)) return original;
            var part = Active(original.Initiator);
            if (part == null || part.Stage < 2 || part.PerceptionRest == BismuthRelic.RestNumber) return original;
            part.PerceptionRest = BismuthRelic.RestNumber;
            var retry = new RuleSkillCheck(original.Initiator, original.StatType, original.OriginalDC) { Reason = original.Reason };
            Message("호랑이가 멈춰 서서 수염을 떱니다. 지각 판정을 다시 굴립니다.", "Tiger stops and twitches his whiskers. Rerolling Perception.");
            return GameHelper.TriggerSkillCheck(retry, null, true);
        }

        // Intercept only the final weapon hit about to be applied to real HP, after
        // redirection, immunity and difficulty adjustments. Native temporary HP still absorbs first.
        [HarmonyPatch(typeof(RuleDealDamage), nameof(RuleDealDamage.OnTrigger))]
        internal static class Rescue
        {
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var code = instructions.ToList();
                var absorb = AccessTools.Method(typeof(ModifiableValueTemporaryHitPoints), "HandleDamage");
                int call = code.FindIndex(i => i.Calls(absorb));
                if (call < 2 || code.Count(i => i.Calls(absorb)) != 1 ||
                    !code[call-1].Calls(AccessTools.PropertyGetter(typeof(RuleDealDamage), "Result")))
                    throw new InvalidOperationException("Unrecognized final HP application");
                code[call-1].opcode = OpCodes.Call;
                code[call-1].operand = AccessTools.Method(typeof(TigerRelic), nameof(Protect));
                return code;
            }
        }
        internal static int ProtectedDamage(int damage, int hp, int temporary)
        {
            if (hp < 1 || damage < (long)hp + temporary) return damage;
            return hp + temporary - 1;
        }
        static readonly Action<RuleDealDamage,int> SetResult = AccessTools.MethodDelegate<Action<RuleDealDamage,int>>(
            AccessTools.PropertySetter(typeof(RuleDealDamage), nameof(RuleDealDamage.Result)));
        static int Protect(RuleDealDamage evt)
        {
            int damage = evt.Result;
            if (damage <= 0 || evt.IsFake || evt.Target == null || evt.AttackRoll?.RuleAttackWithWeapon == null ||
                evt.DamageBundle.Weapon == null || evt.DamageBundle.WeaponDamage == null) return damage;
            int capped = ProtectedDamage(damage, evt.Target.HPLeft, evt.Target.Stats.TemporaryHitPoints);
            if (capped == damage) return damage;
            var part = Active(evt.Target);
            if (part?.Stage != 3 || BismuthRelic.Spent(part, BismuthRelic.RestNumber)) return damage;
            part.SpentRest = BismuthRelic.RestNumber;
            SetResult(evt, capped);
            evt.SetCustomData(Rescued, true);
            return capped;
        }
        static readonly Kingmaker.RuleSystem.RulebookEvent.CustomDataKey Rescued =
            new Kingmaker.RuleSystem.RulebookEvent.CustomDataKey("HomebrewClasses.TigerRescue");
        [HarmonyPatch(typeof(DamageDealtLogThread), "HandleEvent", typeof(RuleDealDamage))]
        internal static class RescueLog
        {
            static readonly Action<LogThreadBase,CombatLogMessage> Append = AccessTools.MethodDelegate<Action<LogThreadBase,CombatLogMessage>>(
                AccessTools.DeclaredMethod(typeof(LogThreadBase), "AddMessage"));
            static void Postfix(DamageDealtLogThread __instance, RuleDealDamage __0)
            {
                if (!__0.TryGetCustomData(Rescued, out bool rescued) || !rescued) return;
                string text = BismuthText.Korean ? "호랑이가 당신을 밀쳐 냈습니다. 생명력 1로 버팁니다." :
                    "Tiger pushes you out of harm's way. You remain at 1 HP.";
                Append(__instance, new CombatLogMessage(text, UnityEngine.Color.yellow, default, null, false));
            }
        }
    }

    public sealed class TigerInstincts : UnitFactComponentDelegate
    {
        static readonly StatType[] Skills = { StatType.SkillPerception, StatType.SkillLoreNature };
        protected override void OnTurnOn() => Apply();
        internal void Apply()
        {
            if (TigerRelic.Source(Owner, (Buff)Fact)?.Stage >= 1)
                foreach (var skill in Skills) Owner.Stats.GetStat(skill).AddModifierUnique(4, Runtime, ModifierDescriptor.Morale);
        }
        protected override void OnTurnOff()
        {
            foreach (var skill in Skills) Owner.Stats.GetStat(skill).RemoveModifiersFrom(Runtime);
        }
        protected override void OnApplyPostLoadFixes() { if (Fact.Active) Apply(); }
    }
}
