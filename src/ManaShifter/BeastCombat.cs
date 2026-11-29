using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Newtonsoft.Json;
using static WotrClassMod.Common.BlueprintUtil;

namespace ManaShifter
{
    // Round expenditure belongs to the shifter, not the buff instance, so reactivating the aspect cannot reset it.
    public sealed class BeastRoundState : OldStyleUnitPart
    {
        [JsonProperty] public Dictionary<string, int> BearHits = new Dictionary<string, int>();
        [JsonProperty] public bool SpiderUsed, SpinesUsed, TossUsed;
        [JsonProperty] public long ResetAt;
        [JsonProperty] public Dictionary<string, long> Spellcasters = new Dictionary<string, long>();

        internal void NewRound()
            => BeginRound((Game.Instance.TimeController.GameTime + new Rounds(1).Seconds).Ticks);

        internal void BeginRound(long until)
        {
            BearHits.Clear();
            SpiderUsed = SpinesUsed = TossUsed = false;
            ResetAt = until;
        }

        internal bool RendOnThisHit(string targetId)
        {
            BearHits.TryGetValue(targetId, out var previous);
            if (previous >= 2) return false;
            BearHits[targetId] = previous + 1;
            return previous == 1;
        }

        internal static BeastRoundState For(UnitEntityData owner)
        {
            var state = owner.Ensure<BeastRoundState>();
            if (Game.Instance.TimeController.GameTime.Ticks >= state.ResetAt) state.NewRound();
            return state;
        }
    }

    public enum BeastHit { BearRend, WormSting, SpiderFirst, SpiderBite, HodagCharge }

    public sealed class BeastOnHit : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleAttackWithWeapon>, IUnitNewCombatRoundHandler
    {
        public BeastHit Kind;
        public void HandleNewCombatRound(UnitEntityData unit)
        {
            if (unit == Owner) unit.Get<BeastRoundState>()?.NewRound();
        }
        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            var attack = evt.AttackRoll;
            var weapon = evt.Weapon?.Blueprint;
            if (attack == null || attack.IsFake || !attack.IsHit || weapon == null || !weapon.IsNatural ||
                evt.Target.State.IsDead || !Owner.IsEnemy(evt.Target)) return;

            var state = BeastRoundState.For(Owner);
            switch (Kind)
            {
                case BeastHit.BearRend:
                    if (state.RendOnThisHit(evt.Target.UniqueId))
                        Rulebook.Trigger(new RuleDealDamage(Owner, evt.Target,
                            new PhysicalDamage(new ModifiableDiceFormula(new DiceFormula(1, DiceType.D6)), 0,
                                PhysicalDamageForm.Slashing) { SourceFact = Fact }) { Reason = Fact });
                    break;
                case BeastHit.WormSting:
                    if (weapon.Category == WeaponCategory.Sting) ApplyVenom(evt.Target, BeastEffects.WormPoison, 6);
                    break;
                case BeastHit.SpiderFirst:
                    if (state.SpiderUsed) return;
                    state.SpiderUsed = true;
                    // When both forms are active, the major form already accounts for this same bite.
                    if (weapon.Category != WeaponCategory.Bite || !Owner.HasFact(BeastEffects.SpiderMajor))
                        ApplyVenom(evt.Target, Get<BlueprintBuff>(BeastEffects.SpiderVenom), 4);
                    break;
                case BeastHit.SpiderBite:
                    if (weapon.Category == WeaponCategory.Bite) ApplyVenom(evt.Target, Get<BlueprintBuff>(BeastEffects.SpiderVenom), 4);
                    break;
                case BeastHit.HodagCharge:
                    if (!evt.IsCharge || state.TossUsed) return;
                    state.TossUsed = true;
                    Rulebook.Trigger(new RuleCombatManeuver(Owner, evt.Target, CombatManeuver.AwesomeBlow, null) {
                        Reason = Fact });
                    break;
            }
        }

        void ApplyVenom(UnitEntityData target, BlueprintBuff buff, int rounds)
        {
            var source = new MechanicsContext(Owner, target, Fact.Blueprint, Context, target);
            source.SetParams(new AbilityParams {
                CasterLevel = Owner.Progression.GetClassLevel(B.Shifter), DC = Mutations.DC(Owner) });
            source.AddSpellDescriptor(SpellDescriptor.Poison);
            var duration = new Rounds(rounds).Seconds;
            var immunity = source.TriggerRule(new RuleCanApplyBuff(target, buff, source, duration));
            if (!immunity.CanApply || immunity.Immunity || Mutations.Save(Owner, target, SavingThrowType.Fortitude, source)) return;
            target.Buffs.AddBuff(buff, source, duration);
        }
    }

    public sealed class BeastSpines : UnitFactComponentDelegate, ITargetRulebookHandler<RuleAttackWithWeapon>,
        IUnitNewCombatRoundHandler
    {
        public void HandleNewCombatRound(UnitEntityData unit)
        {
            if (unit == Owner) unit.Get<BeastRoundState>()?.NewRound();
        }
        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            var weapon = evt.Weapon?.Blueprint;
            if (weapon == null || !weapon.IsMelee || !(weapon.IsNatural || weapon.IsUnarmed) ||
                evt.AttackRoll == null || evt.AttackRoll.IsFake || !evt.AttackRoll.IsHit ||
                !Owner.IsEnemy(evt.Initiator) || evt.Initiator.State.IsDead) return;
            var state = BeastRoundState.For(Owner);
            if (state.SpinesUsed) return;
            state.SpinesUsed = true;
            Rulebook.Trigger(new RuleDealDamage(Owner, evt.Initiator,
                new PhysicalDamage(new ModifiableDiceFormula(new DiceFormula(1, DiceType.D6)), 0,
                    PhysicalDamageForm.Piercing) { SourceFact = Fact }) { Reason = Fact });
        }
    }

    public sealed class BeastSpellWard : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleSavingThrow>
    {
        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            var ctx = evt.Reason?.Context;
            var spell = ctx?.SourceAbility ?? evt.Reason?.Ability?.Blueprint;
            var caster = ctx?.MaybeCaster ?? evt.Reason?.Caster;
            if (spell?.IsSpell == true && caster != null && Owner.IsEnemy(caster))
                evt.AddModifier(2, Fact, ModifierDescriptor.Racial);
        }
        public void OnEventDidTrigger(RuleSavingThrow evt) { }
    }

    public sealed class BeastSpellTarget : UnitFactComponentDelegate, IApplyAbilityEffectHandler
    {
        public void OnAbilityEffectApplied(AbilityExecutionContext context) { }
        public void OnAbilityEffectAppliedToTarget(AbilityExecutionContext context, TargetWrapper target) { }
        public void OnTryToApplyAbilityEffect(AbilityExecutionContext context, TargetWrapper target)
        {
            if (target?.Unit != Owner || context.AbilityBlueprint?.IsSpell != true ||
                context.Caster == null || !Owner.IsEnemy(context.Caster)) return;
            var marks = BeastRoundState.For(Owner).Spellcasters;
            var now = Game.Instance.TimeController.GameTime;
            foreach (var key in marks.Where(p => p.Value <= now.Ticks).Select(p => p.Key).ToArray())
                marks.Remove(key);
            marks[context.Caster.UniqueId] = (now + new Rounds(1).Seconds).Ticks;
        }
        protected override void OnTurnOff()
        {
            Owner.Get<BeastRoundState>()?.Spellcasters.Clear();
        }
    }
}
