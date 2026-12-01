using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Newtonsoft.Json;

namespace HomebrewClasses.Loader
{
    public sealed class BismuthGore : UnitFactComponentDelegate<BismuthGore.Charge>, IInitiatorRulebookHandler<RulePrepareDamage>
    {
        public sealed class Charge
        {
            // Each active pet tracks its own action, including every attack of a pounce.
            [JsonIgnore] internal object LastHit;
            internal bool First(object action)
            {
                if (action == null || ReferenceEquals(action, LastHit)) return false;
                LastHit = action;
                return true;
            }
        }
        public void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            var damage = evt.ParentRule;
            var roll = damage.AttackRoll;
            var attack = roll?.RuleAttackWithWeapon;
            if (damage.IsFake || roll == null || roll.IsFake || !roll.IsHit || attack == null ||
                attack.IsAttackOfOpportunity || evt.DamageBundle.WeaponDamage == null ||
                evt.DamageBundle.Weapon != attack.Weapon || attack.Weapon?.Blueprint.Category != WeaponCategory.Gore) return;
            var command = Owner.Commands?.Attack;
            if (!attack.IsCharge && command?.IsCharge != true) return;
            if (!Data.First((object)command ?? attack)) return;
            var dice = new Kingmaker.RuleSystem.Rules.ModifiableDiceFormula(new DiceFormula(2, DiceType.D6));
            evt.Add(new PhysicalDamage(dice, 0, PhysicalDamageForm.Piercing) { SourceFact = Fact });
        }
        public void OnEventDidTrigger(RulePrepareDamage evt) { }
    }
}
