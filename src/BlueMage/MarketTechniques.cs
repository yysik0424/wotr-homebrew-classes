using System;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.ElementsSystem;
using Kingmaker.Enums;
using Kingmaker.EntitySystem.Stats;
using WotrClassMod.Common;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;
using static WotrClassMod.Common.BlueprintUtil;
using CastAnimation = Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle;

namespace BlueMage
{
    internal static class MarketTechniques
    {
        // Installed RatSwarmDamageAbility, StinkingCloud, SunderAction and ShadowDemonClaw.
        internal const string Gnaw = "1700dc1592c4a67418d621c7eb4aa4ae", Stench = "68a9e6d7256f1354289a39003a46d826";
        internal const string Rend = "fa9bfb9fd997faf49a108c4b17a00504", Claw = "9ac505255b37f0d40ae3c20c9dde55b0";
        internal const string MarketSquare = "92180b58582ec5f43a756071cd339f52", OldJudgment = "3d01ee7e4f16aab478c23923c9e9ea8b";
        const string FrigidTouch = "c83447189aabc72489164dfc246f3a36", Sickened = "4e42460798665fd4cb9173ffa7ada323";

        static ActionList Actions(params GameAction[] actions) => new ActionList { Actions = actions };
        static AbilityTargetsAround EnemiesWithin(int feet)
        {
            var area = new AbilityTargetsAround();
            SetField(area,"m_Radius",new Feet(feet));
            SetField(area,"m_TargetType",TargetType.Enemy);
            SetField(area,"m_Condition",new ConditionsChecker { Conditions = new Condition[0] });
            return area;
        }
        static ContextActionDealDamage Physical(PhysicalDamageForm form, DiceType die, bool area)
        {
            var type = new DamageTypeDescription { Type = DamageType.Physical };
            type.Physical.Form = form;
            return new ContextActionDealDamage { DamageType = type, IsAoE = area,
                Value = new ContextDiceValue { DiceType = die, DiceCountValue = 1, BonusValue = 0 } };
        }

        internal static BlueprintAbility Build(Technique t)
        {
            bool pulse = t.Source == Gnaw || t.Source == Stench;
            var template = Get<BlueprintAbility>(t.Source == Claw ? FrigidTouch : t.Source);
            var spell = Blueprints.Make<BlueprintAbility>("Imprint_" + t.Source, a => {
                a.Type = AbilityType.Spell;
                a.ActionType = UnitCommand.CommandType.Standard;
                a.Range = pulse ? AbilityRange.Personal : AbilityRange.Touch;
                a.CanTargetSelf = pulse; a.CanTargetEnemies = !pulse;
                a.CanTargetFriends = false; a.CanTargetPoint = false;
                a.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
                a.Animation = t.Source == Stench ? CastAnimation.BreathWeapon : pulse ? CastAnimation.Self : CastAnimation.Touch;
                a.SpellResistance = false;
                a.ResourceAssetIds = Array.Empty<string>();
                a.LocalizedDuration = a.LocalizedSavingThrow = NoText();
                SetField(a,"m_DisplayName",Strings.L(t.Source));
                SetField(a,"m_Description",Strings.L(t.Source+".desc"));
                SetField(a,"m_DescriptionShort",NoText());
                SetField(a,"m_Icon",template.Icon);
            });
            var run = new AbilityEffectRunAction();
            AddComponents(spell,new SpellComponent(),run);
            switch (t.Source) {
                case Gnaw:
                    AddComponents(spell,EnemiesWithin(5));
                    run.Actions = Actions(Physical(PhysicalDamageForm.Piercing,DiceType.D6,true));
                    break;
                case Stench:
                    AddComponents(spell,EnemiesWithin(10),new SpellDescriptorComponent { Descriptor = SpellDescriptor.Poison | SpellDescriptor.Sickened });
                    var affliction = new ContextActionApplyBuff { IsFromSpell = true,
                        DurationValue = new ContextDurationValue { Rate = DurationRate.Rounds, BonusValue = 1, DiceCountValue = 0 } };
                    SetField(affliction,"m_Buff",Ref<BlueprintBuffReference>(Sickened));
                    run.SavingThrowType = SavingThrowType.Fortitude;
                    run.Actions = Actions(new ContextActionConditionalSaved { Succeed = Actions(), Failed = Actions(affliction) });
                    break;
                case Rend:
                    run.Actions = Actions(new ContextActionCombatManeuver { Type = CombatManeuver.SunderArmor,
                        ReplaceStat = true, NewStat = StatType.Wisdom, UseCastingStat = true, UseCasterLevelAsBaseAttack = true, OnSuccess = Actions() });
                    break;
                case Claw:
                    var touch = new AbilityDeliverTouch();
                    // Same melee touch weapon as the native FrigidTouch delivery.
                    SetField(touch,"m_TouchWeapon",Ref<BlueprintItemWeaponReference>("bb337517547de1a4189518d404ec49d4"));
                    AddComponents(spell,touch);
                    var cold = new ContextActionDealDamage { DamageType = new DamageTypeDescription { Type = DamageType.Energy, Energy = DamageEnergyType.Cold },
                        Value = new ContextDiceValue { DiceType = DiceType.D4, DiceCountValue = 1, BonusValue = 0 } };
                    run.Actions = Actions(Physical(PhysicalDamageForm.Slashing,DiceType.D4,false),cold);
                    break;
                default: throw new InvalidOperationException("Unknown Market Square technique " + t.Source);
            }
            foreach (var action in run.Actions.Actions) {
                action.Owner = spell;
                if (action is ContextActionConditionalSaved saved)
                    foreach (var failed in saved.Failed.Actions) failed.Owner = spell;
            }
            return spell;
        }
    }
}
