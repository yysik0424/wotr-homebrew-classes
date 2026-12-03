using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using Newtonsoft.Json;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace DivineVessel
{
    internal static class Doctrine
    {
        internal sealed class Entry
        {
            internal BlueprintAbility Root;
            internal BlueprintAbility[] Leaves;
            internal int Tier;
            internal bool Fixed;
            internal BlueprintFeature Lesson;
            internal readonly HashSet<BlueprintGuid> Domains = new HashSet<BlueprintGuid>();

            internal bool IsGeneral(UnitEntityData owner) => Fixed || (Lesson != null && owner.HasFact(Lesson));

            internal bool Available(UnitEntityData owner, int maximum, HashSet<BlueprintGuid> domains)
            {
                return Tier <= maximum && (IsGeneral(owner) || Domains.Overlaps(domains));
            }
        }

        static Entry[] supportLessons;
        static readonly List<Entry> entries = new List<Entry>();
        static readonly Dictionary<BlueprintGuid, BlueprintSpellList> domainLists = new Dictionary<BlueprintGuid, BlueprintSpellList>();
        static readonly Dictionary<int, BlueprintFeatureSelection> selections = new Dictionary<int, BlueprintFeatureSelection>();
        static readonly HashSet<BlueprintGuid> reportedUnknownDomains = new HashSet<BlueprintGuid>();
        static BlueprintFeatureSelection primary, secondary;
        static readonly string[] axes = { "Good", "Evil", "Law", "Chaos" }; // Four ward auras in NativeSpells.Choices[7].

        internal static void Build()
        {
            primary = Get<BlueprintFeatureSelection>("48525e5da45c9c243a343fc6545dbdb9");
            secondary = Get<BlueprintFeatureSelection>("43281c3d7fe18cc4d91928395837cd1e");
            foreach (var row in NativeSpells.Domains)
            {
                var list = Get<BlueprintSpellList>(row[2]);
                AddDomain(BlueprintGuid.Parse(row[0]), list);
                if (row[1] != null) AddDomain(BlueprintGuid.Parse(row[1]), list);
            }
            // Include installed domain additions with a declared list. Some secondary
            // progressions reference the matching primary as a mutually exclusive choice.
            foreach (var domain in primary.AllFeatures.Concat(secondary.AllFeatures).Distinct())
            {
                if (domainLists.ContainsKey(domain.AssetGuid)) continue;
                var special = domain.GetComponents<AddSpecialSpellList>()
                    .Where(c => c.CharacterClass == Blueprints.Cleric && (c.Archetype == null || c.Archetype == Blueprints.Archetype))
                    .Select(c => c.SpellList);
                var learnedLists = domain.GetComponents<LearnSpellList>()
                    .Where(c => c.CharacterClass == Blueprints.Cleric && (c.Archetype == null || c.Archetype == Blueprints.Archetype))
                    .Select(c => c.SpellList);
                var list = special.Concat(learnedLists).Where(s => s != null).Distinct().ToArray();
                if (list.Length == 1) AddDomain(domain.AssetGuid, list[0]);
            }
            foreach (var domain in secondary.AllFeatures.Where(d => !domainLists.ContainsKey(d.AssetGuid)))
            {
                var lists = domain.GetComponents<PrerequisiteNoFeature>().Where(c => c.Feature != null && domainLists.ContainsKey(c.Feature.AssetGuid))
                    .Select(c => domainLists[c.Feature.AssetGuid]).Distinct().ToArray();
                if (lists.Length == 1) AddDomain(domain.AssetGuid, lists[0]);
            }

            for (int i = 0; i < NativeSpells.Fixed.Length; i++)
                GetEntry(Get<BlueprintAbility>(NativeSpells.Fixed[i]), i + 1).Fixed = true;
            var learned = new List<BlueprintFeature>();
            for (int tier = 1; tier <= 9; tier++)
            {
                var options = new List<BlueprintFeature>();
                foreach (var id in NativeSpells.Choices[tier - 1])
                {
                    var e = GetEntry(Get<BlueprintAbility>(id), tier);
                    var feat = Blueprints.Make<BlueprintFeature>("Lesson" + id, f => {
                        DoctrineMenu.UseSpellText(f, e.Root);
                        f.Ranks = 1;
                        f.IsClassFeature = true;
                    });
                    e.Lesson = feat;
                    if (tier == 8 && options.Count < axes.Length)
                        AddComponents(feat, new AuraRequirement { Axis = axes[options.Count] });
                    options.Add(feat);
                }
                if (tier == 9) options.AddRange(learned);
                else if (tier >= 7) learned.AddRange(options);
                string key = "DoctrineTier" + tier;
                selections[tier] = Blueprints.Make<BlueprintFeatureSelection>(key, s => {
                    Blueprints.Name(s, key, options[0].Icon);
                    s.IsClassFeature = true;
                    s.Ranks = 1;
                    var refs = options.Select(f => Ref<BlueprintFeatureReference>(f.AssetGuid.ToString())).ToArray();
                    SetField(s, "m_AllFeatures", refs);
                    SetField(s, "m_Features", refs);
                });
            }
            AddComponents(Blueprints.Training, new DoctrineMemory());
            supportLessons = entries.Where(e => e.Tier <= 6 && e.Lesson != null).OrderBy(e => e.Tier).ToArray();
            DoctrineMenu.Build(entries);
        }

        static void AddDomain(BlueprintGuid id, BlueprintSpellList list)
        {
            domainLists.Add(id, list);
            foreach (var row in list.SpellsByLevel.Where(r => r.SpellLevel >= 1 && r.SpellLevel <= 9))
                foreach (var spell in row.Spells)
                    GetEntry(spell, row.SpellLevel).Domains.Add(id);
        }

        static Entry GetEntry(BlueprintAbility spell, int tier)
        {
            if (spell == null) throw new InvalidOperationException("Unresolved Divine Vessel spell at tier " + tier);
            var e = entries.Find(item => item.Root == spell && item.Tier == tier);
            if (e != null) return e;
            e = new Entry { Root = spell, Tier = tier, Leaves = Leaves(spell, new HashSet<BlueprintGuid>()).Distinct().ToArray() };
            if (e.Leaves.Length == 0) throw new InvalidOperationException("Empty spell variants: " + spell.name);
            entries.Add(e);
            return e;
        }

        static IEnumerable<BlueprintAbility> Leaves(BlueprintAbility spell, HashSet<BlueprintGuid> ancestors)
        {
            if (!ancestors.Add(spell.AssetGuid)) throw new InvalidOperationException("Spell variant cycle: " + spell.name);
            var variants = spell.GetComponent<AbilityVariants>();
            var shadow = spell.GetComponent<AbilityShadowSpell>();
            if (shadow != null)
            {
                foreach (var source in shadow.GetAvailableSpells())
                    foreach (var leaf in Leaves(source, ancestors))
                        yield return Delivery.ForShadow(spell, leaf);
            }
            else if (variants == null) yield return spell;
            else foreach (var child in variants.Variants)
                foreach (var leaf in Leaves(child, ancestors)) yield return leaf;
            ancestors.Remove(spell.AssetGuid);
        }

        // Read the actual cleric selection records; Impossible Domain can grant additional
        // progression facts, but those are not either of the two chosen cleric domains.
        internal static HashSet<BlueprintGuid> DomainsOf(UnitEntityData owner)
        {
            var result = new HashSet<BlueprintGuid>();
            foreach (var selector in new[] { primary, secondary })
            {
                var data = owner.Progression.GetSelectionData(selector);
                foreach (var domain in data.SelectionsByLevel.Values.SelectMany(x => x))
                {
                    if (!domainLists.ContainsKey(domain.AssetGuid) && reportedUnknownDomains.Add(domain.AssetGuid))
                        ModContext.LogError("Cannot resolve a spell list for selected domain " + domain.name + " (" + domain.AssetGuid + ")");
                    result.Add(domain.AssetGuid);
                }
            }
            return result;
        }

        internal static BlueprintFeatureSelection Selection(int tier) => selections[tier];
        internal static int Tier(UnitEntityData caster) => Rules.LevelToTier(caster.Progression.GetClassLevel(Blueprints.Cleric));

        internal static DoctrineMemory.Preparation Memory(UnitEntityData caster)
        {
            var fact = caster?.GetFact(Blueprints.Training);
            return fact == null ? null : fact.SelectComponentsWithRuntime<DoctrineMemory>().Single().GetData<DoctrineMemory.Preparation>();
        }

        internal static BlueprintAbility Resolve(Entry e, DoctrineMemory.Preparation memory)
        {
            if (e.Leaves.Length == 1) return e.Leaves[0];
            if (memory != null && memory.Variants.TryGetValue(e.Root.AssetGuid.ToString(), out var id))
            {
                var selected = e.Leaves.FirstOrDefault(leaf => leaf.AssetGuid.ToString() == id);
                if (selected != null) return selected;
            }
            // Default the common energy and alignment wards to fire and evil.
            return e.Leaves.FirstOrDefault(leaf => leaf.name.IndexOf("Fire", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    (e.Root.name.StartsWith("ResistEnergy") || e.Root.name.StartsWith("ProtectionFromEnergy"))) ??
                e.Leaves.FirstOrDefault(leaf => leaf.name.IndexOf("Evil", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    e.Root.name.StartsWith("ProtectionFromAlignment")) ?? e.Leaves[0];
        }

        internal static BlueprintAbility Canonical(BlueprintAbility spell) =>
            spell.GetComponent<AbilityEffectStickyTouch>()?.TouchDeliveryAbility ?? spell;

        static Entry PreparedEntry(UnitEntityData caster, DoctrineMemory.Preparation memory, int maximum, HashSet<BlueprintGuid> domains)
        {
            if (string.IsNullOrEmpty(memory?.UpperRoot)) return null;
            return entries.Where(e => e.Root.AssetGuid.ToString() == memory.UpperRoot && e.Tier <= maximum &&
                e.Leaves.Any(l => l.AssetGuid.ToString() == memory.UpperLeaf) && (memory.LowerDomain
                    ? e.Tier <= 6 && e.Domains.Overlaps(domains)
                    : e.Tier > 6 && e.Available(caster, maximum, domains)))
                .OrderBy(e => e.Tier).FirstOrDefault();
        }

        internal static BlueprintAbility Prepared(UnitEntityData caster)
        {
            var memory = Memory(caster);
            if (string.IsNullOrEmpty(memory?.UpperRoot)) return null;
            var e = PreparedEntry(caster, memory, Tier(caster), DomainsOf(caster));
            return e?.Leaves.First(l => l.AssetGuid.ToString() == memory.UpperLeaf);
        }
        internal static bool HasUpper(UnitEntityData caster) => Memory(caster)?.LowerDomain == false && Prepared(caster) != null;
        internal static void ClearPreparation(UnitEntityData caster)
        {
            var memory = Memory(caster);
            if (memory == null) return;
            memory.UpperRoot = memory.UpperLeaf = null;
            memory.LowerDomain = false;
        }

        internal static Entry ActiveSupport(UnitEntityData caster, DoctrineMemory.Preparation memory, int maximum)
        {
            if (memory == null || memory.SupportRoot == string.Empty) return null;
            Entry firstLearned = null;
            foreach (var lesson in supportLessons)
            {
                if (lesson.Tier > maximum || !caster.HasFact(lesson.Lesson)) continue;
                if (lesson.Root.AssetGuid.ToString() == memory.SupportRoot) return lesson;
                if (firstLearned == null) firstLearned = lesson;
            }
            // Old saves and new vessels start with the lowest-tier learned support.
            return firstLearned;
        }

        internal static IEnumerable<(BlueprintAbility spell, int tier, bool nativeDomain)> Payload(UnitEntityData caster)
        {
            int maximum = Tier(caster);
            var memory = Memory(caster);
            var payload = new List<(BlueprintAbility spell, int tier, bool nativeDomain)>();
            var support = ActiveSupport(caster, memory, maximum);
            foreach (var e in entries)
                if (e.Tier <= 6 && e.Tier <= maximum && (e.Fixed || e == support)) payload.Add((Resolve(e, memory), e.Tier, false));
            if (!string.IsNullOrEmpty(memory?.UpperRoot))
            {
                var extra = PreparedEntry(caster, memory, maximum, DomainsOf(caster));
                if (extra != null)
                {
                    var leaf = extra.Leaves.First(l => l.AssetGuid.ToString() == memory.UpperLeaf);
                    payload.Add((leaf, extra.Tier, memory.LowerDomain && !Delivery.SharesDomainBuff(leaf)));
                }
            }
            // Preserve the party-wide cast if the chosen domain spell duplicates a common blessing.
            return payload.GroupBy(item => Canonical(item.spell).AssetGuid)
                .Select(group => group.OrderBy(item => item.nativeDomain).ThenByDescending(item => item.tier).First()).ToArray();
        }

        internal static void AddStrings(Dictionary<string, (string ko, string en)> table)
        {
            for (int tier = 1; tier <= 9; tier++)
            {
                string key = "DoctrineTier" + tier;
                table.Add(key + ".name", ("전달 주문 " + tier + "단계", "Channel Spells, Tier " + tier));
                string ko = tier <= 6 ? "보조 주문 하나를 배웁니다. 해금된 고정 주문과 함께 전달할 보조 주문은 배운 것 중 하나만 선택합니다."
                    : "상급 후보로 배울 주문 하나를 고릅니다. 전달 전에 상급 주문 하나를 준비하면 전달 횟수를 추가로 한 번 소모합니다.";
                string en = tier <= 6 ? "Learn one supporting spell. Select one of your learned supporting spells to accompany your unlocked fixed spells."
                    : "Learn one greater spell. Preparing a greater spell for your next channel costs one additional use when you channel.";
                table.Add(key + ".desc", (ko, en));
            }
            table.Add("DoctrineLower.name", ("보조 주문과 전달 형태 선택", "Choose Support Spell and Forms"));
            table.Add("DoctrineLower.desc", ("전달할 보조 주문 하나 또는 고정 주문의 원소·형태를 고릅니다. 선택은 다음에 바꿀 때까지 유지됩니다.", "Select one learned support spell or set a fixed spell’s variant. Both choices persist until changed."));
            table.Add("DoctrineNoSupport.name", ("보조 주문 비우기", "Clear Support Spell"));
            table.Add("DoctrineNoSupport.desc", ("고정 주문만 기본 전달에 싣습니다. 추가 주문 준비는 따로 유지됩니다.", "Leave the support slot empty. Your fixed spells still channel and your extra spell stays prepared."));
            table.Add("DoctrineUpper.name", ("다음 전달의 추가 주문", "Prepare Channel Spell"));
            table.Add("DoctrineUpper.desc", ("다음 전달 한 번에 실을 주문 하나를 고릅니다. 두 도메인의 1~6단계 주문은 총 1회, 7~9단계 주문은 총 2회를 사용합니다.", "Choose one spell for your next channel. A level 1–6 domain spell costs one channel use in total. A level 7–9 spell costs two."));
            table.Add("DoctrineClear.name", ("추가 주문 준비 취소", "Clear Prepared Spell"));
            table.Add("DoctrineClear.desc", ("준비한 추가 주문을 해제합니다. 다음 일반 전달은 1회만 소모합니다.", "Clear the prepared spell. Your next ordinary channel costs one use."));
            table.Add("Doctrine.Selected", ("이미 선택한 형태입니다.", "This form is already selected."));
            table.Add("Doctrine.Aura", ("신격이 허용하는 성향 오라", "Alignment aura permitted by your deity"));
        }
    }

    public sealed class DoctrineMemory : UnitFactComponentDelegate<DoctrineMemory.Preparation>
    {
        public sealed class Preparation
        {
            // Keep the original save keys. Old preparations are always greater spells.
            [JsonProperty] public string SupportRoot; // null = first learned, empty = explicitly cleared
            [JsonProperty] public bool LowerDomain;
            [JsonProperty] public string UpperRoot;
            [JsonProperty] public string UpperLeaf;
            [JsonProperty] public Dictionary<string,string> Variants = new Dictionary<string,string>();
        }
    }

    public sealed class AuraRequirement : Prerequisite
    {
        public string Axis;
        protected override bool CheckInternal(FeatureSelectionState selection, UnitDescriptor unit, LevelUpState state) =>
            Faith.AllowsAura(unit.Unit, Axis);
        protected override string GetUITextInternal(UnitDescriptor unit) => Strings.L("Doctrine.Aura").ToString();
    }
}
