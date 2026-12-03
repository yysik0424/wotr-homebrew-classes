using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UMM = UnityModManagerNet.UnityModManager;

namespace HomebrewClasses.Loader
{
    public static class Main
    {
        public static bool Load(UMM.ModEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            var settings = UMM.ModSettings.Load<LoaderSettings>(entry);
            if (settings == null)
            {
                entry.Logger.Error(LoaderText.InvalidSettings);
                return false;
            }
            var ids = ModuleLedger.Modules.Select(m => m.Id).ToArray();
            var routes = BundlePatches.Install(ids, message => entry.Logger.Error(message));
            BismuthRelic.Install(entry.Logger.Error);
            ClassPicker.Install(entry.Logger.Error, entry.Logger.Log);
            ReserveExperience.Install(settings, entry.Logger.Error);
            var resolver = new AssemblyNameResolver(ids);
            resolver.Install();
            var classes = new List<ClassHost>(ModuleLedger.Modules.Length);
            bool hasDuplicate = false;
            foreach (var module in ModuleLedger.Modules)
            {
                bool duplicate = UMM.FindMod(module.Id) != null;
                hasDuplicate |= duplicate;
                var decision = LoaderPlan.Decide(module, settings.IsEnabled(module.Id), Probe, duplicate, out var ko, out var en);
                var host = new ClassHost(module, decision, ko, en, resolver, message => entry.Logger.Error(message));
                if (decision == ClassDecision.Load && host.Load(entry.Path) == LoadState.Loaded)
                    routes.Activate(module.Id, host.Hooks);
                classes.Add(host);
                entry.Logger.Log(module.Id + " — " + host.Describe());
            }
            SpellbookIntegration.Install(classes.Where(host => host.State == LoadState.Loaded).Select(host => host.Module.Id), entry.Logger.Error, entry.Logger.Log);
            BubbleBuffsCompatibility.Install(UMM.FindMod("BubbleBuffs"), entry.Logger.Error);
            CombatPreview.Options = settings;
            CombatPreview.Install(entry.Logger.Error);
            ActionBarSelection.Install(entry.Logger.Error);
            QuickCastSelection.Watch();
            QuickItemsCompatibility.Watch(entry.Logger.Log);
            entry.OnUpdate = (e, dt) =>
            {
                foreach (var host in classes) host.Tick(dt);
                SpellbookIntegration.Tick(dt);
                CombatPreview.Tick();
                QuickCastSelection.Tick(entry.Logger.Error);
                QuickItemsCompatibility.Tick(entry.Logger.Error);
            };
            bool hasModMenu = UMM.FindMod("ModMenu") != null;
            entry.OnGUI = e =>
            {
                if (hasDuplicate) GUILayout.Label(LoaderText.DuplicateWarning);
                GUILayout.Label("대기 동료 경험치 / Reserve companion XP");
                GUILayout.Label("본편 ‘활성 동료만 경험치 획득’ 사용 시 다음 파티 보상부터 적용됩니다.\nWith active-only XP enabled, this applies from the next party reward.");
                settings.ReserveExperienceQuarters = GUILayout.Toolbar(settings.ReserveExperienceQuarters, ReserveExperience.Options);
                bool ko = ActionChecks.Korean(null);
                GUILayout.Space(8f);
                GUILayout.Label(ko ? "턴제 전투 정보" : "Turn-based combat information");
                settings.PreviewHit = GUILayout.Toggle(settings.PreviewHit, ko ? "첫 타격 예상 명중률" : "Estimated first-hit chance");
                settings.PreviewEffects = GUILayout.Toggle(settings.PreviewEffects, ko ? "피해와 능력 효과" : "Damage and ability effects");
                settings.PreviewDefenses = GUILayout.Toggle(settings.PreviewDefenses, ko ? "대상 방어도·내성·저항" : "Target AC, saves and resistances");
                settings.PreviewFollowUps = GUILayout.Toggle(settings.PreviewFollowUps, ko ? "전력 공격의 후속타 명중률" : "Full-attack follow-up chances");
                settings.PreviewResults = GUILayout.Toggle(settings.PreviewResults, ko ? "행동 후 최근 전투 결과" : "Recent combat result after the action");
                settings.PreviewTooltips = GUILayout.Toggle(settings.PreviewTooltips, ko ? "능력 툴팁에 상세 설명" : "Detailed ability tooltips");
                GUILayout.Space(8f);
                GUILayout.Label(LoaderText.Restart);
                if (hasModMenu) GUILayout.Label(LoaderText.LegacySave);
                foreach (var host in classes)
                {
                    string id = host.Module.Id;
                    bool before = settings.IsEnabled(id);
                    GUILayout.BeginHorizontal();
                    bool after = GUILayout.Toggle(before, host.Module.Display);
                    if (after != before) settings.SetEnabled(id, after);
                    GUILayout.Label(host.Describe());
                    GUILayout.EndHorizontal();
                }
            };
            entry.OnSaveGUI = e => settings.Save(e);
            return true;
        }

        static ModProbe Probe(string id)
        {
            var entry = UMM.FindMod(id);
            return entry == null ? default(ModProbe) : new ModProbe
                { Found = true, Enabled = entry.Enabled, Active = entry.Active, HasLoadError = entry.ErrorOnLoading };
        }
    }
}
