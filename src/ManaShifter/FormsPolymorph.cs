using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using UnityEngine;
using static WotrClassMod.Common.BlueprintUtil;

namespace ManaShifter
{
    internal static partial class Forms
    {
        const string StandardMajor = "1d934a7df6d241e0a51c371fe5f051c8";
        const string StandardBearMajorBuff = "68ca4094f4e7488c8e869af833e153f1";
        const string StandardMediumMajorBuff = "58e7d688873242f38b6cc66a7ae3d794";
        const string DismissWildShape = "a2cb181ee69860b46b82844a3a8569b8";
        const string EnergizedDamageFeature = "d808863c4bd44fd8bd9cf5892460705d";
        const string AnimatedOwlbear = "d42bbb8a2c328874683048849412aa80";

        // Copy mechanical data and elements, while keeping engine-owned assets and native
        // animation curves read-only. Copying AnimationCurve's native pointer would double-own it.
        static T CopyComponent<T>(T source) where T : BlueprintComponent =>
            (T)DreamThief.CloneKit.CopyOf(source, o => o is SimpleBlueprint || o is UnityEngine.Object || o is AnimationCurve, 48);

        static BlueprintBuff MakeMajorBuff(FormSpec spec, BlueprintUnit creature, BlueprintPortrait portrait, string key, Sprite icon)
        {
            var buff = B.Buff(key, icon);
            buff.IsClassFeature = true;
            var template = Get<BlueprintBuff>(creature.Size <= Kingmaker.Enums.Size.Medium ? StandardMediumMajorBuff : StandardBearMajorBuff);
            var shape = CopyComponent(template.ComponentsArray.OfType<Polymorph>().Single());
            var viewSource = spec.Key == "Owlbear" ? Get<BlueprintUnit>(AnimatedOwlbear) : creature;
            if (viewSource.Prefab == null || string.IsNullOrEmpty(viewSource.Prefab.AssetId))
                throw new InvalidOperationException("Mana Shifter missing model: " + spec.Key);
            var primary = creature.Body.AdditionalLimbs.Select(Reference<BlueprintItemWeaponReference>).ToArray();
            var secondary = creature.Body.AdditionalSecondaryLimbs.Select(Reference<BlueprintItemWeaponReference>).ToArray();
            if (primary.Length == 0 || creature.Body.PrimaryHand != null || creature.Body.SecondaryHand != null)
                throw new InvalidOperationException("Unexpected natural weapon layout: " + creature.name);
            // The monster supplies its own skeleton and natural attacks. Base shifter templates
            // supply the player's physical adjustments; no monster levels, feats or boss buffs.
            shape.Size = creature.Size;
            SetField(shape, "m_Prefab", viewSource.Prefab);
            SetField(shape, "m_PrefabFemale", null);
            if (portrait != null) SetField(shape, "m_Portrait", Reference<BlueprintPortraitReference>(portrait));
            else
            {
                var donorPortrait = Get<BlueprintBuff>(spec.Donor).ComponentsArray.OfType<Polymorph>().Single().Portrait;
                SetField(shape, "m_Portrait", donorPortrait == null ? null : Reference<BlueprintPortraitReference>(donorPortrait));
            }
            SetField(shape, "m_AdditionalLimbs", primary);
            SetField(shape, "m_SecondaryAdditionalLimbs", secondary);
            SetField(shape, "m_Facts", new[] { Ref<BlueprintUnitFactReference>(DismissWildShape), Ref<BlueprintUnitFactReference>(EnergizedDamageFeature) });
            if (!shape.AllowDamageTransfer) throw new InvalidOperationException("Native shifter claw transfer is disabled: " + template.name);
            AddComponents(buff, shape, CopyComponent(template.ComponentsArray.OfType<SpellDescriptorComponent>().Single()));
            // Preserve the engine's wild shape feat handling (Frightful Shape, Energized Wild
            // Shape and claw visual suppression), without copying the donor animal's attacks.
            var nativeActions = CopyComponent(Get<BlueprintBuff>(StandardBearMajorBuff).ComponentsArray.OfType<AddFactContextActions>().Single());
            BindTree(buff, nativeActions.Activated);
            BindTree(buff, nativeActions.Deactivated);
            BindTree(buff, nativeActions.NewRound);
            AddComponents(buff, nativeActions);
            foreach (var component in template.ComponentsArray.Where(c => c.GetType().Name == "SuppressBuffs"))
                AddComponents(buff, CopyComponent(component));
            return buff;
        }

        static BlueprintAbility MakeMajorAbility(string key, Sprite icon, BlueprintBuff destination)
        {
            var template = Get<BlueprintAbility>(StandardMajor);
            var ability = B.Make<BlueprintAbility>(key + "Cast", a =>
            {
                B.Name(a, key, icon);
                a.Type = template.Type;
                a.Range = template.Range;
                a.ActionType = template.ActionType;
                a.Animation = template.Animation;
                a.CanTargetSelf = true;
                a.AvailableMetamagic = template.AvailableMetamagic;
            });
            var nativeCost = template.ComponentsArray.OfType<AbilityResourceLogic>().Single();
            var cost = new ManaShapeResourceLogic
            {
                Amount = nativeCost.Amount,
                ResourceCostIncreasingFacts = new List<BlueprintUnitFactReference>(nativeCost.ResourceCostIncreasingFacts),
                ResourceCostDecreasingFacts = new List<BlueprintUnitFactReference>(nativeCost.ResourceCostDecreasingFacts)
            };
            SetField(cost, "m_RequiredResource", Reference<BlueprintAbilityResourceReference>(nativeCost.RequiredResource));
            SetField(cost, "m_IsSpendResource", true);
            cost.ResourceCostDecreasingFacts.Add(Reference<BlueprintUnitFactReference>(CombineFive));
            var check = CopyComponent(template.ComponentsArray.OfType<AbilityTargetHasFact>().Single());
            SetField(check, "m_CheckedFacts", new[] { Reference<BlueprintUnitFactReference>(destination) });
            SetField(check, "m_FactCache", null);
            var replace = CopyComponent(template.ComponentsArray.OfType<AbilityExecuteActionOnCast>().Single());
            var run = CopyComponent(template.ComponentsArray.OfType<AbilityEffectRunAction>().Single());
            var duration = run.Actions.Actions.OfType<Conditional>().Single();
            var nativeFinal = duration.ConditionsChecker.Conditions.OfType<ContextConditionCasterHasFact>()
                .Single(c => c.Fact.AssetGuid.ToString() == "5a155f5c3f834a319feab52dc66ee185");
            SetField(nativeFinal, "m_Fact", Reference<BlueprintUnitFactReference>(CombineFive));
            foreach (var branch in new[] { duration.IfTrue, duration.IfFalse })
                SetField(branch.Actions.OfType<ContextActionApplyBuff>().Single(), "m_Buff", Reference<BlueprintBuffReference>(destination));
            BindTree(ability, replace.Actions);
            BindTree(ability, run.Actions);
            AddComponents(ability, new MajorFormIndicator { Form = destination }, cost, check, replace, run, CopyComponent(template.ComponentsArray.OfType<SpellDescriptorComponent>().Single()));
            return ability;
        }

        // The copied native shifter lists contain actions and Conditional nodes only. Their
        // owners must point to our blueprint when the game serializes or runs a nested action.
        static void BindTree(BlueprintScriptableObject owner, ActionList list)
        {
            foreach (var action in list.Actions)
            {
                Bind(owner, action);
                if (action is Conditional conditional)
                {
                    foreach (var condition in conditional.ConditionsChecker.Conditions) Bind(owner, condition);
                    BindTree(owner, conditional.IfTrue);
                    BindTree(owner, conditional.IfFalse);
                }
            }
        }

        static void Bind(BlueprintScriptableObject owner, Element element)
        {
            element.Owner = owner;
            owner.ElementsArray.Add(element);
        }
    }

    public class ManaShapeResourceLogic : AbilityResourceLogic
    {
        // Master Shapeshifter and the level-20 aspect both make a use free. Native cost
        // subtracts each fact separately, so holding both must not produce a negative charge.
        public override int CalculateCost(AbilityData ability) => Math.Max(0, base.CalculateCost(ability));
    }

    public sealed class MajorFormIndicator : BlueprintComponent
    {
        internal BlueprintBuff Form;
        public bool IsActionBarSelectionActive(AbilityData ability) => ability.Caster.Unit.Buffs.HasFact(Form);
    }
}
