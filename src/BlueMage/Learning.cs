using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.AreaLogic.Etudes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json;
using WotrClassMod.Common;

namespace BlueMage
{
    public sealed class Learning : UnitFactComponentDelegate<Learning.Journal>,
        IGlobalRulebookHandler<RuleCastSpell>, IUnitLifeStateChanged, IPartyCombatHandler,
        IAreaHandler, IEtudesUpdateHandler, IUnitReapplyFeaturesOnLevelUpHandler, IGlobalSubscriber
    {
        public sealed class Witness
        {
            [JsonProperty] public string Source, Unit, Area;
            [JsonProperty] public bool Defeated;
        }
        public sealed class Journal
        {
            [JsonProperty] public List<Witness> Pending = new List<Witness>();
        }
        const string MainCampaign = "fd2e11ebb8a14d6599450fc27f03486a";
        const string QuasitSecond = "9dfed67e29a1cdc45900bdde24d66a4e", QuasitFinal = "91cd42858e372f845ae2c82554412101";
        static readonly HashSet<string> Standalone = new HashSet<string> {
            "d79943b9b59b446ea5bfc14fa4005b26","e6fdda2539274c1e89d236be69f5a984",
            "e1bde745d6ad47c0bc9fb8e479b29153","d7f857701f7f44e0a02d571dea798f28"
        };
        static readonly Dictionary<string,string> Outcomes = new Dictionary<string,string> {
            {"5a75db49bf7aeaf4c9f0264cac3eed5c","d2b4b2a3f8201a4499f4abe503f135a2"},
            {"bb9fe2c12d6941a43bfd5d5090ac97b9","cd8666952065ce74d94d960a23482133"},
            {"85c7a3fd80f93db43a3e588ba5f5f9bc","fee0f0cf006c96f4f90f895ba8d73d97"}
        };
        static readonly Dictionary<string,Technique> BySource = Catalogue.All.ToDictionary(t => t.Source);
        static string Campaign => Game.Instance?.Player?.Campaign?.AssetGuid.ToString();
        static string Area => Game.Instance?.CurrentlyLoadedArea?.AssetGuid.ToString();
        Spellbook Book => Owner.GetSpellbook(Blueprints.Blue);
        [ThreadStatic] static Spellbook permittedBook;
        [ThreadStatic] static Technique permittedEntry;
        internal static bool MayAdd(Spellbook book, int tier, BlueprintAbility spell) =>
            ReferenceEquals(permittedBook,book) && permittedEntry?.Tier == tier && permittedEntry.Spell == spell;
        internal static bool Record(Spellbook book, Technique entry)
        {
            if (book == null || book.IsKnownOnLevel(entry.Spell,entry.Tier)) return false;
            var previousBook = permittedBook;
            var previousEntry = permittedEntry;
            permittedBook = book; permittedEntry = entry;
            try { return book.AddKnown(entry.Tier,entry.Spell) != null; }
            finally { permittedBook = previousBook; permittedEntry = previousEntry; }
        }
        void SyncDlc()
        {
            var book = Book;
            if (book == null || !Standalone.Contains(Campaign)) return;
            int max = Rules.MaxTier(Owner.Progression.GetClassLevel(Blueprints.Druid));
            foreach (var entry in Catalogue.All.Where(t => t.Tier <= max)) Record(book,entry);
        }
        protected override void OnActivate() => SyncDlc();
        public void HandleUnitReapplyFeaturesOnLevelUp() => SyncDlc();
        public void OnAreaDidLoad()
        {
            SyncDlc();
            Resolve();
        }
        public void OnAreaBeginUnloading() {}
        public void OnEventAboutToTrigger(RuleCastSpell evt) {}
        public void OnEventDidTrigger(RuleCastSpell evt)
        {
            if (Campaign != MainCampaign || !evt.Success || evt.Result == null || evt.IsCutscene || evt.IsDuplicateSpellApplied) return;
            var enemy = evt.Initiator;
            if (!BySource.TryGetValue(evt.Spell.Blueprint.AssetGuid.ToString(),out var entry) ||
                entry.Boss != null && enemy.Blueprint.AssetGuid.ToString() != entry.Boss || Book == null || Book.IsKnownOnLevel(entry.Spell,entry.Tier)) return;
            if (!CanWitness(Owner,enemy)) return;
            if (!Data.Pending.Any(w => w.Source == entry.Source && w.Unit == enemy.UniqueId))
                Data.Pending.Add(new Witness { Source = entry.Source, Unit = enemy.UniqueId, Area = Area, Defeated = enemy.State.IsDead && entry.Boss != QuasitSecond });
        }
        static bool CanWitness(UnitEntityData observer, UnitEntityData enemy)
        {
            if (!observer.IsInGame || !enemy.IsInGame || !observer.IsInCombat || !observer.State.IsConscious || !observer.IsEnemy(enemy) ||
                observer.State.HasCondition(UnitCondition.Blindness) || !observer.Memory.ContainsVisible(enemy) ||
                !observer.HasLOS(enemy) || UnitPartConcealment.Calculate(observer,enemy,false) == Concealment.Total) return false;
            return !enemy.IsSummoned(out var summoner) || summoner == null || observer.IsEnemy(summoner);
        }
        public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState oldState)
        {
            if (!unit.State.IsDead) return;
            foreach (var w in Data.Pending) {
                var t = BySource[w.Source];
                if (t.Boss == QuasitSecond ? w.Area == Area && unit.Blueprint.AssetGuid.ToString() == QuasitFinal : w.Unit == unit.UniqueId)
                    w.Defeated = true;
            }
            Resolve();
        }
        public void HandlePartyCombatStateChanged(bool inCombat) { if (!inCombat) Resolve(); }
        public void OnEtudesUpdate() { if (Data.Pending.Count != 0) Resolve(); }
        void Resolve()
        {
            var player = Game.Instance?.Player;
            if (Data.Pending.Count == 0 || player == null || player.IsInCombat || Campaign != MainCampaign || Book == null) return;
            foreach (var w in Data.Pending.ToArray())
            {
                var entry = BySource[w.Source];
                bool carries = entry.Boss == QuasitSecond || entry.Boss != null && Outcomes.ContainsKey(entry.Boss);
                if (!w.Defeated && entry.Boss != null && Outcomes.TryGetValue(entry.Boss,out var outcome) && player.EtudesSystem != null)
                    w.Defeated = !player.EtudesSystem.EtudeIsNotStarted(BlueprintUtil.Get<BlueprintEtude>(outcome));
                if (w.Defeated && Record(Book,entry))
                    Notify(Owner,entry);
                if (w.Defeated || !carries || Area != null && Area != w.Area) Data.Pending.Remove(w);
            }
        }
        static void Notify(UnitEntityData owner, Technique entry)
        {
            string message = string.Format(Strings.L("Learned").ToString(),owner.CharacterName,entry.Spell.Name,entry.Tier);
            EventBus.RaiseEvent<IWarningNotificationUIHandler>(h => h.HandleWarning(message,false));
        }
    }

    [HarmonyPatch(typeof(Spellbook),"AddKnown")]
    internal static class JournalOnly
    {
        static bool Prefix(Spellbook __instance, int __0, BlueprintAbility __1) =>
            __instance.Blueprint != Blueprints.Blue || Learning.MayAdd(__instance,__0,__1);
    }

    [HarmonyPatch(typeof(Spellbook),"GetMaxSpellLevel")]
    internal static class BlueTiers
    {
        static bool Prefix(Spellbook __instance, ref int __result)
        {
            if (__instance.Blueprint != Blueprints.Blue) return true;
            __result = Rules.MaxTier(__instance.Owner.Progression.GetClassLevel(Blueprints.Druid));
            return false;
        }
    }

    [HarmonyPatch(typeof(Spellbook),"GetSpellsPerDay")]
    internal static class BlueSlots
    {
        static bool Prefix(Spellbook __instance, int __0, ref int __result)
        {
            if (__instance.Blueprint != Blueprints.Blue) return true;
            __result = __0 > 0 && __0 <= __instance.MaxSpellLevel ? Rules.Slots : 0;
            return false;
        }
    }
}
