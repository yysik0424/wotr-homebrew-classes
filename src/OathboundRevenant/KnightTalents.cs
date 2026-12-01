using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Kingmaker.Utility;
using Newtonsoft.Json;
using WotrClassMod.Common;
using static OathboundRevenant.Parts;
using static WotrClassMod.Common.BlueprintUtil;

namespace OathboundRevenant
{
    internal static class KnightTalents
    {
        internal static void Build()
        {
            BuildBreath();
            BuildCall();
            AddComponents(Talents.Get("ExecutionOath"), new ExecutionDamage());
            foreach (string id in new[] { "DeathBreath", "GreaterDeathBreath", "ExecutionOath", "RuthlessExecution", "GraveCall", "GraveHost" })
                Talents.MarkFilled(id);
        }

        static BlueprintAbility Ability(string id, string guid)
        {
            var source = Get<BlueprintAbility>(IconTable.SourceOf(guid).Guid);
            var bp = Create<BlueprintAbility>("OathboundRevenant" + id + "Ability", guid, a =>
            {
                var key = "talent." + id.ToLowerInvariant();
                SetField(a, "m_DisplayName", Strings.L(key + ".name"));
                SetField(a, "m_Description", Strings.L(id == "DeathBreath" ? "talent.deathbreath.desc" : "talent.gravecall.desc"));
                Tooltips.NoShortDescription(a);
                Tooltips.Ability(a);
                a.Type = AbilityType.Supernatural;
                a.ActionType = UnitCommand.CommandType.Standard;
                a.Range = source.Range;
                a.Animation = source.Animation;
                a.CanTargetPoint = true;
                a.CanTargetEnemies = source.CanTargetEnemies;
                a.CanTargetFriends = a.CanTargetSelf = false;
                a.SpellResistance = false;
                FillEmpty(a);
            });
            var dc = Comp(new ContextCalculateAbilityParamsBasedOnClass { StatType = StatType.Charisma });
            SetField(dc, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Guids.Game.PaladinClass));
            AddComponents(bp, dc, Channel.ResourceLogic(id));
            return bp;
        }

        static ContextActionDealDamage BreathDamage(int dice)
        {
            var damage = DealEnergy("NegativeEnergy", Cv(dice), RevenantRules.Dials.SmiteDie, true);
            damage.IsAoE = true;
            damage.HalfIfSaved = true;
            return damage;
        }

        static void BuildBreath()
        {
            var source = Get<BlueprintAbility>(IconTable.SourceOf(Guids.DeathBreathAbility).Guid);
            var ability = Ability("DeathBreath", Guids.DeathBreathAbility);
            Channel.MoreAbilities["DeathBreath"] = ability;
            var cone = CloneBoundary.CopyComponent(source.GetComponent<AbilityDeliverProjectile>(),
                v => v is SimpleBlueprint || v is UnityEngine.Object || v is BlueprintComponent, RevenantRules.Dials.CloneDepth);
            var round = NoDuration();
            round.BonusValue = Cv(1);
            var stagger = Act(new ContextActionConditionalSaved { Succeed = List(),
                Failed = List(ApplyBuff("df3950af5a783bd4d91ab73eb8fa0fd3", false, round, false)) });
            var effect = If(CasterHasFact(Guids.TalentGreaterDeathBreath, false),
                List(BreathDamage(RevenantRules.Dials.GreaterBreathDice), stagger), List(BreathDamage(RevenantRules.Dials.BreathDice)));
            var save = Act(new ContextActionSavingThrow { Type = SavingThrowType.Reflex, Actions = List(effect) });
            AddComponents(ability, cone, Comp(new AbilityEffectRunAction { Actions =
                List(If(Cond(new ContextConditionIsEnemy()), List(save), List())) }));
            var grant = new AddFacts();
            SetField(grant, "m_Facts", new[] { Ref<BlueprintUnitFactReference>(Guids.DeathBreathAbility) });
            AddComponents(Talents.Get("DeathBreath"), grant);
            Hands.RebindElements(ability);
        }

        static ContextActionSpawnMonster Knights(int count, bool giveOrders)
        {
            var duration = NoDuration();
            duration.Rate = DurationRate.Minutes;
            duration.BonusValue = Cv(1);
            var summon = Act(new ContextActionSpawnMonster { DurationValue = duration, LevelValue = CvZero(),
                CountValue = new ContextDiceValue { DiceType = DiceType.Zero, DiceCountValue = CvZero(), BonusValue = Cv(count) },
                AfterSpawn = giveOrders ? List(ApplyBuff(Guids.GraveOrdersBuff, true, NoDuration(), false)) : List() });
            SetField(summon, "m_Blueprint", Ref<BlueprintUnitReference>("7237a32613fe55e479d1141682f2bbd4"));
            return summon;
        }

        static void BuildCall()
        {
            var orders = NewBuff("OathboundRevenantGraveOrders", Guids.GraveOrdersBuff, "talent.gravehost.name", StringsTable.TalentChoiceKey("GraveHost"), true);
            AddComponents(orders, new GraveOrders());
            Survival.NewDailyResource("OathboundRevenantGraveCallResource", Guids.GraveCallResource, "talent.gravecall.name", "talent.gravecall.desc", 1);
            var ability = Ability("GraveCall", Guids.GraveCallAbility);
            Channel.MoreAbilities["GraveCall"] = ability;
            var summon = If(CasterHasFact(Guids.TalentGraveHost, false),
                List(Knights(RevenantRules.Dials.KnightsInHost, true)), List(Knights(1, false)));
            AddComponents(ability, Comp(new AbilityEffectRunAction { Actions = List(summon) }));
            Hands.RebindElements(ability);
            Survival.Grant(Talents.Get("GraveCall"), ability, Guids.GraveCallResource);
        }
    }

    public sealed class ExecutionDamage : UnitFactComponentDelegate<ExecutionDamage.State>,
        IInitiatorRulebookHandler<RulePrepareDamage>, IUnitNewCombatRoundHandler, IUnitCombatHandler
    {
        public sealed class State { [JsonProperty] public bool Spent; }

        public void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            var hit = evt.ParentRule?.AttackRoll;
            var weapon = evt.DamageBundle.Weapon;
            var physical = evt.DamageBundle.WeaponDamage as PhysicalDamage;
            var target = evt.Target;
            if (Data.Spent || hit == null || !hit.IsHit || hit.IsFake || physical == null || weapon == null ||
                weapon != hit.Weapon || !weapon.Blueprint.IsMelee || weapon.Blueprint.Category == Kingmaker.Enums.WeaponCategory.Touch ||
                target == null || !Owner.IsEnemy(target) || target.HPLeft > target.MaxHP / RevenantRules.Dials.HalfLevelDivisor ||
                SmiteLookup.SmiteFrom(target, SmiteLookup.SmiteBuff(), Owner) == null) return;

            int dice = Owner.HasFact(Talents.Get("RuthlessExecution")) ? RevenantRules.Dials.RuthlessDice : RevenantRules.Dials.ExecutionDice;
            var extra = new PhysicalDamage(new ModifiableDiceFormula(new DiceFormula(dice, DiceType.D6)), 0, physical.Form) { SourceFact = Fact };
            evt.Add(extra);
            Data.Spent = true;
        }
        public void OnEventDidTrigger(RulePrepareDamage evt) { }
        public void HandleNewCombatRound(UnitEntityData unit) { if (Owner == unit) Data.Spent = false; }
        public void HandleUnitLeaveCombat(UnitEntityData unit) { if (Owner == unit) Data.Spent = false; }
        public void HandleUnitJoinCombat(UnitEntityData unit) { }
    }

    public sealed class GraveOrders : UnitBuffComponentDelegate, IUnitNewCombatRoundHandler
    {
        protected override void OnTurnOn() { Refresh(); }
        public void HandleNewCombatRound(UnitEntityData unit) { if (unit == Owner) Refresh(); }

        internal void Refresh()
        {
            var caster = Context?.MaybeCaster;
            if (caster == null || Game.Instance?.State == null) return;
            var smite = SmiteLookup.SmiteBuff();
            var target = Game.Instance.State.Units.FirstOrDefault(u => u != null && u.IsInGame && !u.Destroyed &&
                !u.State.IsDead && Owner.IsEnemy(u) && SmiteLookup.SmiteFrom(u, smite, caster) != null);
            Owner.CombatState.ManualTarget = target;
        }
    }
}
