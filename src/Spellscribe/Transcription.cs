using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json;
using WotrClassMod.Common;

namespace Spellscribe
{
    internal static class Transcription
    {
        // Approved Combat Transcription DC and wizard spell tiers, 2026-11-29.
        internal const int BaseDC = 15;
        internal const int HighestTier = 9;

        internal static void Build(BlueprintFeature feature) =>
            BlueprintUtil.AddComponents(feature, new TranscriptionObserver());

        internal static void AddStrings(Dictionary<string,(string Ko,string En)> strings)
        {
            strings.Add("Transcription.Replace", ("{0}의 여백에 {1}이(가) 있습니다. 새로 목격한 {2}(으)로 교체할까요?", "{0} has {1} in the margin. Replace it with the newly witnessed {2}?"));
            strings.Add("Transcription.Take", ("새 주문 기록", "Record new spell"));
            strings.Add("Transcription.Keep", ("기존 기록 유지", "Keep current spell"));
            strings.Add("Transcription.Cast", ("전투 필사 · {0} ({1}단계 1회)", "Combat Transcription · {0} (one level-{1} use)"));
        }

        internal static TranscriptionObserver.Margin FindMargin(UnitEntityData unit)
        {
            if (unit == null || Blueprints.TranscriptionFeature == null) return null;
            var fact = unit.GetFact(Blueprints.TranscriptionFeature);
            return fact == null || !fact.Active ? null : fact.SelectComponentsWithRuntime<TranscriptionObserver>()
                .Single().GetData<TranscriptionObserver.Margin>();
        }

        internal static int Tier(Spellbook book, BlueprintAbility spell)
        {
            if (book == null || book.Blueprint != Blueprints.Book || spell == null || !spell.IsSpell) return -1;
            // E.g. Resist Energy has a listed container and individually cast elemental variants.
            // Save the actual observed variant, but read its tier from its wizard-list entry.
            for (var form = spell; form != null; form = form.Parent)
            {
                int tier = book.Blueprint.SpellList.GetLevel(form);
                if (tier >= 0) return tier > 0 && tier <= HighestTier && tier <= book.MaxSpellLevel ? tier : -1;
                if (form.Parent == null || !form.Parent.HasVariant(form)) break;
            }
            return -1;
        }

        internal static bool CanWitness(UnitEntityData observer, UnitEntityData enemy)
        {
            if (enemy == null || observer == null || !observer.IsInGame || !enemy.IsInGame ||
                !observer.IsInCombat || !observer.State.IsConscious || !observer.IsEnemy(enemy) ||
                observer.State.HasCondition(UnitCondition.Blindness) || !observer.Memory.ContainsVisible(enemy))
                return false;
            // HasLOS checks this observer's native vision-range cache as well as scene geometry.
            return observer.HasLOS(enemy) && UnitPartConcealment.Calculate(observer, enemy, false) != Concealment.Total;
        }

        internal static void Refresh() =>
            EventBus.RaiseEvent<IUnitActionBarUpdateHandler>(h => h.HandleActionBarUpdated());
    }

    public sealed class TranscriptionObserver : UnitFactComponentDelegate<TranscriptionObserver.Margin>,
        IGlobalRulebookHandler<RuleCastSpell>, IRestFinishedHandler, IGlobalSubscriber
    {
        public sealed class Margin
        {
            [JsonProperty] public string SpellId;
            [JsonProperty] public int Tier;
            [JsonIgnore] internal readonly Queue<BlueprintAbility> Offers = new Queue<BlueprintAbility>();
            [JsonIgnore] internal int Revision;
            [JsonIgnore] internal int RestEpoch;
            [JsonIgnore] internal bool ShowingChoice;

            internal void Record(BlueprintAbility spell, int tier)
            {
                SpellId = spell == null ? null : spell.AssetGuid.ToString();
                Tier = spell == null ? 0 : tier;
                Revision++;
            }

            internal void Reset()
            {
                Record(null, 0);
                RestEpoch++;
                ShowingChoice = false;
                Offers.Clear();
            }
        }

        public void OnEventAboutToTrigger(RuleCastSpell evt)
        {
            // A queued command can outlive the prepared slot or the recording.
            if (evt.Initiator == Owner && evt.Spell is TranscriptionCast cast && !cast.Ready())
                evt.ForceFail = true;
        }

        public void OnEventDidTrigger(RuleCastSpell evt)
        {
            if (!evt.Success || evt.Result == null || evt.IsCutscene || evt.IsDuplicateSpellApplied ||
                evt.Spell.StickyTouch != null || !evt.Spell.Blueprint.IsSpell || evt.Initiator == Owner ||
                !Transcription.CanWitness(Owner, evt.Initiator)) return;
            var book = Owner.Descriptor.GetSpellbook(Blueprints.Book);
            var observed = evt.Spell.Blueprint;
            int tier = Transcription.Tier(book, observed);
            if (tier < 0) return;
            if (!Rulebook.Trigger(new RuleSkillCheck(Owner, StatType.SkillKnowledgeArcana, Transcription.BaseDC + tier) {
                Reason = Fact
            }).Success) return;
            var margin = Data;
            if (margin.SpellId == observed.AssetGuid.ToString()) return;
            if (margin.SpellId == null)
            {
                margin.Record(observed, tier);
                Transcription.Refresh();
                return;
            }
            if (!Owner.IsDirectlyControllable || margin.Offers.Contains(observed)) return;
            margin.Offers.Enqueue(observed);
            OfferNext(Owner, margin);
        }

        // Native message boxes queue across characters. Sequence each character's offers so
        // a second successful check compares against the actual result of the first choice.
        static void OfferNext(UnitEntityData owner, Margin margin)
        {
            if (margin.ShowingChoice || !ReferenceEquals(Transcription.FindMargin(owner), margin)) return;
            var book = owner.Descriptor.GetSpellbook(Blueprints.Book);
            while (margin.Offers.Count > 0)
            {
                var incoming = margin.Offers.Dequeue();
                int tier = Transcription.Tier(book, incoming);
                if (tier < 0 || margin.SpellId == incoming.AssetGuid.ToString()) continue;
                if (margin.SpellId == null)
                {
                    margin.Record(incoming, tier);
                    Transcription.Refresh();
                    continue;
                }
                var previous = BlueprintUtil.Get<BlueprintAbility>(margin.SpellId);
                int epoch = margin.RestEpoch;
                int revision = margin.Revision;
                margin.ShowingChoice = true;
                string question = string.Format(Strings.L("Transcription.Replace").ToString(),
                    owner.CharacterName, previous.Name, incoming.Name);
                UIUtility.ShowMessageBox(question, MessageModalBase.ModalType.Dialog, result => {
                    if (epoch != margin.RestEpoch || !ReferenceEquals(Transcription.FindMargin(owner), margin)) return;
                    margin.ShowingChoice = false;
                    if (result == MessageModalBase.ButtonType.Yes && revision == margin.Revision)
                    {
                        margin.Record(incoming, tier);
                        Transcription.Refresh();
                    }
                    OfferNext(owner, margin);
                }, yesLabel: Strings.L("Transcription.Take").ToString(), noLabel: Strings.L("Transcription.Keep").ToString());
                break;
            }
        }

        public void HandleRestFinished(RestStatus status)
        {
            if (!status.RestSucceeded) return;
            Data.Reset();
            Transcription.Refresh();
        }
    }
}
