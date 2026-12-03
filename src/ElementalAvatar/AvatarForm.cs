using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.Utility;
using WotrClassMod.Common;

namespace ElementalAvatar
{
    internal static class AvatarForms
    {
        internal static int Level(UnitEntityData unit)
        {
            var data = unit?.Progression.GetClassData(Blueprints.Kineticist);
            return data != null && data.Archetypes.Contains(Blueprints.Archetype) ? data.Level : 0;
        }
        internal static bool HasFocus(UnitEntityData unit, int element) =>
            unit != null && unit.Progression.Features.Enumerable.Any(f => f.Blueprint.AssetGuid == Blueprints.FocusGuids[element]);
        internal static Buff Current(UnitEntityData unit) =>
            unit?.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint.GetComponent<AvatarBurnReduction>() != null);

        internal static TimeSpan? Duration(int level) =>
            Rules.Tier(level) == 2 ? (TimeSpan?)null : TimeSpan.FromMinutes(level);
    }

    public sealed class AvatarFormCost : AbilityResourceLogic
    {
        public override int CalculateCost(AbilityData ability) =>
            Rules.Tier(AvatarForms.Level(ability.Caster.Unit)) == 2 ? 0 : Amount;
    }

    public sealed class AvatarTraining : UnitFactComponentDelegate
    {
        public int Tier;
        protected override void OnDeactivate()
        {
            var current = AvatarForms.Current(Owner);
            if (current == null) return;
            for (int e=0;e<Rules.Elements.Length;e++)
                if (current.Blueprint == Blueprints.Active[e,Tier]) { current.Remove(); return; }
        }
    }

    public sealed class AvatarFormCommand : AbilityApplyEffect, IAbilityCasterRestriction, IAbilityVisibilityProvider
    {
        public bool IsActionBarSelectionActive(AbilityData ability) => Element >= 0 &&
            AvatarForms.Current(ability.Caster.Unit)?.Blueprint.GetComponent<AvatarBurnReduction>()?.Element == Element;

        public int Element;
        public bool IsAbilityVisible(AbilityData ability) => Element < 0
            ? AvatarForms.Current(ability.Caster.Unit) != null : AvatarForms.HasFocus(ability.Caster.Unit,Element);

        public bool IsCasterRestrictionPassed(UnitEntityData caster)
        {
            if (caster == null || !caster.State.CanAct || caster.State.IsDead) return false;
            if (Element < 0) return AvatarForms.Current(caster) != null;
            return Rules.Tier(AvatarForms.Level(caster)) >= 0 && AvatarForms.HasFocus(caster,Element)
                && !caster.Body.IsPolymorphed && AvatarForms.Current(caster) == null;
        }
        public string GetAbilityCasterRestrictionUIText() =>
            Strings.L(Element < 0 ? "Dismiss.desc" : "Require.desc").ToString();

        public override void Apply(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context.Caster;
            if (!IsCasterRestrictionPassed(caster)) return;
            if (Element < 0) { AvatarForms.Current(caster).Remove(); return; }
            int level = AvatarForms.Level(caster);
            caster.Buffs.AddBuff(Blueprints.Active[Element,Rules.Tier(level)],context,AvatarForms.Duration(level));
        }
    }
}
