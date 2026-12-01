using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Newtonsoft.Json;
using WotrClassMod.Common;

namespace ManaShifter
{
    [HarmonyPatch(typeof(MechanicActionBarSlot), nameof(MechanicActionBarSlot.IsActive))]
    internal static class ElementSlotIndicator
    {
        static void Postfix(MechanicActionBarSlot __instance, ref bool __result)
        {
            var ability = (__instance as MechanicActionBarSlotAbility)?.Ability
                ?? (__instance as MechanicActionBarSlotSpontaneusConvertedSpell)?.Spell;
            if (TryState(ability, out var active)) __result = active;
        }

        internal static bool TryState(AbilityData ability, out bool active)
        {
            active = false;
            if (ability?.Blueprint == null || !Mutations.Indicators.TryGetValue(ability.Blueprint, out var kind)) return false;
            var unit = ability.Caster?.Unit;
            if (unit?.Buffs == null) return false;
            active = Mutations.On(unit, kind);
            return true;
        }
    }

    // QuickCast's conversion window displays the native tooltip but does not read the slot highlight.
    [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.Name), MethodType.Getter)]
    internal static class MutationToggleName
    {
        static void Postfix(AbilityData __instance, ref string __result)
        {
            if (ElementSlotIndicator.TryState(__instance, out var active))
                __result += " (" + Strings.Resolve(WotrClassMod.Common.ModContext.StringPrefix + (active ? "ToggleOn" : "ToggleOff")) + ")";
        }
    }

    public sealed class MutationCommand : AbilityApplyEffect, IAbilityCasterRestriction, IAbilityVisibilityProvider
    {
        internal MutationKind Kind;

        bool LearnedBy(UnitEntityData caster) => !Mutations.Learned.ContainsKey(Kind) || Mutations.Has(caster, Kind);
        public bool IsAbilityVisible(AbilityData ability) => LearnedBy(ability.Caster.Unit);

        public bool IsCasterRestrictionPassed(UnitEntityData caster)
        {
            if (!LearnedBy(caster)) return false;
            if (Kind == MutationKind.Perfect)
                return Mutations.On(caster, MutationKind.Crystal) && !Mutations.On(caster, Kind);
            if (Kind == MutationKind.Maximize)
                return !Mutations.On(caster, Kind) && !Mutations.On(caster, MutationKind.Perfect);
            if (Kind == MutationKind.Quicken)
                return HasMana(caster) && MutationCombat.Primary(caster) != null;
            if (MutationCatalog.IsSustained(Kind))
                return Mutations.On(caster, Kind) || HasMana(caster);
            return true;
        }

        static bool HasMana(UnitEntityData caster) => caster.Resources.GetResourceAmount(Mutations.Mana) >= Mutations.ManaCost;

        public string GetAbilityCasterRestrictionUIText()
            => Strings.L((Kind == MutationKind.Perfect || Kind == MutationKind.Crystal ? Kind.ToString() : "Mutation" + Kind) + ".desc").ToString();

        public override void Apply(AbilityExecutionContext ctx, TargetWrapper target)
        {
            var caster = ctx.Caster;
            if (!IsCasterRestrictionPassed(caster)) return;
            if (Kind == MutationKind.Quicken)
            {
                var w = MutationCombat.Primary(caster);
                if (MutationCombat.InReach(caster, target.Unit, w))
                {
                    caster.Resources.Spend(Mutations.Mana, Mutations.ManaCost);
                    ctx.TriggerRule(new RuleAttackWithWeapon(caster, target.Unit, w, 0) { ExtraAttack = true });
                }
                return;
            }
            var buff = Mutations.Active[Kind];
            var prior = caster.Buffs.GetBuff(buff);
            if (prior != null) { prior.Remove(); return; } // Perfect and Maximize reject reactivation above.
            bool sustained = MutationCatalog.IsSustained(Kind);
            TimeSpan? duration = sustained ? Mutations.TechniqueDuration :
                Kind == MutationKind.Perfect ? new Rounds(1).Seconds : (TimeSpan?)null;
            if (caster.Buffs.AddBuff(buff, ctx, duration) == null) return;
            if (sustained) caster.Resources.Spend(Mutations.Mana, Mutations.ManaCost);
            if (MutationCatalog.IsElement(Kind))
            {
                foreach (var element in MutationCatalog.Elements)
                    if (element != Kind) caster.Buffs.GetBuff(Mutations.Active[element])?.Remove();
                if (!Mutations.On(caster, MutationKind.Crystal))
                    caster.Buffs.GetBuff(Mutations.Active[MutationKind.Empower])?.Remove();
            }
            else if (Kind == MutationKind.Empower && !Mutations.On(caster, MutationKind.Crystal))
            {
                foreach (var element in MutationCatalog.Elements)
                    caster.Buffs.GetBuff(Mutations.Active[element])?.Remove();
            }
            else if (MutationCatalog.IsRider(Kind))
            {
                foreach (var rider in MutationCatalog.Riders)
                    if (rider != Kind) caster.Buffs.GetBuff(Mutations.Active[rider])?.Remove();
            }
        }
    }

    public sealed class MutationStrikeTarget : BlueprintComponent, IAbilityTargetRestriction
    {
        public bool IsTargetRestrictionPassed(UnitEntityData caster, TargetWrapper target)
            => target.Unit != null && caster.IsEnemy(target.Unit) && !target.Unit.State.IsDead;
        public string GetAbilityTargetRestrictionUIText(UnitEntityData caster, TargetWrapper target)
            => Strings.L("MutationQuicken.desc").ToString();
    }

    public sealed class MutationCrystalEnd : UnitBuffComponentDelegate
    {
        protected override void OnDeactivate()
        {
            if (MutationCatalog.Elements.Any(element => Mutations.On(Owner, element)))
                Owner.Buffs.GetBuff(Mutations.Active[MutationKind.Empower])?.Remove();
            Owner.Buffs.GetBuff(Mutations.Active[MutationKind.Perfect])?.Remove();
        }
    }

    public sealed class MutationTrainingEnds : UnitFactComponentDelegate
    {
        internal MutationKind Kind;
        protected override void OnDeactivate()
        {
            Owner.Buffs.GetBuff(Mutations.Active[Kind])?.Remove();
        }
    }

    [HarmonyPatch(typeof(UnitDescriptor), nameof(UnitDescriptor.GetWeaponRange))]
    internal static class MutationReach
    {
        static void Postfix(UnitDescriptor __instance, BlueprintItemWeapon __0, ref Feet __result)
        {
            if (__0 != null && __0.IsMelee && __0.IsNatural && __instance.Unit != null && Mutations.On(__instance.Unit, MutationKind.Reach))
                __result += new Feet(5);
        }
    }

    [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.GetApproachDistance))]
    internal static class MutationQuickRange
    {
        static void Postfix(AbilityData __instance, UnitEntityData __0, ref float __result)
        {
            if (Mutations.QuickStrike == null || __instance.Blueprint != Mutations.QuickStrike) return;
            var caster = __instance.Caster.Unit;
            var weapon = MutationCombat.Primary(caster);
            if (weapon != null)
                __result = weapon.AttackRange.Meters + caster.Corpulence + (__0 == null ? 0.5f : __0.Corpulence);
        }
    }

    public sealed class MutationCombat : UnitFactComponentDelegate<MutationCombat.RoundState>,
        IInitiatorRulebookHandler<RuleCalculateWeaponStats>, IInitiatorRulebookHandler<RulePrepareDamage>,
        IInitiatorRulebookHandler<RuleAttackWithWeapon>, IUnitNewCombatRoundHandler, IUnitCombatHandler, IAreaHandler
    {
        public class RoundState
        {
            [JsonProperty] public HashSet<string> RiderTargets = new HashSet<string>();
            [JsonProperty] public bool BolsterSpent;
            internal void Clear() { RiderTargets.Clear(); BolsterSpent = false; }
        }

        public void OnAreaBeginUnloading() { }
        public void OnAreaDidLoad()
        {
            RemoveLegacyToggles(Owner);
            RemoveLegacyFury(Owner);
        }

        internal static void RemoveLegacyToggles(UnitEntityData owner)
        {
            foreach (var legacy in Mutations.LegacyToggles)
                owner.Buffs.GetBuff(legacy)?.Remove();
        }

        // Class features in existing saves retain their assigned source and level.
        internal static void RemoveLegacyFury(UnitEntityData owner)
        {
            var shifter = B.Shifter;
            var archetype = Blueprints.Archetype;
            if (owner.Progression.GetClassData(shifter)?.Archetypes.Contains(archetype) != true) return;
            var fury = BlueprintUtil.Get<BlueprintFeature>(Rules.Fury);
            var feature = owner.GetFact(fury) as Feature;
            if (feature == null || feature.SourceLevel != 6 || feature.SourceFact != null || feature.SourceItem != null) return;
            bool FromShifter(BlueprintScriptableObject source) => source == shifter || source == shifter.Progression || source == archetype;
            if (!FromShifter(feature.Source?.Blueprint) ||
                feature.RankToSource?.Any(rank => rank.Level != 6 || !FromShifter(rank.Blueprint)) == true) return;

            // A second class or stacked archetype can explicitly grant the same rank-one feature.
            foreach (var data in owner.Progression.Classes)
            {
                bool Grants(LevelEntry row) => row.Level <= data.Level && row.Features.Contains(fury);
                if (data.Archetypes.Any(a => a != archetype && a.AddFeatures.Any(Grants))) return;
                if (data.CharacterClass != shifter && data.CharacterClass.Progression?.LevelEntries.Any(Grants) == true) return;
            }
            owner.RemoveFact(feature); // Native AddFacts cleanup deactivates the selector and its chosen weapon.
        }

        internal static bool Natural(ItemEntityWeapon w) => w != null && w.Blueprint.IsMelee && w.Blueprint.IsNatural;
        internal static ItemEntityWeapon Primary(UnitEntityData caster)
        {
            var body = caster.Body;
            var fury = caster.Get<ShiftersFuryPart>();
            if (fury != null && fury.HasFuryWeapon)
            {
                var chosen = new[] {body.PrimaryHand.MaybeWeapon, body.SecondaryHand.MaybeWeapon}
                    .Concat(body.AdditionalLimbs.Select(s => s.MaybeWeapon)).FirstOrDefault(w => Natural(w) && fury.IsFuryWeapon(w));
                if (chosen != null) return chosen;
            }
            if (Natural(body.PrimaryHand.MaybeWeapon)) return body.PrimaryHand.MaybeWeapon;
            return body.AdditionalLimbs.Select(s => s.MaybeWeapon).FirstOrDefault(w => Natural(w) && !w.ForceSecondary)
                ?? (Natural(body.SecondaryHand.MaybeWeapon) ? body.SecondaryHand.MaybeWeapon : null)
                ?? body.AdditionalLimbs.Select(s => s.MaybeWeapon).FirstOrDefault(Natural);
        }
        internal static bool InReach(UnitEntityData caster, UnitEntityData foe, ItemEntityWeapon w)
            => foe != null && !foe.State.IsDead && caster.IsEnemy(foe) && Natural(w) &&
                caster.DistanceTo(foe) <= w.AttackRange.Meters + caster.Corpulence + foe.Corpulence;

        static DamageEnergyType? Current(UnitEntityData caster)
        {
            foreach (var kind in MutationCatalog.Elements)
                if (Mutations.On(caster, kind)) return MutationCatalog.Energy(kind);
            return null;
        }

        internal static EnergyDamage Damage(EntityFact source, DamageEnergyType energy, int dice, int flat, bool pierce)
        {
            var entry = new EnergyDamage(new DiceFormula(dice, dice == 0 ? DiceType.Zero : DiceType.D4), flat, energy) { SourceFact = source };
            if (pierce)
                entry.ReductionPenalty.Add(new Modifier(5, source, ModifierDescriptor.UntypedStackable));
            return entry;
        }
        internal static EnergyDamage PrepareHit(BaseDamage weapon, EntityFact source, DamageEnergyType? element, int dice, bool maximize, bool pierce)
        {
            if (maximize) weapon.CalculationType.Set(DamageCalculationType.Maximized, source);
            if (!element.HasValue) return null;
            var entry = Damage(source, element.Value, dice, 0, pierce);
            if (maximize) entry.CalculationType.Set(DamageCalculationType.Maximized, source);
            return entry;
        }
        static int Dice(UnitEntityData caster) => MutationCatalog.Dice(Mutations.Level(caster), Mutations.On(caster, MutationKind.Intensify));

        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (Natural(evt.Weapon) && Mutations.On(Owner, MutationKind.Empower))
                evt.IncreaseWeaponSize(1);
        }
        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }

        public void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            var hit = evt.ParentRule.AttackRoll;
            var bundle = evt.DamageBundle;
            if (hit == null || !hit.IsHit || hit.Weapon != bundle.Weapon || !Natural(bundle.Weapon) || bundle.WeaponDamage == null) return;
            var armed = Owner.Buffs.GetBuff(Mutations.Active[MutationKind.Maximize]);
            bool maximize = armed != null || Mutations.On(Owner, MutationKind.Perfect);
            var element = Current(Owner);
            var entry = PrepareHit(bundle.WeaponDamage, Fact, element, element.HasValue ? Dice(Owner) : 0,
                maximize, element.HasValue && Mutations.On(Owner, MutationKind.Pierce));
            if (entry != null) evt.Add(entry);
            if (armed != null) armed.Remove();
        }
        public void OnEventDidTrigger(RulePrepareDamage evt) { }

        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            if (evt.AttackRoll == null || !evt.AttackRoll.IsHit || !Natural(evt.Weapon) || !Owner.IsEnemy(evt.Target)) return;
            var energy = Current(Owner);
            if (!energy.HasValue) return;
            if (!Data.BolsterSpent && Mutations.On(Owner, MutationKind.Bolster))
            {
                Data.BolsterSpent = true;
                foreach (var foe in Game.Instance.State.Units.Where(u => u != evt.Target && u.IsInGame && !u.State.IsDead &&
                    Owner.IsEnemy(u) && evt.Target.DistanceTo(u) <= new Feet(5).Meters + u.Corpulence + evt.Target.Corpulence).ToArray())
                {
                    var shard = Damage(Fact, energy.Value, 0, 2 * Dice(Owner), Mutations.On(Owner, MutationKind.Pierce));
                    Rulebook.Trigger(new RuleDealDamage(Owner, foe, new DamageBundle(shard)) { Reason = Fact });
                }
            }
            if (evt.Target.State.IsDead) return;
            foreach (var rider in MutationCatalog.Riders)
            {
                if (!Mutations.On(Owner, rider) || !MutationCatalog.Matches(rider, energy.Value)) continue;
                if (!Data.RiderTargets.Add(evt.Target.UniqueId)) break;
                var save = rider == MutationKind.Burn ? SavingThrowType.Reflex : SavingThrowType.Fortitude;
                if (Mutations.Save(Owner, evt.Target, save, Fact.MaybeContext)) break;
                int rounds = Mutations.Rounds(Owner, 1);
                if (rider == MutationKind.Burn)
                {
                    var effect = energy.Value == DamageEnergyType.Fire ? Mutations.FireBurn : Mutations.AcidBurn;
                    // Tick controls expiration. The extra round leaves room for the final tick ahead of engine expiry.
                    evt.Target.Buffs.AddBuff(effect, Owner, new Rounds(rounds + 1).Seconds);
                }
                else
                    evt.Target.Buffs.AddBuff(rider == MutationKind.Rime ? Mutations.RimeEffect : Mutations.FlareEffect,
                        Owner, new Rounds(rounds).Seconds);
                break;
            }
        }

        public void HandleNewCombatRound(UnitEntityData unit) { if (unit == Owner) Data.Clear(); }
        public void HandleUnitJoinCombat(UnitEntityData unit) { if (unit == Owner) Data.Clear(); }
        public void HandleUnitLeaveCombat(UnitEntityData unit) { if (unit == Owner) Data.Clear(); }
        protected override void OnDeactivate()
        {
            foreach (var b in Mutations.Active.Values)
                Owner.Buffs.GetBuff(b)?.Remove();
        }
    }

    public sealed class MutationAfterburn : UnitBuffComponentDelegate<MutationAfterburn.Ticks>, ITickEachRound
    {
        public class Ticks { [JsonProperty] public int Remaining; }
        public bool Acid;
        protected override void OnActivate()
        {
            var caster = Buff.Context?.MaybeCaster;
            Data.Remaining = caster == null ? 0 : Mutations.Rounds(caster, 1);
        }
        public void OnNewRound()
        {
            var caster = Buff.Context?.MaybeCaster;
            if (caster == null || Owner.State.IsDead || Data.Remaining <= 0) { Buff.Remove(); return; }
            --Data.Remaining;
            var entry = MutationCombat.Damage(Fact, Acid ? DamageEnergyType.Acid : DamageEnergyType.Fire, 1, 0, Mutations.On(caster, MutationKind.Pierce));
            Buff.Context.TriggerRule(new RuleDealDamage(caster, Owner, new DamageBundle(entry)) { Reason = Fact });
            if (Data.Remaining == 0) Buff.Remove();
        }
    }
}
