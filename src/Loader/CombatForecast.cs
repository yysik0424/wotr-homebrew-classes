using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Inspect;
using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.Utility;
using Kingmaker.RuleSystem;

namespace HomebrewClasses.Loader
{
    internal static class CombatForecast
    {
        internal static string Ability(AbilityData data, UnitEntityData hover, bool ko, LoaderSettings options)
        {
            if (!options.PreviewHit && !options.PreviewEffects && !options.PreviewDefenses) return null;
            var bp = data.Blueprint;
            var caster = data.Caster.Unit;
            var area = bp.GetComponent<AbilityTargetsAround>();
            var target = data.TargetAnchor == AbilityTargetAnchor.Owner ? caster : data.TargetAnchor == AbilityTargetAnchor.Unit ? hover : null;
            string title = data.Name;
            if (area != null) {
                bool eligible = hover != null && !hover.Destroyed && (area.Targets == TargetType.Any ||
                    (area.Targets == TargetType.Enemy ? caster.IsEnemy(hover) : caster.IsAlly(hover)));
                target = eligible ? hover : null;
                title += (ko ? " · 반경 " : " · radius ") + area.AoERadius.Value + (ko ? "피트" : " ft");
                if (target != null) title += " · " + target.CharacterName + (ko ? " (범위 안일 때)" : " (if in range)");
            } else if (target != null && !target.Destroyed) {
                title += " → " + target.CharacterName;
                if (!data.CanTarget(new TargetWrapper(target))) return title + (ko ? "\n지정할 수 없는 대상" : "\nInvalid target");
            } else target = null;
            bool seen = target != null && ActionChecks.Revealed(target,UnitInfoPart.Defence);
            var checks = ActionChecks.Read(bp,seen ? target : null);
            var rows = new List<string>();
            bool charge = bp.GetComponent<AbilityCustomCharge>() != null;
            if (target != null && (charge || bp.GetComponent<AbilityDeliverAttackWithWeapon>() != null)) {
                var line = WeaponPreview.Panel(caster,target,ko,options,charge,false);
                if (!string.IsNullOrEmpty(line)) rows.Add(line);
            } else if (options.PreviewHit && checks.Attack.HasValue) {
                var line = seen ? HitEstimate.SpellChance(data,target,checks.Attack.Value,ko,true) : null;
                rows.Add(line ?? (ActionChecks.AttackName(checks.Attack.Value,ko) + (ko ? " · 명중률 미확인" : " · chance unknown")));
            }
            if (options.PreviewDefenses && target != null) {
                if (seen) {
                    var defenses = ActionChecks.DefenseValues(data,target,checks,ko,true);
                    if (checks.Attack.HasValue) {
                        var touch = checks.Attack.Value.IsTouch();
                        defenses.Insert(0,(touch ? (ko ? "접촉 AC " : "Touch AC ") : "AC ") +
                            (touch ? target.Stats.AC.Touch : target.Stats.AC.ModifiedValue));
                    }
                    if (defenses.Count > 0) rows.Add(string.Join(" · ",defenses));
                } else rows.Add(ko ? "대상 방어 미확인" : "Target defenses unknown");
            }
            if (options.PreviewEffects) {
                string effect = SkillPreview.Describe(bp,data,seen ? target : null,ko,"",true);
                if (!string.IsNullOrEmpty(effect)) rows.Add(effect);
            }
            return rows.Count == 0 ? null : title + "\n" + string.Join("\n",rows);
        }
    }
}
