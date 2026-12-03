using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Controllers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;

namespace DivineVessel
{
    internal enum DeliveryRoute { Allies, Restoration, Prayer, Hostile, Summon, NativePoint }

    internal static class Delivery
    {
        delegate void ApplyImpact(AbilityExecutionContext context, TargetWrapper target, AbilityApplyEffect effect);
        static readonly ApplyImpact Impact = (ApplyImpact)Delegate.CreateDelegate(typeof(ApplyImpact),
            typeof(AbilityExecutionProcess).GetMethod("DoApplyEffect", BindingFlags.NonPublic | BindingFlags.Static,
                null, new[] { typeof(AbilityExecutionContext), typeof(TargetWrapper), typeof(AbilityApplyEffect) }, null));

        static readonly Dictionary<BlueprintGuid, (BlueprintAbility root, BlueprintAbility leaf)> shadows =
            new Dictionary<BlueprintGuid, (BlueprintAbility, BlueprintAbility)>();
        static readonly Dictionary<BlueprintGuid, BlueprintAbility> shadowChoices = new Dictionary<BlueprintGuid, BlueprintAbility>();

        // A chosen shadow imitation needs two identities after reload: the emulated spell and the
        // native shadow source that determines its disbelief factor. Only this menu entry is new.
        internal static BlueprintAbility ForShadow(BlueprintAbility root, BlueprintAbility leaf)
        {
            string key = "Shadow_" + root.AssetGuid + "_" + leaf.AssetGuid;
            var id = BlueprintGuid.Parse(Rules.Id(key));
            if (shadowChoices.TryGetValue(id, out var found)) return found;
            var proxy = Blueprints.Make<BlueprintAbility>(key, b => {
                DoctrineMenu.UseSpellText(b, leaf);
                b.LocalizedDuration = leaf.LocalizedDuration;
                b.LocalizedSavingThrow = leaf.LocalizedSavingThrow;
                b.Type = AbilityType.SpellLike;
                b.Range = leaf.Range;
                b.CanTargetPoint = leaf.CanTargetPoint;
                b.CanTargetEnemies = leaf.CanTargetEnemies;
                b.CanTargetFriends = leaf.CanTargetFriends;
                b.CanTargetSelf = leaf.CanTargetSelf;
            });
            shadows.Add(id, (root, leaf));
            shadowChoices.Add(id, proxy);
            return proxy;
        }

        static BlueprintAbility Native(BlueprintAbility entry) =>
            shadows.TryGetValue(entry.AssetGuid, out var pair) ? pair.leaf : entry;

        internal static AbilityData Spell(UnitEntityData caster, BlueprintAbility entry, int tier)
        {
            var spell = Native(entry);
            // A sticky-touch parent grants a held charge. The channel delivers its actual touch spell now.
            var effect = spell.StickyTouch?.TouchDeliveryAbility ?? spell;
            var data = shadows.TryGetValue(entry.AssetGuid, out var pair)
                ? new AbilityData(new AbilityData(pair.root, caster.Descriptor), effect)
                : new AbilityData(effect, caster.Descriptor);
            int modifier = caster.Stats.Charisma.Bonus;
            data.OverrideCasterLevel = caster.Descriptor.Progression.GetClassLevel(Blueprints.Cleric);
            data.OverrideCasterModifier = modifier;
            data.OverrideSpellLevel = tier;
            data.OverrideDC = 10 + tier + modifier;
            return data;
        }

        static AbilityExecutionContext Context(AbilityData data, TargetWrapper target)
        {
            int cl = data.OverrideCasterLevel.Value;
            var parameters = new AbilityParams { SpellSource = SpellSource.Divine, CasterLevel = cl,
                Concentration = cl + data.OverrideCasterModifier.Value, SpellLevel = data.OverrideSpellLevel.Value,
                DC = data.OverrideDC.Value };
            return data.CreateExecutionContext(target, parameters);
        }

        static bool InReach(UnitEntityData caster, AbilityData data, TargetWrapper target)
        {
            if (target.Unit == caster || caster.DistanceTo(target.Point) < 0.01f) return true;
            float distance = caster.DistanceTo(target.Point);
            if (distance > data.GetApproachDistance(target.Unit) || distance < data.MinRangeMeters.GetValueOrDefault()) return false;
            var sightPoint = target.Unit == null ? target.Point + UnityEngine.Vector3.up * 0.5f : target.Unit.EyePosition;
            return caster.HasLOS(caster.EyePosition, sightPoint);
        }

        static TargetWrapper Focus(UnitEntityData caster, BlueprintAbility spell, DeliveryRoute route, TargetWrapper focus)
        {
            if (IsAllied(route) || route == DeliveryRoute.Prayer || spell.Range == AbilityRange.Personal) return caster;
            var original = new AbilityData(spell, caster.Descriptor);
            if (route == DeliveryRoute.Summon || route == DeliveryRoute.NativePoint)
            {
                // A summon or persistent field is created once, even when a unit supplied the location.
                if (focus == null && route == DeliveryRoute.NativePoint && spell.name == "DimensionDoor") return null;
                var point = new TargetWrapper(focus?.Point ?? caster.Position);
                return original.CanTarget(point) && InReach(caster, original, point) ? point : null;
            }
            if (focus == null) return null;
            if (focus.Unit != null && !caster.IsEnemy(focus.Unit)) return null;
            if (focus.Unit == null && !spell.CanTargetPoint) return null;
            var target = focus;
            if (!original.CanTarget(target))
            {
                if (!spell.CanTargetPoint || focus.Unit == null) return null;
                target = new TargetWrapper(focus.Point);
                if (!original.CanTarget(target)) return null;
            }
            return InReach(caster, original, target) ? target : null;
        }

        internal static bool CanDeliver(UnitEntityData caster, BlueprintAbility entry, TargetWrapper focus)
        {
            if (caster == null || entry == null) return false;
            var spell = Native(entry);
            return Focus(caster, spell, DeliveryCatalog.Route(spell), focus) != null;
        }

        static bool IsAllied(DeliveryRoute route) => route == DeliveryRoute.Allies || route == DeliveryRoute.Restoration;
        internal static bool UsesAllyFocus(BlueprintAbility entry) => IsAllied(DeliveryCatalog.Route(Native(entry)));

        internal static bool SharesDomainBuff(BlueprintAbility entry) => DeliveryCatalog.SharesBuff(Native(entry));

        internal static TargetWrapper DomainTarget(UnitEntityData caster, BlueprintAbility entry, TargetWrapper focus)
        {
            var spell = Native(entry);
            var route = DeliveryCatalog.Route(spell);
            if (!IsAllied(route) || spell.Range == AbilityRange.Personal)
                return Focus(caster, spell, route, focus);
            var target = focus ?? new TargetWrapper(caster);
            if (target.Unit != null && caster.IsEnemy(target.Unit)) return null;
            var original = new AbilityData(spell, caster.Descriptor);
            if (target.Unit != null && !spell.CanTargetFriends && spell.CanTargetPoint) target = new TargetWrapper(target.Point);
            return original.CanTarget(target) && InReach(caster, original, target) ? target : null;
        }

        internal static void CastDomain(UnitEntityData caster, BlueprintAbility entry, int tier, TargetWrapper target)
        {
            // Launch a single native cast: single targets, bursts, projectiles and summons
            // each keep their native execution process. Spell() resolves held touch delivery.
            var data = Spell(caster, entry, tier);
            data.Cast(Context(data, target));
        }

        static readonly MethodInfo CloneMethod = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
        static T Copy<T>(T source) where T : class => (T)CloneMethod.Invoke(source, null);
        static AbilityApplyEffect cometImpact;

        // Vengeful Comets hardcodes ToCaster inside its repeat action. Preserve its native count,
        // duration and discharge buff while placing the comets on the actual channel recipient.
        static AbilityApplyEffect Effect(BlueprintAbility spell)
        {
            var effect = spell.GetComponent<AbilityApplyEffect>();
            if (spell.AssetGuid.ToString() != "0e1272506f9f4480b7c3e7e1e53b6439") return effect;
            if (cometImpact != null) return cometImpact;
            var copy = Copy((AbilityEffectRunAction)effect);
            var originalRepeat = copy.Actions.Actions.OfType<ContextActionRepeatedActions>().Single();
            var repeat = Copy(originalRepeat);
            var buff = Copy((ContextActionApplyBuff)repeat.Actions.Actions.Single());
            buff.ToCaster = false;
            repeat.Actions = new ActionList { Actions = new GameAction[] { buff } };
            copy.Actions = new ActionList { Actions = copy.Actions.Actions.Select(a => a == originalRepeat ? repeat : a).ToArray() };
            return cometImpact = copy;
        }

        internal static void Cast(UnitEntityData caster, BlueprintAbility entry, int tier, UnitEntityData[] allies, TargetWrapper focus)
        {
            if (caster == null || entry == null) return;
            var spell = Native(entry);
            var route = DeliveryCatalog.Route(spell);
            var target = Focus(caster, spell, route, focus);
            if (target == null) return;
            var data = Spell(caster, entry, tier);
            if (!IsAllied(route) && route != DeliveryRoute.Prayer)
            {
                // Execute the native projectile/area/summon once. The outer positive/negative channel
                // already paid the action and pool cost. RuleCastSpell would spend a second action's resources.
                data.Cast(Context(data, target));
                return;
            }
            var effect = Effect(data.Blueprint);
            if (effect == null) throw new InvalidOperationException("Missing delivered effect for " + data.Blueprint.name);
            var recipients = new HashSet<UnitEntityData>(allies ?? Array.Empty<UnitEntityData>()) { caster };
            if (route == DeliveryRoute.Prayer)
            {
                var context = Context(data, caster);
                context.Recalculate();
                var area = spell.GetComponent<AbilityTargetsAround>();
                foreach (var candidate in area.Select(context, caster))
                    if (candidate.Unit != null && caster.IsEnemy(candidate.Unit)) recipients.Add(candidate.Unit);
            }
            var fx = data.Blueprint.GetComponents<AbilitySpawnFx>().ToList();
            foreach (var recipient in recipients)
            {
                if (recipient == null) continue;
                TargetWrapper unit = recipient;
                var context = Context(data, unit);
                context.FxSpawners = fx;
                context.Recalculate();
                using (context.GetDataScope(unit))
                {
                    foreach (var mechanic in data.Blueprint.GetComponents<IAbilityOnCastLogic>()) mechanic.OnCast(context);
                    Impact(context, unit, effect);
                }
            }
        }
    }
}
