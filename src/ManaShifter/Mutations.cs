using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using UnityEngine;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace ManaShifter
{
    internal static class Mutations
    {
        internal static BlueprintFeature Elemental, Crystal, Perfect;
        internal static BlueprintFeatureSelection Selection;
        internal static BlueprintAbility QuickStrike, Menu;
        internal static BlueprintAbilityResource Mana, PerfectUses;
        internal static readonly Dictionary<MutationKind, BlueprintFeature> Learned = new Dictionary<MutationKind, BlueprintFeature>();
        internal static readonly Dictionary<MutationKind, BlueprintBuff> Active = new Dictionary<MutationKind, BlueprintBuff>();
        internal static readonly Dictionary<BlueprintAbility, MutationKind> Indicators = new Dictionary<BlueprintAbility, MutationKind>();
        // Saved permanent Empower/rider buffs and opt-out markers from before timed techniques.
        internal static readonly List<BlueprintBuff> LegacyToggles = new List<BlueprintBuff>();
        internal static readonly TimeSpan TechniqueDuration = TimeSpan.FromMinutes(1);
        internal const int ManaCost = 1;
        internal static BlueprintBuff RimeEffect, FlareEffect, FireBurn, AcidBurn;

        static BlueprintBuff Buff(string key, string label, Sprite icon)
        {
            return B.Make<BlueprintBuff>(key, b => {
                B.Name(b, label, icon);
                b.FxOnStart = new PrefabLink();
                EmptyFxOnRemove(b);
            });
        }

        static void Flag(BlueprintBuff buff, string name)
        {
            var field = FindField(typeof(BlueprintBuff), "m_Flags");
            field.SetValue(buff, Enum.Parse(field.FieldType, name));
        }

        static BlueprintAbility Option(MutationOption spec)
        {
            string key = "Mutation" + spec.Kind;
            var icon = Get<BlueprintUnitFact>(spec.IconId).Icon;
            var feature = B.Feature(key, icon);
            Learned.Add(spec.Kind, feature);
            if (spec.Level > 1)
            {
                var prereq = new PrerequisiteClassLevel { Level = spec.Level };
                SetField(prereq, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Rules.Shifter));
                AddComponents(feature, prereq);
            }
            if (spec.Kind == MutationKind.Extend || spec.Kind == MutationKind.Heighten || spec.Kind == MutationKind.Persistent)
                AddComponents(feature, new MutationPrerequisite { RiderRequired = spec.Kind == MutationKind.Extend });
            bool sustained = MutationCatalog.IsSustained(spec.Kind);
            bool oldToggle = spec.Kind == MutationKind.Empower || MutationCatalog.IsRider(spec.Kind);
            if (sustained)
            {
                var legacy = Buff(key + (oldToggle ? "Buff" : "Disabled"), key, icon);
                Flag(legacy, "HiddenInUi, RemoveOnRest");
                LegacyToggles.Add(legacy);
            }
            if (sustained || spec.Kind == MutationKind.Maximize)
            {
                var buff = Buff(key + (sustained ? "Minute" : "Buff"), key, icon);
                Flag(buff, "RemoveOnRest");
                Active.Add(spec.Kind, buff);
                AddComponents(feature, new MutationTrainingEnds { Kind = spec.Kind });
            }
            // Keep the original serialized AddFacts component at the same index for save reconciliation.
            if (oldToggle || spec.Kind == MutationKind.Maximize || spec.Kind == MutationKind.Quicken)
                B.Grant(feature);
            var command = Command(spec.Kind, key, icon, spec.Kind == MutationKind.Maximize ? Mana : null);
            if (spec.Kind != MutationKind.Quicken)
                Indicators.Add(command, spec.Kind);
            return command;
        }

        static BlueprintAbility Command(MutationKind kind, string label, Sprite icon, BlueprintAbilityResource cost)
        {
            bool strike = kind == MutationKind.Quicken;
            var a = B.Make<BlueprintAbility>(label + "Action", ability => {
                B.Name(ability, label, icon);
                ability.Type = AbilityType.Supernatural;
                ability.ActionType = strike || kind == MutationKind.Maximize || kind == MutationKind.Perfect
                    ? UnitCommand.CommandType.Swift : UnitCommand.CommandType.Free;
                ability.Range = strike ? AbilityRange.Weapon : AbilityRange.Personal;
                ability.CanTargetEnemies = strike;
                ability.CanTargetSelf = !strike;
                ability.CanTargetFriends = false;
                ability.CanTargetPoint = false;
            });
            AddComponents(a, new MutationCommand { Kind = kind });
            if (strike)
            {
                QuickStrike = a;
                AddComponents(a, new MutationStrikeTarget());
            }
            if (cost != null)
            {
                var logic = new AbilityResourceLogic { Amount = 1 };
                SetField(logic, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(cost.AssetGuid.ToString()));
                SetField(logic, "m_IsSpendResource", true);
                AddComponents(a, logic);
            }
            return a;
        }

        static BlueprintAbilityResource Resource(string label, Sprite icon, bool scaled)
        {
            return B.Make<BlueprintAbilityResource>(label + "Resource", resource => {
                resource.LocalizedName = Strings.L(label + ".name");
                resource.LocalizedDescription = Strings.L(label + ".desc");
                SetField(resource, "m_Icon", icon);
                var amount = Activator.CreateInstance(FindField(typeof(BlueprintAbilityResource), "m_MaxAmount").FieldType);
                SetField(amount, "BaseValue", scaled ? 3 : 1);
                SetField(amount, "m_Class", new BlueprintCharacterClassReference[0]);
                SetField(amount, "m_Archetypes", new BlueprintArchetypeReference[0]);
                SetField(amount, "m_ClassDiv", scaled ? new[] { Ref<BlueprintCharacterClassReference>(Rules.Shifter) } : new BlueprintCharacterClassReference[0]);
                SetField(amount, "m_ArchetypesDiv", new BlueprintArchetypeReference[0]);
                if (scaled)
                {
                    SetField(amount, "IncreasedByLevelStartPlusDivStep", true);
                    SetField(amount, "StartingLevel", 0);
                    SetField(amount, "LevelStep", 2);
                    SetField(amount, "PerStepIncrease", 1);
                    SetField(amount, "IncreasedByStat", true);
                    SetField(amount, "ResourceBonusStat", StatType.Wisdom);
                }
                SetField(resource, "m_Min", 1);
                SetField(resource, "m_MaxAmount", amount);
            });
        }

        static void GivePool(BlueprintFeature feature, BlueprintAbilityResource resource)
        {
            var grant = new AddAbilityResources { RestoreAmount = true };
            SetField(grant, "m_Resource", Ref<BlueprintAbilityResourceReference>(resource.AssetGuid.ToString()));
            AddComponents(feature, grant);
        }

        static void ElementText(MutationKind kind, string ko, string en)
        {
            B.Text("Mutation" + kind, "원소 변이 · " + ko, "Elemental Mutation · " + en,
                "자연 공격 적중 시 " + ko + " 피해를 추가합니다. 다시 사용하면 해제합니다.",
                "Add " + en.ToLowerInvariant() + " damage to natural weapon hits. Activate again to turn it off.");
            B.Text("Active" + kind, "활성 원소 · " + ko, "Active Element · " + en,
                "현재 자연 공격에 " + ko + " 피해를 더합니다. 같은 원소 변이를 다시 누르면 꺼집니다.",
                "Your natural attacks currently deal additional " + en.ToLowerInvariant() + " damage. Use the same elemental mutation again to turn it off.");
        }

        static BlueprintAbility Element(MutationKind kind, string iconId)
        {
            string key = "Mutation" + kind;
            var icon = Get<BlueprintAbility>(iconId).Icon;
            var buff = Buff(key + "Buff", "Active" + kind, icon);
            var command = Command(kind, key, icon, null);
            Active.Add(kind, buff);
            Indicators.Add(command, kind);
            return command;
        }

        internal static void RegisterText()
        {
            foreach (var spec in MutationCatalog.Choices)
            {
                bool sustained = MutationCatalog.IsSustained(spec.Kind);
                B.Text("Mutation" + spec.Kind, spec.Ko, spec.En,
                    (sustained ? "마나 1점을 써서 1분 동안 켭니다. 일찍 끄는 것은 무료입니다. " : "") + spec.KoreanDescription,
                    (sustained ? "Spend 1 mana to activate for 1 minute. Switching off early is free. " : "") + spec.EnglishDescription);
            }
            ElementText(MutationKind.Fire, "화염", "Fire");
            ElementText(MutationKind.Cold, "냉기", "Cold");
            ElementText(MutationKind.Electricity, "전기", "Electricity");
            ElementText(MutationKind.Acid, "산성", "Acid");
            B.Text("Elemental", "원소 변이", "Elemental Mutation",
                "화염·냉기·전기·산성 중 하나를 켭니다. 자연 공격 적중마다 1d4 원소 피해를 주며, 쉬프터 5레벨마다 1d4씩 증가합니다. 기본 한도는 3d4, 심화 한도는 5d4입니다.",
                "Choose fire, cold, electricity or acid. Your natural weapon hits deal +1d4 of that element, plus 1d4 per five shifter levels, up to 3d4 (5d4 with Intensify).");
            B.AddText("ToggleOn", "켜짐", "On");
            B.AddText("ToggleOff", "꺼짐", "Off");
            B.Text("MutationMenu", "메타매직 변이", "Metamorphic Techniques",
                "원소 선택과 전환은 무료입니다. 배운 지속형 변이는 각각 마나 1점으로 1분 동안 켜며, 다시 누르면 무료로 끕니다. 신속과 극대화는 각각 신속 행동과 마나 1점을 씁니다.",
                "Choose or switch elements for free. Each sustained technique costs 1 mana for 1 minute. Select it again to end it for free. Quickening and Maximizing each cost a swift action and 1 mana.");
            B.Text("MutationTraining", "메타매직 변이", "Metamorphic Technique", "새로운 메타매직 변이 하나를 배웁니다.", "Learn one new metamorphic technique.");
            B.Text("MutationMana", "마나", "Mana", "휴식마다 3 + 쉬프터 레벨 절반 + 지혜 수정치만큼 회복합니다(최소 1점).",
                "Fully restored on rest. Capacity is 3 + half your shifter level + your Wisdom modifier (minimum 1).");
            B.Text("Crystal", "마나 결정체", "Mana Crystal", "몸을 결정화합니다. 배운 강화 변이와 선택한 원소를 함께 켤 수 있습니다.",
                "Crystallize your body. You can sustain your learned Empowering Mutation together with one element.");
            B.Text("Perfect", "완전 결정화", "Perfect Crystallization", "결정체에서 휴식당 한 번, 신속 행동으로 1라운드간 자연 무기와 자신의 원소 변이 피해 주사위를 극대화합니다.",
                "Once per rest in crystal form, maximize your base natural weapon and elemental mutation dice for 1 round as a swift action.");
        }

        internal static void Build()
        {
            var baseIcon = Get<BlueprintFeatureSelection>("121829d239124685b430f5263031bf83").Icon;
            var crystalIcon = Get<BlueprintAbility>("89778dc261fe6094bb2445cb389842d2").Icon;
            Elemental = B.Feature("Elemental", baseIcon);
            Mana = Resource("MutationMana", baseIcon, true);
            GivePool(Elemental, Mana);
            AddComponents(Elemental, new MutationCombat());
            Menu = B.Make<BlueprintAbility>("MutationMenu", ability => {
                B.Name(ability, "MutationMenu", baseIcon);
                ability.Type = AbilityType.Supernatural;
                ability.ActionType = UnitCommand.CommandType.Free;
                ability.Range = AbilityRange.Personal;
                ability.CanTargetSelf = true;
            });
            var elements = new[] {
                Element(MutationKind.Fire, "4783c3709a74a794dbe7c8e7e0b1b038"),
                Element(MutationKind.Cold, "9af2ab69df6538f4793b2f9c3cc85603"),
                Element(MutationKind.Electricity, "d2cff9243a7ee804cb6d5be47af30c73"),
                Element(MutationKind.Acid, "0c852a2405dd9f14a8bbcfaf245ff823")
            };
            var children = elements.Concat(MutationCatalog.Choices.Select(Option)).ToArray();
            var parent = Ref<BlueprintAbilityReference>(Menu.AssetGuid.ToString());
            foreach (var child in children) SetField(child, "m_Parent", parent);
            var variants = new AbilityVariants();
            SetField(variants, "m_Variants", children.Select(a => Ref<BlueprintAbilityReference>(a.AssetGuid.ToString())).ToArray());
            AddComponents(Menu, variants);
            // The earlier version granted one action per AddFacts (indices 2 through 5).
            // Reuse all four components so the native save upgrade withdraws those four grants.
            B.Grant(Elemental, Menu);
            for (int i = 1; i < elements.Length; i++) B.Grant(Elemental);
            Selection = B.Selection("MutationTraining", baseIcon, MutationCatalog.Choices.Select(s => Learned[s.Kind]).ToArray());
            RimeEffect = Buff("RimeStatus", "MutationRime", Learned[MutationKind.Rime].Icon);
            Flag(RimeEffect, "Harmful");
            AddComponents(RimeEffect, new BuffStatusCondition { Condition = UnitCondition.Entangled });
            FlareEffect = Buff("FlareStatus", "MutationFlare", Learned[MutationKind.Flare].Icon);
            Flag(FlareEffect, "Harmful");
            AddComponents(FlareEffect, new BuffStatusCondition { Condition = UnitCondition.Dazzled });
            FireBurn = BurningStatus("FireAfterburn", false);
            AcidBurn = BurningStatus("AcidAfterburn", true);
            Crystal = B.Feature("Crystal", crystalIcon);
            var appearance = Buff("CrystalBody", "Crystal", crystalIcon);
            var native = Get<BlueprintBuff>(CrystalVisualSource);
            if (native.FxOnStart?.AssetId != CrystalFx)
                throw new InvalidOperationException("Crystallized visual has changed: " + native.name);
            appearance.FxOnStart = new PrefabLink { AssetId = CrystalFx };
            AddComponents(appearance, new MutationCrystalEnd());
            Active.Add(MutationKind.Crystal, appearance);
            AddComponents(Crystal, new MutationTrainingEnds { Kind = MutationKind.Crystal });
            B.Grant(Crystal, Command(MutationKind.Crystal, "Crystal", crystalIcon, null));
            Perfect = B.Feature("Perfect", crystalIcon);
            PerfectUses = Resource("Perfect", crystalIcon, false);
            GivePool(Perfect, PerfectUses);
            Active.Add(MutationKind.Perfect, Buff("PerfectBody", "Perfect", crystalIcon));
            AddComponents(Perfect, new MutationTrainingEnds { Kind = MutationKind.Perfect });
            B.Grant(Perfect, Command(MutationKind.Perfect, "Perfect", crystalIcon, PerfectUses));
        }

        internal const string CrystalFx = "892e441aa8cad7b43889074361aeae64";
        internal const string CrystalVisualSource = "2712624db05f4a244bdec8a09e60cca8";

        static BlueprintBuff BurningStatus(string key, bool acid)
        {
            var buff = Buff(key, "MutationBurn", Learned[MutationKind.Burn].Icon);
            Flag(buff, "Harmful");
            buff.Stacking = StackingType.Stack;
            AddComponents(buff, new MutationAfterburn { Acid = acid });
            return buff;
        }

        internal static bool Has(UnitEntityData caster, MutationKind kind)
            => Learned.TryGetValue(kind, out var feat) && caster.Descriptor.HasFact(feat);
        internal static bool On(UnitEntityData caster, MutationKind kind)
            => Active.TryGetValue(kind, out var buff) && caster.Buffs.HasFact(buff);
        internal static int Level(UnitEntityData caster) => caster.Progression.GetClassLevel(B.Shifter);
        internal static int DC(UnitEntityData caster) => 10 + Level(caster) / 2 + caster.Stats.Wisdom.Bonus + (On(caster, MutationKind.Heighten) ? 2 : 0);
        internal static int Rounds(UnitEntityData caster, int rounds) => On(caster, MutationKind.Extend) ? rounds * 2 : rounds;
        internal static bool Save(UnitEntityData caster, UnitEntityData target, SavingThrowType type, MechanicsContext source = null)
        {
            int dc = DC(caster);
            bool Passed()
            {
                var roll = new RuleSavingThrow(target, type, dc);
                if (source == null) return Rulebook.Trigger(roll).Success;
                roll.Reason = source;
                return source.TriggerRule(roll).Success;
            }
            return Passed() && (!On(caster, MutationKind.Persistent) || Passed());
        }
    }

    public sealed class MutationPrerequisite : Prerequisite
    {
        public bool RiderRequired;
        protected override bool CheckInternal(FeatureSelectionState selection, UnitDescriptor unit, LevelUpState state)
        {
            if (MutationCatalog.Riders.Any(kind => Mutations.Has(unit.Unit, kind))) return true;
            return !RiderRequired && BeastEffects.HasSaveForm(unit);
        }
        protected override string GetUITextInternal(UnitDescriptor unit)
            => Strings.L(RiderRequired ? "MutationExtend.desc" : "MutationHeighten.desc").ToString();
    }
}
