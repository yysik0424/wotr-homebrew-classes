using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using UnityEngine;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace BulwarkMage
{
    internal static class ArcaneWaves
    {

        internal static void Build()
        {
            Resource("Storm", Guids.StormResource, "storm");
            Resource("Vortex", Guids.VortexResource, "vortex");
            var storm = Ability("Storm", Guids.StormAbility, "storm", Guids.StormResource, BulwarkRules.Dials.StormRadius, false);
            var first = Ability("VortexI", Guids.VortexAbility1, "vortex", Guids.VortexResource, 10, true);
            var second = Ability("VortexII", Guids.VortexAbility2, "vortex", Guids.VortexResource, 15, true);
            var third = Ability("VortexIII", Guids.VortexAbility3, "vortex", Guids.VortexResource, 20, true);
            var stormFeature = Feature("Storm", Guids.StormFeature, "storm");
            AddComponents(stormFeature, GrantResource(Guids.StormResource), Grant(storm));
            Archetype.AddAt(10, stormFeature);
            var stormUpgrade = Feature("StormII", Guids.StormUpgrade, "storm");
            AddComponents(stormUpgrade, Increase(Guids.StormResource));
            Archetype.AddAt(15, stormUpgrade);

            var tier1 = Feature("VortexI", Guids.VortexFeature1, "vortex");
            var tier2 = Feature("VortexII", Guids.VortexFeature2, "vortex");
            var tier3 = Feature("VortexIII", Guids.VortexFeature3, "vortex");
            AddComponents(tier1, GrantResource(Guids.VortexResource), GrantUntil(first, Guids.VortexGrant1, 10));
            AddComponents(tier2, Increase(Guids.VortexResource), GrantUntil(second, Guids.VortexGrant2, 15));
            AddComponents(tier3, Increase(Guids.VortexResource), Grant(third));
            Archetype.AddAt(5, tier1);
            Archetype.AddAt(10, tier2);
            Archetype.AddAt(15, tier3);
        }

        static void Resource(string id, string guid, string key)
        {
            Create<BlueprintAbilityResource>("Bulwark" + id + "Resource", guid, r =>
            {
                r.LocalizedName = Strings.L(key + ".name");
                r.LocalizedDescription = Strings.L(key + ".desc");
                var amount = Activator.CreateInstance(FindField(r.GetType(), "m_MaxAmount").FieldType);
                SetField(amount, "BaseValue", 1);
                Rebuke.FillEmpty(amount);
                SetField(r, "m_MaxAmount", amount);
            });
        }

        static BlueprintFeature Feature(string id, string guid, string key, bool hidden = false)
        {
            return Create<BlueprintFeature>("Bulwark" + id + "Feature", guid, f =>
            {
                SetField(f, "m_DisplayName", Strings.L(key + ".name"));
                SetField(f, "m_Description", Strings.L(key + ".desc"));
                SetField(f, "m_DescriptionShort", NoText());
                f.IsClassFeature = true;
                f.HideInUI = hidden;
                f.Ranks = 1;
                f.Groups = new FeatureGroup[0];
            });
        }

        static AddFacts Grant(BlueprintAbility ability)
        {
            var grant = new AddFacts();
            SetField(grant, "m_Facts", new[] { Ref<BlueprintUnitFactReference>(ability.AssetGuid.ToString()) });
            return grant;
        }

        // Native level gate also removes its own grant when the next radius unlocks.
        static AddFeatureOnClassLevel GrantUntil(BlueprintAbility ability, string guid, int level)
        {
            var carrier = Feature(ability.name + "Grant", guid, "vortex", true);
            AddComponents(carrier, Grant(ability));
            var gate = new AddFeatureOnClassLevel { BeforeThisLevel = true, Level = level };
            SetField(gate, "m_Class", Ref<BlueprintCharacterClassReference>(Guids.Game.WizardClass));
            SetField(gate, "m_Feature", Ref<BlueprintFeatureReference>(guid));
            Rebuke.FillEmpty(gate);
            return gate;
        }

        static AddAbilityResources GrantResource(string guid)
        {
            var grant = new AddAbilityResources { RestoreAmount = true };
            SetField(grant, "m_Resource", Ref<BlueprintAbilityResourceReference>(guid));
            return grant;
        }

        static IncreaseResourceAmount Increase(string guid)
        {
            var increase = new IncreaseResourceAmount { Value = 1 };
            SetField(increase, "m_Resource", Ref<BlueprintAbilityResourceReference>(guid));
            return increase;
        }

        static BlueprintAbility Ability(string id, string guid, string key, string resource, int radius, bool pull)
        {
            var ability = Create<BlueprintAbility>("Bulwark" + id + "Ability", guid, a =>
            {
                SetField(a, "m_DisplayName", Strings.L(key + ".name"));
                SetField(a, "m_Description", Strings.L(key + ".desc"));
                SetField(a, "m_DescriptionShort", NoText());
                a.LocalizedDuration = new Kingmaker.Localization.LocalizedString();
                a.LocalizedSavingThrow = Strings.L("wave.save");
                a.Type = AbilityType.SpellLike;
                a.Range = AbilityRange.Personal;
                a.CanTargetSelf = true;
                a.CanTargetFriends = a.CanTargetEnemies = a.CanTargetPoint = false;
                a.SpellResistance = true;
                a.ActionType = UnitCommand.CommandType.Standard;
                a.Animation = Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle.Omni;
                a.ResourceAssetIds = new string[0];
            });
            var spend = new AbilityResourceLogic { Amount = 1 };
            SetField(spend, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(resource));
            SetField(spend, "m_IsSpendResource", true);
            Rebuke.FillEmpty(spend);
            var area = new AbilityTargetsAround();
            SetField(area, "m_Radius", new Feet(radius));
            SetField(area, "m_TargetType", TargetType.Enemy);
            SetField(area, "m_Condition", new ConditionsChecker { Conditions = new Condition[0] });
            AddComponents(ability, spend, area);
            ContextValue diceCount = BulwarkRules.Dials.StormDamageDice;
            if (pull)
            {
                var rank = new ContextRankConfig();
                SetField(rank, "m_BaseValueType", ContextRankBaseValueType.ClassLevel);
                SetField(rank, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(Guids.Game.WizardClass) });
                SetField(rank, "m_Progression", ContextRankProgression.Div2);
                AddComponents(ability, rank);
                diceCount = new ContextValue { ValueType = ContextValueType.Rank, ValueRank = AbilityRankType.Default };
            }
            var dc = new ContextCalculateAbilityParamsBasedOnClass { StatType = StatType.Intelligence };
            SetField(dc, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Guids.Game.WizardClass));
            var damage = new ContextActionDealDamage
            {
                DamageType = new DamageTypeDescription { Type = DamageType.Force },
                IsAoE = true, HalfIfSaved = true, IgnoreCritical = true,
                Value = new ContextDiceValue { DiceType = DiceType.D6, DiceCountValue = diceCount, BonusValue = 0 }
            };
            var movement = new ContextActionConditionalSaved { Succeed = Actions(), Failed = Actions(new ArcaneWaveMovement { Pull = pull }) };
            var save = new ContextActionSavingThrow { Type = SavingThrowType.Fortitude, Actions = Actions(damage, movement) };
            var run = new AbilityEffectRunAction { SavingThrowType = SavingThrowType.Unknown, Actions = Actions(save) };
            AddComponents(ability, dc, run);
            foreach (var element in new Element[] {damage, movement, movement.Failed.Actions[0], save}) element.Owner = ability;
            return ability;
        }

        static ActionList Actions(params GameAction[] actions) { return new ActionList { Actions = actions }; }
    }

    public sealed class ArcaneWaveMovement : ContextAction
    {
        public bool Pull;
        public override string GetCaption() { return Pull ? "Pull toward the caster" : "Push away from the caster"; }
        public override void RunAction()
        {
            var caster = Context.MaybeCaster;
            var unit = Target.Unit;
            if (caster == null || unit == null || unit.State.IsDead || !caster.IsEnemy(unit)) return;
            var origin = unit.Position;
            var outward = origin - caster.Position;
            outward.y = 0;
            if (outward.sqrMagnitude == 0) return;
            Vector3 displacement;
            if (Pull)
            {
                var obstacles = new List<Body>();
                foreach (var other in Game.Instance.State.Units)
                {
                    if (other == unit || other == caster || !other.IsInGame || other.State.IsDead) continue;
                    var position = other.Position;
                    var moves = other.Get<UnitPartForceMove>();
                    if (moves != null)
                        foreach (var chunk in moves.Chunks)
                            if (chunk.MaxDistance.HasValue)
                                position += chunk.Dir * Mathf.Max(0, chunk.MaxDistance.Value - chunk.PassedDistance);
                    var relative = position - origin;
                    relative.y = 0;
                    obstacles.Add(new Body(relative, unit.Corpulence + other.Corpulence));
                }
                displacement = PullDisplacement(outward, caster.Corpulence + unit.Corpulence, obstacles);
            }
            else displacement = PushDisplacement(outward);
            if (displacement.sqrMagnitude > 0)
                unit.Ensure<UnitPartForceMove>().Push(displacement.normalized, displacement.magnitude, false);
        }

        internal static Vector3 PushDisplacement(Vector3 outward) =>
            outward.normalized * new Feet(BulwarkRules.Dials.PushFeet).Meters;

        internal struct Body
        {
            internal readonly Vector3 Offset;
            internal readonly float Clearance;
            internal Body(Vector3 offset, float clearance) { Offset = offset; Clearance = clearance; }
        }

        // Positions are relative to the moving enemy. Prefer the nearest clear contact point
        // on the facing side of the caster. If every lane is blocked, stop on the direct lane.
        internal static Vector3 PullDisplacement(Vector3 outward, float contact, List<Body> obstacles)
        {
            float gap = outward.magnitude - contact;
            if (gap <= 0) return Vector3.zero;
            var radial = outward.normalized;
            var lateral = new Vector3(-radial.z, 0, radial.x);
            var fallback = -radial * ClearDistance(-radial, gap, obstacles);
            if (fallback.magnitude >= gap - 0.001f) return fallback;
            for (int degrees = 15; degrees <= 90; degrees += 15)
            {
                double angle = degrees * Math.PI / 180;
                foreach (int side in new[] { 1, -1 })
                {
                    var normal = radial * (float)Math.Cos(angle) + lateral * (side * (float)Math.Sin(angle));
                    var travel = normal * contact - outward;
                    if (Vector3.Dot(travel, normal) > 0) continue; // passes through the caster
                    if (ClearDistance(travel.normalized, travel.magnitude, obstacles) >= travel.magnitude)
                        return travel;
                }
            }
            return fallback;
        }

        static float ClearDistance(Vector3 direction, float length, List<Body> obstacles)
        {
            foreach (var body in obstacles)
            {
                float along = Vector3.Dot(body.Offset, direction);
                if (along <= 0) continue;
                float perpendicular = (body.Offset - along * direction).sqrMagnitude;
                float radiusSquared = body.Clearance * body.Clearance;
                if (perpendicular < radiusSquared)
                    length = Mathf.Min(length, Mathf.Max(0, along - Mathf.Sqrt(radiusSquared - perpendicular)));
            }
            return length;
        }
    }
}
