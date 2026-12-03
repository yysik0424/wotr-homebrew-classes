using System;
using HarmonyLib;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Mechanics;
using WotrClassMod.Common;

namespace BulwarkMage
{
    [HarmonyPatch(typeof(RuleCalculateAttackBonusWithoutTarget), nameof(RuleCalculateAttackBonusWithoutTarget.OnTrigger))]
    internal static class RebukeTouch
    {
        // Weapons/Types/Special/TouchItem is the game's melee touch delivery weapon.
        const string TouchItem = "bb337517547de1a4189518d404ec49d4";
        [ThreadStatic] static RuleCalculateWeaponStats currentStats;

        internal static bool Hits(MechanicsContext context, UnitEntityData caster, UnitEntityData attacker)
        {
            var weapon = ItemsEntityFactory.CreateEntity<ItemEntityWeapon>(BlueprintUtil.Get<BlueprintItemWeapon>(TouchItem));
            var roll = new RuleAttackRoll(caster, attacker, weapon, 0) {
                Reason = context, AttackType = AttackType.Touch, DoNotProvokeAttacksOfOpportunity = true
            };
            var previous = currentStats;
            currentStats = roll.WeaponStats;
            try {
                context.TriggerRule(roll);
                roll.ConsumeMirrorImageIfNecessary();
                return roll.IsHit;
            } finally { currentStats = previous; }
        }

        // Only the bonus calculation for this particular touch uses INT. A parry by the
        // defender, another attack nested inside it, and the triggering weapon roll retain their stats.
        static void Prefix(RuleCalculateAttackBonusWithoutTarget __instance, out AttackBonusStatReplacement __state)
        {
            __state = currentStats != null && ReferenceEquals(__instance.WeaponStats, currentStats) ?
                ContextData<AttackBonusStatReplacement>.Request().Setup(StatType.Intelligence) : null;
        }

        static void Finalizer(AttackBonusStatReplacement __state) { __state?.Dispose(); }
    }
}
