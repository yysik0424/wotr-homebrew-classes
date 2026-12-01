using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.DialogSystem;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.ElementsSystem;
using Kingmaker.Items;

namespace HomebrewClasses.Loader
{
    internal static class BismuthDialogue
    {
        // The second and third native menus are the two optional response lists in the post-battle banner scene.
        internal static readonly string[] Menus = {
            "2f5b7e0b76d3c5a42a431e1e33a8db09", "195003bddff3e794cbf69617bbf2d1c4", "20a1be61aa7680e45890656b204e6fe8"
        };
        const string Storyteller = "da4c28dd01413694f82b08b728a8c6e5";
        internal const string Drezen = "2570015799edf594daf2f076f2f975d8", Iz = "2ccc6731787b6ec41ab5adc13f1b9ce9";
        internal const string Tower = "460d63306a61d5d4bb4573302a1afaf4", TowerFloor2 = "2943eea732b7ce24ab6cce41339c8bd3", TowerFloor3 = "b1048b8c75f43ff41990807998164e80";
        const string Banner = "161f97a88062fec48ab3a562c9b3670b";
        static BlueprintDialog banner;
        internal static T Get<T>(string id) where T : BlueprintScriptableObject =>
            ResourcesLibrary.TryGetBlueprint<T>(id) ?? throw new InvalidOperationException("Missing Bismuth asset " + id);
        internal static T Register<T>(T value, string id, string name) where T : BlueprintScriptableObject
        {
            value.name = "HomebrewBismuth" + name;
            value.AssetGuid = BlueprintGuid.Parse(id);
            value.OnEnable();
            ResourcesLibrary.BlueprintsCache.AddCachedBlueprint(value.AssetGuid, value);
            return value;
        }

        internal static void Build()
        {
            var lists = Menus.Select(Get<BlueprintAnswersList>).ToArray();
            var speaker = SpellbookIntegration.Ref<BlueprintUnitReference>(Get<BlueprintUnit>(Storyteller));
            banner = Get<BlueprintDialog>(Banner);
            for (int menu = 0; menu < lists.Length; menu++) {
                var list = lists[menu];
                foreach (bool tiger in new[] { false, true })
                for (int stage = 1; stage <= 3; stage++) {
                    // Stable per-menu reply IDs let each optional exchange return to its own original choices.
                    string stem = (tiger ? "716dc907ce294691aa7300000000" : "749e4af24150458bba6a00000000") + menu + stage;
                    var cue = new BlueprintCue {
                        Text = BismuthText.Key((tiger ? "tiger.reply" : "reply") + stage), Conditions = Conditions(), OnShow = Actions(), OnStop = Actions(),
                        Continue = new CueSelection(), TurnSpeaker = false, Experience = DialogExperience.NoExperience,
                        Speaker = new DialogSpeaker { MoveCamera = false },
                        Answers = new List<BlueprintAnswerBaseReference>{SpellbookIntegration.Ref<BlueprintAnswerBaseReference>(list)}
                    };
                    AccessTools.Field(typeof(DialogSpeaker), "m_SpeakerPortrait").SetValue(cue.Speaker, speaker);
                    AccessTools.Field(typeof(DialogSpeaker), "m_Blueprint").SetValue(cue.Speaker, speaker);
                    Register(cue, stem + "01", "Reply" + menu + stage);
                    var answer = new BlueprintAnswer {
                        Text = BismuthText.Key((tiger ? "tiger.ask" : "ask") + stage), FakeChecks = new CheckData[0],
                        CharacterSelection = new CharacterSelection { SelectionType = CharacterSelection.Type.Clear, ComparisonStats = new Kingmaker.EntitySystem.Stats.StatType[0] },
                        ShowCheck = new ShowCheck { Type = Kingmaker.EntitySystem.Stats.StatType.Unknown }, Experience = DialogExperience.NoExperience,
                        ShowConditions = Conditions(new BismuthOffer { Stage = stage, Camp = menu != 0, Tiger = tiger }),
                        SelectConditions = Conditions(new BismuthFunds { Stage = stage }),
                        OnSelect = Actions(new RestoreBismuth { Stage = stage, Camp = menu != 0, Tiger = tiger }),
                        NextCue = new CueSelection { Cues = new List<BlueprintCueBaseReference> { SpellbookIntegration.Ref<BlueprintCueBaseReference>(cue) } }
                    };
                    foreach (var element in answer.ShowConditions.Conditions.Cast<Element>()
                        .Concat(answer.SelectConditions.Conditions).Concat(answer.OnSelect.Actions)) {
                        element.name = "$StorytellerRelic$" + element.GetType().Name + stem;
                        answer.ElementsArray.Add(element);
                    }
                    Register(answer, stem + "02", "Answer" + menu + stage);
                    if (!list.Answers.Any(x => x.Guid == answer.AssetGuid))
                        list.Answers.Insert(0, SpellbookIntegration.Ref<BlueprintAnswerBaseReference>(answer));
                }
            }
        }
        static ActionList Actions(params GameAction[] a) => new ActionList { Actions = a };
        static ConditionsChecker Conditions(params Condition[] c) => new ConditionsChecker { Conditions = c };

        internal static int Limit(int chapter, string area, bool atBanner, bool sawBanner)
        {
            if (chapter == 3 && area == Drezen) return 1;
            if (chapter == 4 && (area == Tower || area == TowerFloor2 || area == TowerFloor3)) return 2;
            if (chapter == 5 && area == Iz && (atBanner || sawBanner)) return 3;
            if (chapter == 5 && area == Drezen) return sawBanner ? 3 : 2;
            return 0;
        }
        internal static ItemEntity Offer(int stage, bool camp, bool tiger)
        {
            var game = Game.Instance;
            var p = game.Player;
            int limit = Limit(p.Chapter, game.CurrentlyLoadedArea?.AssetGuid.ToString(), camp, p.Dialog.ShownDialogs.Contains(banner));
            if (stage < 1 || stage > limit) return null;
            // An equipped usable can belong to the individual unit's inventory instead of the shared inventory.
            var carried = p.Inventory.Items.AsEnumerable().Concat(p.Party.Concat(p.RemoteCompanions)
                .Where(u => u?.Body?.QuickSlots != null)
                .SelectMany(u => u.Body.QuickSlots).Select(s => s?.MaybeItem));
            return carried.FirstOrDefault(i => (tiger ? TigerRelic.IsCat(i) : BismuthRelic.IsStatue(i)) && BismuthRelic.Stage(i) == stage - 1);
        }
        internal static void Restore(int stage, bool camp, bool tiger)
        {
            var item = Offer(stage, camp, tiger);
            if (item == null) return;
            var player = Game.Instance.Player;
            var part = item.Ensure<StorytellerRestoration>();
            if (!BismuthRelic.Purchase(part, stage, player.SpendMoney)) return;
            // The purchased stage is also read on every future summon or load.
            if (item.HoldingSlot?.Owner?.Unit is Kingmaker.EntitySystem.Entities.UnitEntityData owner)
                {
                if (tiger) TigerRelic.Refresh(owner);
                else BismuthRelic.Refresh(owner, item);
            }
        }
    }
    public sealed class BismuthOffer : Condition
    {
        public int Stage;
        public bool Camp, Tiger;
        protected override bool CheckCondition() => BismuthDialogue.Offer(Stage, Camp, Tiger) != null;
        protected override string GetConditionCaption() => "Bismuth restoration " + Stage;
    }
    public sealed class BismuthFunds : Condition
    {
        public int Stage;
        protected override bool CheckCondition() => Game.Instance.Player.Money >= BismuthRelic.Price(Stage);
        protected override string GetConditionCaption() => BismuthRelic.Price(Stage) + (BismuthText.Korean ? "골드" : " gold");
    }
    public sealed class RestoreBismuth : GameAction
    {
        public int Stage;
        public bool Camp, Tiger;
        public override string GetCaption() => "Restore Bismuth " + Stage;
        public override void RunAction() => BismuthDialogue.Restore(Stage, Camp, Tiger);
    }
}
