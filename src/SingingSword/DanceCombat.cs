using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.Utility;
using TurnBased.Controllers;

namespace SingingSword
{
    public sealed class DanceCombat : UnitFactComponentDelegate,IUnitNewCombatRoundHandler,IUnitCombatHandler,
        IGlobalRulebookHandler<RuleAttackRoll>, IInitiatorRulebookHandler<RuleRollD20>,
        IInitiatorRulebookHandler<RuleAttackWithWeapon>, IInitiatorRulebookHandler<RulePrepareDamage>,
        ITargetRulebookHandler<RuleCalculateDamage>, ITargetRulebookHandler<RuleCalculateAC>,
        IInitiatorRulebookHandler<RuleCalculateAttackBonus>, IInitiatorRulebookHandler<RuleCalculateAttacksCount>
    {
        static readonly Action<RuleAttackRoll,AttackResult> SetResult=AccessTools.MethodDelegate<Action<RuleAttackRoll,AttackResult>>(
            typeof(RuleAttackRoll).GetMethod("set_Result",BindingFlags.Instance | BindingFlags.NonPublic));
        [ThreadStatic] static RuleAttackWithWeapon riposte;
        Performance State => Owner.Get<Performance>();
        internal static bool Offensive(Performance s) => s?.HasBase(Dance.Offensive)==true;
        internal static int Level(UnitEntityData owner) => owner.Progression.GetClassLevel(Blueprints.Skald);
        public void HandleNewCombatRound(UnitEntityData u) { if(u==Owner) State?.Round(); }
        public void HandleUnitJoinCombat(UnitEntityData u) { if(u==Owner) { State?.Stop(Owner); State?.Round(); } }
        public void HandleUnitLeaveCombat(UnitEntityData u) { if(u==Owner) { State?.Stop(Owner); State?.Round(); } }
        protected override void OnDeactivate() { State?.Stop(Owner); }

        public void OnEventAboutToTrigger(RuleCalculateAC e)
        {
            var s=State;
            if(s?.HasBase(Dance.Defensive)==true)
                e.AddModifier(Math.Min(10,Level(Owner)),Fact,ModifierDescriptor.Dodge);
        }
        public void OnEventDidTrigger(RuleCalculateAC e) { }
        public void OnEventAboutToTrigger(RuleCalculateAttackBonus e)
        {
            if(e.Weapon?.Blueprint.IsMelee==true && Offensive(State))
                e.AddModifier(2,Fact,ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleCalculateAttackBonus e) { }
        public void OnEventAboutToTrigger(RuleCalculateAttacksCount e) { }
        public void OnEventDidTrigger(RuleCalculateAttacksCount e)
        {
            if (!Offensive(State)) return;
            var hand=Owner.Body.PrimaryHand.MaybeWeapon;
            if (hand?.Blueprint.IsMelee!=true || e.ForcePrimaryAttackWeapon!=null && e.ForcePrimaryAttackWeapon.Weapon!=hand ||
                e.WeaponFilter!=null && !e.WeaponFilter(hand.Blueprint)) return;
            var primary=e.Result.PrimaryHand;
            if(primary.HasteAttacks==0 && e.Result.SecondaryHand.HasteAttacks==0 && primary.AdditionalAttacks>0)
                primary.HasteAttacks=1;
        }

        public void OnEventAboutToTrigger(RulePrepareDamage e)
        {
            var s=State;
            var hit=e.ParentRule?.AttackRoll;
            var damage=e.DamageBundle.WeaponDamage;
            if(s?.Playing!=true || hit==null || hit.IsFake || !hit.IsHit || hit.Weapon?.Blueprint.IsMelee!=true ||
                e.DamageBundle.Weapon!=hit.Weapon || damage==null || !Owner.IsEnemy(e.Target)) return;
            if(Offensive(s))
            {
                damage.AddModifier(2,Fact);
                damage.CalculationType.Set(DamageCalculationType.Maximized,Fact);
            }
            if(s.EmpowerNow || s.Is(Dance.Offensive,Movement.Finale) && !s.StageUsed && s.Open(e.Target))
            {
                var dice=damage.Dice.ModifiedValue;
                if(s.EmpowerNow) { s.EmpowerNow=false; damage.AddModifier(Rulebook.Trigger(new RuleRollDice(Owner,dice)).Result,Fact); }
                if(s.Is(Dance.Offensive,Movement.Finale) && !s.StageUsed && s.Open(e.Target))
                {
                    s.StageUsed=true;
                    damage.AddModifier(Rulebook.Trigger(new RuleRollDice(Owner,dice)).Result,Fact);
                }
            }
            if(s.PierceNow==e.Target.UniqueId)
            {
                damage.ReductionPenalty.Add(new Kingmaker.RuleSystem.Rules.Modifier(Math.Max(1,Level(Owner)/2),Fact,ModifierDescriptor.UntypedStackable));
                s.PierceNow=null;
            }
        }
        public void OnEventDidTrigger(RulePrepareDamage e) { }
        public void OnEventAboutToTrigger(RuleCalculateDamage e) { }
        public void OnEventDidTrigger(RuleCalculateDamage e)
        {
            var s=State;
            if(s==null || !s.Is(Dance.Defensive,Movement.Recitative) || s.StageUsed || !s.Open(e.Initiator) || e.ParentRule?.IsFake!=false) return;
            int left=Math.Max(1,Level(Owner));
            foreach(var value in e.CalculatedDamage)
            {
                if(!(value.Source is PhysicalDamage) || value.FinalValue<=0) continue;
                int absorbed=Math.Min(left,value.FinalValue);
                value.Source.SetMaximum(value.FinalValue-absorbed);
                s.StageUsed=true;
                if ((left-=absorbed)==0) break;
            }
        }
        public void OnEventAboutToTrigger(RuleAttackWithWeapon e) { }
        public void OnEventDidTrigger(RuleAttackWithWeapon e)
        {
            var s=State;
            if(s?.Playing!=true || e.AttackRoll?.IsHit!=true || e.AttackRoll.IsFake || e.Weapon?.Blueprint.IsMelee!=true ||
                !Owner.IsEnemy(e.Target)) return;
            if (s.HasBase(Dance.Flow) && !e.IsAttackOfOpportunity && !s.Moved)
            {
                var turn=Game.Instance.TurnBasedCombatController?.CurrentTurn;
                if (!CombatController.IsInTurnBasedCombat() || turn?.Rider==Owner || turn?.Mount==Owner) s.CanStep=true;
            }
            if(s.Dance!=Dance.Offensive || s.StageUsed || s.Stage==Movement.Finale ||
                s.Stage!=Movement.Prelude && !s.Open(e.Target) || e.Target.State.IsDead && s.Stage!=Movement.Recitative) return;
            s.StageUsed=true;
            switch(s.Stage)
            {
                case Movement.Prelude: s.Mark(Owner,e.Target); break;
                case Movement.Recitative: s.EmpowerNext=true; break;
                case Movement.Aria:
                    s.PierceNext=e.Target.UniqueId;
                    DanceActions.Maneuver(Owner,e.Target,CombatManeuver.SunderArmor);
                    break;
            }
        }

        bool Opposed(RuleAttackRoll e) => !e.IsFake && e.Weapon?.Blueprint.IsMelee==true && Owner.IsEnemy(e.Initiator);
        public void OnEventAboutToTrigger(RuleAttackRoll e)
        {
            var s=State;
            if(s?.Playing!=true || e.Target!=Owner || !Opposed(e)) return;
            if(s.Is(Dance.Defensive,Movement.Prelude) && !s.StageUsed) { s.StageUsed=true; s.Mark(Owner,e.Initiator); }
            if(s.Is(Dance.Counter,Movement.Finale) && s.Open(e.Initiator) && !s.StageUsed)
            {
                Counter(e.Initiator,s);
                if (e.Initiator.State.IsDead) e.AutoMiss=true;
            }
        }
        public void OnEventDidTrigger(RuleAttackRoll e)
        {
            var s=State;
            if (s?.Playing!=true || e.IsFake || !Owner.IsEnemy(e.Initiator)) return;
            if(s.Is(Dance.Defensive,Movement.Finale) && !s.StageUsed && e.Target==Owner && e.IsHit && e.Weapon!=null && s.Designated==e.Initiator.UniqueId)
            {
                s.StageUsed=true; SetResult(e,AttackResult.Miss); return;
            }
            if(e.IsHit || !Opposed(e)) return;
            if(s.Is(Dance.Defensive,Movement.Aria) && !s.StageUsed && e.Target==Owner && s.Open(e.Initiator) && DanceActions.InReach(Owner,e.Initiator))
            {
                s.StageUsed=true; DanceActions.Maneuver(Owner,e.Initiator,CombatManeuver.Disarm);
            }
            if(!s.HasBase(Dance.Counter)) return;
            if(e.Target==Owner || s.Is(Dance.Counter,Movement.Aria) && !s.StageUsed && s.Open(e.Initiator) && Owner.IsAlly(e.Target))
                Counter(e.Initiator,s);
        }
        void Counter(UnitEntityData foe,Performance s)
        {
            if(riposte!=null || s.Riposted || !Owner.State.CanAct || !Owner.CombatState.CanActInCombat ||
                Owner.State.HasCondition(UnitCondition.DisableAttacksOfOpportunity) || !DanceActions.InReach(Owner,foe)) return;
            bool first=!s.StageUsed && s.Is(Dance.Counter,Movement.Prelude);
            if(!first && !Owner.CombatState.CanAttackOfOpportunity) return;
            s.Riposted=true;
            bool use=s.Dance==Dance.Counter && !s.StageUsed && (first || s.Open(foe));
            if (use && s.Stage!=Movement.Aria) s.StageUsed=true;
            if (!first) Owner.CombatState.AttackOfOpportunityCount--;
            try
            {
                riposte=new RuleAttackWithWeapon(Owner,foe,Owner.GetThreatHandMelee().MaybeWeapon,0) { IsAttackOfOpportunity=true, SkipAnimation=true };
                bool wasEmpowered=use && s.Stage==Movement.Recitative;
                reroll=wasEmpowered;
                if(Rulebook.Trigger(riposte).AttackRoll?.IsHit!=true || foe.State.IsDead) return;
                if(first) s.Mark(Owner,foe);
                if(use && s.Stage==Movement.Aria)
                {
                    s.StageUsed=true;
                    DanceActions.Maneuver(Owner,foe,CombatManeuver.DirtyTrickEntangle);
                }
            }
            finally { reroll=false; riposte=null; }
        }
        [ThreadStatic] static bool reroll;
        public void OnEventAboutToTrigger(RuleRollD20 e)
        {
            if(!reroll || riposte==null || riposte.Initiator!=Owner || Rulebook.CurrentContext.LastEvent<RuleAttackRoll>()?.RuleAttackWithWeapon!=riposte) return;
            e.AddReroll(1,true,Fact);
            reroll=false;
        }
        public void OnEventDidTrigger(RuleRollD20 e) { }
    }

    [HarmonyPatch(typeof(UnitEntityData),nameof(UnitEntityData.CombatSpeedMps),MethodType.Getter)]
    internal static class WhirlwindSlow
    {
        static void Postfix(UnitEntityData __instance,ref float __result)
        {
            if(Blueprints.Slow==null) return;
            if(__instance.Buffs.HasFact(Blueprints.Slow)) __result*=0.5f;
        }
    }

    [HarmonyPatch(typeof(BuffMovementSpeed),"OnTurnOn")]
    internal static class HasteDuringSpin
    {
        // The native cap uses current speed in its comparison and base speed as its fallback
        // bonus. On a 40-foot unit already spinning, this can turn Haste's +30 into +40. Keep
        // that bonus within Haste's own grant before the normal enhancement stacking applies.
        static void AddSpeed(ModifiableValue speed,int amount,EntityFactComponent source,ModifierDescriptor descriptor)
        {
            if (source.SourceBlueprintComponent is BuffMovementSpeed move && move.OwnerBlueprint==Blueprints.HasteEffect &&
                amount>move.Value && DanceCombat.Offensive(speed.Owner.Unit.Get<Performance>()))
                amount=move.Value;
            speed.AddModifierUnique(amount,source,descriptor);
        }
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var add=AccessTools.Method(typeof(ModifiableValue),nameof(ModifiableValue.AddModifierUnique),
                new[]{typeof(int),typeof(EntityFactComponent),typeof(ModifierDescriptor)});
            var bounded=AccessTools.Method(typeof(HasteDuringSpin),nameof(AddSpeed));
            int found=0;
            foreach(var code in instructions)
            {
                if(code.Calls(add)) { code.opcode=OpCodes.Call; code.operand=bounded; found++; }
                yield return code;
            }
            if(found!=1) throw new InvalidOperationException("Expected one speed modifier in BuffMovementSpeed.OnTurnOn, found "+found);
        }
    }
}
