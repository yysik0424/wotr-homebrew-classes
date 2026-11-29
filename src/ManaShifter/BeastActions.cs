using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Kingmaker.View;
using UnityEngine;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace ManaShifter
{
    public enum BeastPower { Dispel, Heal, Roar, CatLeap, BuletteLeap }

    public sealed class BeastLandingRestriction : Kingmaker.Blueprints.BlueprintComponent, IAbilityTargetRestriction
    {
        public bool Reactive;
        public bool IsTargetRestrictionPassed(UnitEntityData caster, TargetWrapper target)
        {
            var foe = target?.Unit;
            if (foe == null || !caster.IsEnemy(foe) || foe.State.IsDead || !caster.State.CanMove) return false;
            if (Reactive)
            {
                var state = caster.Get<BeastRoundState>();
                if (state == null || !state.Spellcasters.TryGetValue(foe.UniqueId, out long until) ||
                    until <= Game.Instance.TimeController.GameTime.Ticks) return false;
            }
            return Landing(caster, foe, out _);
        }

        public string GetAbilityTargetRestrictionUIText(UnitEntityData caster, TargetWrapper target)
            => Strings.Resolve(WotrClassMod.Common.ModContext.StringPrefix + (Reactive ? "CatLeap.desc" : "BuletteLeap.desc"));

        internal static bool Landing(UnitEntityData caster, UnitEntityData foe, out Vector3 where)
        {
            var offset = caster.Position - foe.Position;
            offset.y = 0;
            var facing = offset.sqrMagnitude < 0.001f ? Vector3.forward : offset.normalized;
            var distance = caster.Corpulence + foe.Corpulence + 0.08f;
            for (int angle = 0; angle < 360; angle += 30)
            {
                var candidate = foe.Position + Quaternion.Euler(0, angle, 0) * facing * distance;
                if (!ObstacleAnalyzer.IsPointInsideNavMesh(candidate)) continue;
                var traced = ObstacleAnalyzer.TraceAlongNavmesh(foe.Position, candidate);
                if ((traced - candidate).sqrMagnitude > 0.04f) continue;
                if (Game.Instance.State.Units.Any(unit => unit != caster && unit.IsInGame && !unit.State.IsDead &&
                    (unit.Position - traced).sqrMagnitude < Mathf.Pow(caster.Corpulence + unit.Corpulence, 2))) continue;
                where = traced;
                return true;
            }
            where = default(Vector3);
            return false;
        }
    }

    // The native flight delivery controls UnitEntityData.FlyHeight. Use the same ground placement
    // path for a short jump, without assigning a dragon's animation clip to the bulette skeleton.
    public sealed class BeastJumpDelivery : AbilityDeliverEffect
    {
        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context.Caster;
            var foe = target.Unit;
            Vector3 landing;
            if (foe == null || !caster.State.CanMove || !BeastLandingRestriction.Landing(caster, foe, out landing)) yield break;
            var start = caster.Position;
            var startTime = Game.Instance.TimeController.GameTime;
            float height = caster.FlyHeight;
            caster.ForceLookAt(landing);
            try
            {
                while (!caster.State.IsDead && caster.State.CanMove)
                {
                    float progress = Mathf.Clamp01((float)(Game.Instance.TimeController.GameTime - startTime).TotalSeconds / 0.55f);
                    caster.CombatState.PreventAttacksOfOpporunityNextFrame = true;
                    caster.Position = Vector3.Lerp(start, landing, progress);
                    caster.FlyHeight = height + Mathf.Sin(progress * Mathf.PI) * 1.4f;
                    if (progress >= 1) break;
                    yield return null;
                }
            }
            finally
            {
                caster.FlyHeight = height;
                UnitPlaceOnGroundController.ForcedTick(caster);
            }
            if (!caster.State.IsDead && caster.State.CanMove && (caster.Position - landing).sqrMagnitude < 0.25f)
                yield return new AbilityDeliveryTarget(target);
        }
    }

    public sealed class BeastAction : AbilityApplyEffect
    {
        public BeastPower Power;
        public override void Apply(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context.Caster;
            var unit = target.Unit;
            int level = caster.Progression.GetClassLevel(B.Shifter);
            switch (Power)
            {
                case BeastPower.Heal:
                    if (unit == null || unit.State.IsDead || (unit != caster && !caster.IsAlly(unit))) return;
                    int healing = context.TriggerRule(new RuleRollDice(caster, new DiceFormula(1, DiceType.D8))).Result + Math.Min(5, level);
                    context.TriggerRule(new RuleHealDamage(caster, unit, healing) { Reason = context });
                    break;
                case BeastPower.Dispel:
                    if (unit == null || !caster.IsEnemy(unit)) return;
                    var spell = unit.Buffs.Enumerable.Where(b => b.IsFromSpell && !b.IsNotDispelable &&
                        !b.HiddenInInspector && !b.Blueprint.Harmful && b.Context?.Params != null)
                        .OrderByDescending(b => b.Context.Params.CasterLevel).FirstOrDefault();
                    if (spell == null) return;
                    var dispel = new MechanicsContext(caster, unit, context.AbilityBlueprint, context, unit);
                    dispel.SetParams(new AbilityParams { CasterLevel = level });
                    dispel.TriggerRule(new RuleDispelMagic(caster, unit, spell, RuleDispelMagic.CheckType.CasterLevel, StatType.Unknown, null));
                    break;
                case BeastPower.Roar:
                    // The Dragonheir version runs the native Demoralize action without Weapon Focus.
                    var intimidate = Get<BlueprintAbility>(BeastEffects.Demoralize).GetComponent<AbilityEffectRunAction>();
                    foreach (var foe in Enemies(caster, 30)) intimidate.Apply(context, foe);
                    break;
                case BeastPower.CatLeap:
                    if (!BeastEffects.Leap.GetComponent<BeastLandingRestriction>().IsTargetRestrictionPassed(caster, target) ||
                        !BeastLandingRestriction.Landing(caster, unit, out var spot)) return;
                    caster.Get<BeastRoundState>().Spellcasters.Remove(unit.UniqueId);
                    caster.CombatState.PreventAttacksOfOpporunityNextFrame = true;
                    caster.Position = spot;
                    caster.ForceLookAt(unit.Position);
                    UnitPlaceOnGroundController.ForcedTick(caster);
                    break;
                case BeastPower.BuletteLeap:
                    foreach (var foe in Enemies(caster, 10))
                        context.TriggerRule(new RuleCombatManeuver(caster, foe, CombatManeuver.Trip, null));
                    if (unit == null || unit.State.IsDead || !caster.IsEnemy(unit) ||
                        caster.DistanceTo(unit) > caster.Corpulence + unit.Corpulence + new Feet(5).Meters) return;
                    var jaws = new[] { caster.Body.PrimaryHand.MaybeWeapon, caster.Body.SecondaryHand.MaybeWeapon }
                        .Concat(caster.Body.AdditionalLimbs.Select(s => s.MaybeWeapon))
                        .FirstOrDefault(w => w?.Blueprint.Category == WeaponCategory.Bite);
                    if (jaws != null)
                        context.TriggerRule(new RuleAttackWithWeapon(caster, unit, jaws, 0) { Reason = context });
                    break;
            }
        }

        static UnitEntityData[] Enemies(UnitEntityData caster, int feet)
        {
            var meters = new Feet(feet).Meters;
            return Game.Instance.State.Units.Where(u => u.IsInGame && !u.State.IsDead && caster.IsEnemy(u) &&
                Vector3.Distance(caster.Position, u.Position) <= caster.Corpulence + u.Corpulence + meters).ToArray();
        }
    }
}
