using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using OathboundRevenant;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace BlueMage
{
    internal static class Imprints
    {
        const string Marked = "dfb8a15571626064198f255dbf4ae408", Active = "940c67bf79a4b184ebcedd3eb9999119";
        // Each slot is a normal spell. Enemy casts keep their original resources, components and action trees.
        static bool Shared(object v) => v is SimpleBlueprint || v is BlueprintComponent || v is UnityEngine.Object || v is BlueprintReferenceBase;
        static BlueprintComponent Copy(BlueprintComponent c) => CloneBoundary.CopyComponent(c,Shared,32);
        static void Visit(BlueprintComponent c, Action<object> visit) =>
            GraphWalk.Visit(c,v => !ReferenceEquals(v,c) && Shared(v),32,visit);

        static BlueprintBuff Buff(Technique t, string key, string description, params BlueprintComponent[] components)
        {
            var b = Blueprints.Make<BlueprintBuff>(key, buff => {
                SetField(buff,"m_DisplayName",Strings.L(t.Source));
                SetField(buff,"m_Description",description == null ? (Kingmaker.Localization.LocalizedString)FindField(typeof(BlueprintAbility),"m_Description").GetValue(Get<BlueprintAbility>(t.Source)) : Strings.L(description));
                SetField(buff,"m_DescriptionShort",NoText());
                SetField(buff,"m_Icon",Get<BlueprintAbility>(t.Source).Icon ?? Get<BlueprintAbility>("4ac47ddb9fa1eaf43a1b6809980cfbd2").Icon);
                EmptyFxOnRemove(buff);
            });
            AddComponents(b,components);
            return b;
        }

        static ContextActionApplyBuff Apply(BlueprintBuff buff, DurationRate rate, int time)
        {
            var apply = new ContextActionApplyBuff { IsFromSpell = true,
                DurationValue = new ContextDurationValue { Rate = rate, DiceCountValue = 0, BonusValue = time } };
            SetField(apply,"m_Buff",Ref<BlueprintBuffReference>(buff.AssetGuid.ToString()));
            return apply;
        }

        static BlueprintComponent Effect(GameAction action) => new AbilityEffectRunAction {
            Actions = new ActionList { Actions = new[]{action} }
        };

        internal static BlueprintAbility Build(Technique t, BlueprintAbility source)
        {
            if (source.IsSpell) return source;
            var result = Blueprints.Make<BlueprintAbility>("Imprint_" + t.Source, a => {
                Blueprints.CopyFields(source,a,typeof(BlueprintScriptableObject));
                a.Type = AbilityType.Spell; a.Hidden = false; a.DisableLog = false;
                a.LocalizedDuration = source.LocalizedDuration ?? NoText();
                a.LocalizedSavingThrow = source.LocalizedSavingThrow ?? NoText();
                SetField(a,"m_DisplayName",Strings.L(t.Source));
                SetField(a,"m_DescriptionShort",NoText());
                SetField(a,"m_Icon",source.Icon ?? Get<BlueprintAbility>("4ac47ddb9fa1eaf43a1b6809980cfbd2").Icon);
                SetField(a,"m_Parent",null);
            });
            var components = source.ComponentsArray.Where(c => !(c is AbilityResourceLogic) &&
                !c.GetType().Name.StartsWith("ContextCalculateAbilityParams",StringComparison.Ordinal) &&
                c.GetType().Name != "RecalculateOnStatChange" && c.GetType().Name != "AbilityCustomAnimationByBuff")
                .Select(Copy).ToList();
            void Substitute(string description, GameAction action)
            {
                components.RemoveAll(c => c is AbilityEffectRunAction);
                components.Add(Effect(action));
                SetField(result,"m_Description",Strings.L(description));
                result.LocalizedDuration = NoText();
            }
            switch (source.name)
            {
                case "NightcrawlerBurrowAbility":
                    var shelter = Buff(t,"Burrowed","Burrow.desc",new Untargetable(),
                        new BuffStatusCondition { Condition = UnitCondition.CantAct },
                        new BuffStatusCondition { Condition = UnitCondition.CantMove },
                        new BuffStatusCondition { Condition = UnitCondition.DisableAttacksOfOpportunity });
                    Substitute("Burrow.desc",Apply(shelter,DurationRate.Rounds,1));
                    break;
                case "Hosilla_Ability_JudgementProtection":
                    var protection = Buff(t,"Protection","Protection.desc",new AddStatBonus {
                        Stat = StatType.AC, Descriptor = ModifierDescriptor.Sacred, Value = 1 });
                    Substitute("Protection.desc",Apply(protection,DurationRate.Minutes,1));
                    break;
                case "Vermlek_Ability_AbandonFlesh":
                    Substitute("Flesh.desc",new ContextActionHealTarget {
                        Value = new ContextDiceValue { DiceType = DiceType.D6, DiceCountValue = 2, BonusValue = 3 }});
                    break;
                case "WillOWispInvisibilityAbility":
                    Substitute("Invisibility.desc",Apply(Get<BlueprintBuff>("525f980cb29bc2240b93e953974cb325"),DurationRate.Minutes,1));
                    break;
                case "WarpriestAspectOfWarAbility":
                    Substitute("Aspect.desc",Apply(Get<BlueprintBuff>("27d14b07b52c2df42a4dcd6bfb840425"),DurationRate.Rounds,1));
                    break;
                case "Kalavakus_Ability_EnslaveSoul":
                    var mark = Buff(t,"SoulMark",null,new EnslavedSoul());
                    foreach (var c in components) Visit(c,v => {
                        if (v is ActionList actions)
                            actions.Actions = actions.Actions.Where(x => !(x is ContextActionApplyBuff apply && apply.Buff.AssetGuid.ToString() == Active)).ToArray();
                        if (v is ContextActionApplyBuff a && a.Buff.AssetGuid.ToString() == Marked)
                            SetField(a,"m_Buff",Ref<BlueprintBuffReference>(mark.AssetGuid.ToString()));
                    });
                    break;
                case "Nalfeshnee_Ability_UnholyNimbusCast":
                    var delay = Buff(t,"NimbusDelay",null,new Nimbus());
                    foreach (var c in components) Visit(c,v => {
                        if (v is ContextActionApplyBuff a) SetField(a,"m_Buff",Ref<BlueprintBuffReference>(delay.AssetGuid.ToString()));
                    });
                    break;
            }
            if (!components.Any(c => c is SpellComponent)) components.Add(new SpellComponent());
            AddComponents(result,components.ToArray());
            foreach (var c in components) Visit(c,v => { if (v is Element e) e.Owner = result; });
            return result;
        }
    }

    public sealed class EnslavedSoul : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateAttackBonus>, IInitiatorRulebookHandler<RuleSavingThrow>, IUnitLifeStateChanged, IGlobalSubscriber
    {
        public void OnEventAboutToTrigger(RuleCalculateAttackBonus e)
        {
            if (e.Target == Context.MaybeCaster) e.AddModifier(-6,Fact,ModifierDescriptor.Penalty);
        }
        public void OnEventDidTrigger(RuleCalculateAttackBonus e) {}
        public void OnEventAboutToTrigger(RuleSavingThrow e)
        {
            if (Context.MaybeCaster != null && e.Reason.Context?.MaybeCaster == Context.MaybeCaster)
                e.AddModifier(-6,Fact,ModifierDescriptor.Penalty);
        }
        public void OnEventDidTrigger(RuleSavingThrow e) {}
        public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState previous)
        {
            var caster = Context.MaybeCaster;
            if (unit == Owner && previous != UnitLifeState.Dead && unit.State.IsDead && caster != null &&
                unit.LastHandledDamage?.Initiator == caster)
                Context.TriggerRule(new RuleHealDamage(caster,caster,120));
        }
    }

    public sealed class Nimbus : UnitFactComponentDelegate
    {
        protected override void OnDeactivate()
        {
            if (IsReapplying || Owner.State.IsDead) return;
            var spell = new AbilityData(Get<BlueprintAbility>("ba3e6e4f918d15f4b8858758610e0e2e"),Owner.Descriptor) {
                OverrideDC = Context.Params.DC, OverrideSpellLevel = Context.SpellLevel
            };
            Context.TriggerRule(new RuleCastSpell(spell,Owner));
        }
    }
}
