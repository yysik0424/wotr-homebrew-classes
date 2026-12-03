using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Components;
using UnityEngine;
using static WotrClassMod.Common.BlueprintUtil;

namespace ManaShifter
{
    internal static partial class Forms
    {
        internal static BlueprintFeatureSelection Selection;
        internal static BlueprintFeature MinorPool, MajorUnlock, CombineTwo, CombineThree, CombineFive;
        internal static readonly Dictionary<string, BlueprintFeature> Learned = new Dictionary<string, BlueprintFeature>();
        internal static readonly List<BlueprintFeature> MajorGrants = new List<BlueprintFeature>();
        internal static readonly Dictionary<string, BlueprintBuff> MajorBuffs = new Dictionary<string, BlueprintBuff>();
        internal static readonly Dictionary<string, BlueprintBuff> MinorBuffs = new Dictionary<string, BlueprintBuff>();

        const string AspectResource = "1b096f343ea54ae0a4e3b6cf404bf62d";
        const string MajorResource = "2210cea8cc94431a911dc5d4b6d72cbd";
        const string BearMinor = "a237792fc2644a4ebc6eefa2d325f181";
        const string StandardMinorSelector = "e66b1350f66949d997e31a57ce638fee";
        const string StandardComboSelector = "7a3c865b2be24da589d27b71a3189172";
        const string StandardCombo = "8646ef1b70d84a12b15969fbd46e5502";

        internal static void RegisterText()
        {
            B.Text("ChooseBeast", "마법 야수 형상", "Magical Beast Aspect", "마법 야수 하나를 배웁니다. 부분 변신은 즉시, 완전 변신은 쉬프터 10레벨부터 사용할 수 있습니다.",
                "Learn a magical beast's minor form immediately and its major form from shifter level 10.");
            B.Text("MinorPool", "부분 변신", "Minor Form",
                "신속 행동으로 부분 변신을 켜고 자유 행동으로 끕니다. 하루 총 3 + 쉬프터 레벨 분 동안, 1분 단위로 사용합니다.",
                "Activate a minor form as a swift action and end it freely. You can use it for 3 + shifter level minutes per day, in one-minute increments.");
            B.Text("MajorShape", "마법 야수 완전 변신", "Magical Beast Major Form",
                "배운 야수로 1시간 변신합니다. 표준 행동. 하루에 쉬프터 레벨 + 지혜 수정치만큼 사용합니다.", "Take a learned beast's shape for 1 hour as a standard action. Uses per day equal shifter level + Wisdom modifier.");
            B.Text("CombineTwo", "이중 야수 형상", "Twin Beast Aspect", "부분 변신 두 종을 함께 사용합니다.", "Combine two learned minor forms.");
            B.Text("CombineThree", "삼중 야수 형상", "Triple Beast Aspect", "부분 변신 세 종을 함께 사용합니다.", "Combine three learned minor forms.");
            B.Text("CombineFive", "궁극의 야수 형상", "Final Beast Aspect", "부분 변신 다섯 종을 함께 사용합니다. 부분·완전 변신을 자유롭게 사용합니다.",
                "Combine five learned minor forms. Major and minor forms may be used at will.");
            B.Text("CombinedMinor", "마법 야수 형상 결합", "Combine Beast Aspects",
                "펼침 메뉴에서 배운 야수를 고르고 이 능력을 켭니다. 조합 전체가 부분 변신 시간을 공유합니다.",
                "Choose learned beasts in the expanded menu, then activate. The entire combination shares one minor-form duration.");
            foreach (var spec in Roster)
            {
                B.Text(spec.Key + "Aspect", spec.Ko, spec.En,
                    "부분 변신 효과\n" + spec.MinorKo + "\n완전 변신 효과\n" + spec.MajorKo,
                    "Minor form\n" + spec.MinorEn + "\nMajor form\n" + spec.MajorEn);
                B.Text(spec.Key + "Minor", spec.Ko + " 부분 변신", spec.En + " Minor Form",
                    spec.MinorKo + " 성장 보너스는 쉬프터 1·8·15레벨에 +2/+4/+6입니다.", spec.MinorEn + " The scaling bonus is +2/+4/+6 at shifter levels 1/8/15.");
                B.Text(spec.Key + "MinorChoice", spec.Ko, spec.En, spec.MinorKo, spec.MinorEn);
                B.Text(spec.Key + "Major", spec.Ko + " 완전 변신", spec.En + " Major Form", spec.MajorKo, spec.MajorEn);
            }
        }

        internal static void Build()
        {
            var icon = Get<BlueprintFeatureSelection>("121829d239124685b430f5263031bf83").Icon;
            MinorPool = B.Feature("MinorPool", icon);
            AddComponents(MinorPool, Resource(AspectResource), new LegacyMajorForms());
            MajorUnlock = B.Feature("MajorShape", icon);
            AddComponents(MajorUnlock, Resource(MajorResource));
            CombineTwo = B.Feature("CombineTwo", icon);
            CombineThree = B.Feature("CombineThree", icon);
            CombineFive = B.Feature("CombineFive", icon);

            var choices = new List<BlueprintFeature>();
            var comboSelectors = new List<BlueprintActivatableAbility>();
            foreach (var spec in Roster)
            {
                var unit = Get<BlueprintUnit>(spec.Unit);
                var source = Get<BlueprintBuff>(spec.Donor);
                // PortraitSafe returns a humanoid placeholder for monsters without a portrait.
                // In that case the corresponding wild-shape icon and portrait are better fits.
                var portraitRef = (BlueprintPortraitReference)FindField(typeof(BlueprintUnit), "m_Portrait").GetValue(unit);
                var portrait = portraitRef == null || portraitRef.IsEmpty() ? null : portraitRef.Get();
                var beastIcon = portrait != null && portrait.Data != null ? portrait.Data.SmallPortrait : null;
                if (beastIcon == null) beastIcon = source.Icon;
                var feature = B.Feature(spec.Key + "Aspect", beastIcon);
                Learned.Add(spec.Key, feature);
                var unavailable = new PrerequisiteNoFeature();
                SetField(unavailable, "m_Feature", Reference<BlueprintFeatureReference>(feature));
                AddComponents(feature, unavailable);
                choices.Add(feature);

                string minorKey = spec.Key + "Minor";
                var minor = B.Buff(minorKey, beastIcon);
                MinorBuffs.Add(spec.Key, minor);
                ApplyMinorStat(spec, minor);
                var minorToggle = Toggle(minorKey + "Toggle", minorKey, beastIcon, minor, false);
                AddComponents(minorToggle, MinuteCost(), ActivationFx(minorToggle, StandardMinorSelector));
                B.Grant(feature, minorToggle);
                comboSelectors.Add(MakeComboSelector(minorKey, beastIcon, minorToggle));

                string majorKey = spec.Key + "Major";
                var major = MakeMajorBuff(spec, unit, portrait, majorKey, beastIcon);
                MajorBuffs.Add(spec.Key, major);
                var formAbility = MakeMajorAbility(majorKey, beastIcon, major);
                var grant = B.Make<BlueprintFeature>(majorKey + "Grant", f =>
                {
                    B.Name(f, majorKey, beastIcon);
                    f.IsClassFeature = true;
                    f.Ranks = 1;
                    f.HideInUI = true;
                });
                B.Grant(grant, formAbility);
                MajorGrants.Add(grant);
                var majorGrant = new AddFeatureOnClassLevel { Level = Rules.MajorFormLevel };
                SetField(majorGrant, "m_Class", Ref<BlueprintCharacterClassReference>(Rules.Shifter));
                SetField(majorGrant, "m_Feature", Reference<BlueprintFeatureReference>(grant));
                AddComponents(feature, majorGrant);
                BeastEffects.Configure(spec.Key, minor, major);
                BeastEffects.GrantDailyResources(feature, spec.Key);
            }
            Selection = B.Selection("ChooseBeast", icon, choices.ToArray());
            BuildCombinedAbility(icon, comboSelectors);
        }

        static T Reference<T>(SimpleBlueprint bp) where T : BlueprintReferenceBase, new() => Ref<T>(bp.AssetGuid.ToString());

        static AddAbilityResources Resource(string guid)
        {
            var r = new AddAbilityResources { RestoreAmount = true, RestoreOnLevelUp = false };
            SetField(r, "m_Resource", Ref<BlueprintAbilityResourceReference>(guid));
            return r;
        }

        static void ApplyMinorStat(FormSpec spec, BlueprintBuff buff)
        {
            if (spec.Key == "Worm")
            {
                AddComponents(buff, new ManaWormDamage());
                return;
            }
            var source = Get<BlueprintBuff>(BearMinor);
            var rank = CopyComponent(source.ComponentsArray.OfType<ContextRankConfig>().Single());
            var stat = CopyComponent(source.ComponentsArray.OfType<AddContextStatBonus>().Single());
            stat.Stat = spec.Stat;
            stat.Descriptor = spec.Descriptor;
            AddComponents(buff, rank, stat);
        }

        static BlueprintActivatableAbility Toggle(string key, string display, Sprite icon, BlueprintBuff buff, bool isSelector)
        {
            var template = Get<BlueprintActivatableAbility>(isSelector ? StandardComboSelector : StandardMinorSelector);
            return B.Make<BlueprintActivatableAbility>(key, a =>
            {
                B.Name(a, display, icon);
                SetField(a, "m_Buff", Reference<BlueprintBuffReference>(buff));
                a.Group = template.Group;
                a.WeightInGroup = 1;
                a.DeactivateImmediately = template.DeactivateImmediately;
                a.ActivationType = template.ActivationType;
                SetField(a, "m_ActivateWithUnitCommand", UnitCommand.CommandType.Swift);
                a.HiddenInUI = template.HiddenInUI;
                a.ActionBarAutoFillIgnored = template.ActionBarAutoFillIgnored;
            });
        }

        static ActivatableAbilityResourceLogic MinuteCost()
        {
            var resource = CopyComponent(Get<BlueprintActivatableAbility>(StandardMinorSelector).ComponentsArray.OfType<ActivatableAbilityResourceLogic>().Single());
            SetField(resource, "m_FreeBlueprint", Reference<BlueprintUnitFactReference>(CombineFive));
            return resource;
        }

        static AddTriggerOnActivationChanged ActivationFx(BlueprintActivatableAbility owner, string template)
        {
            var trigger = CopyComponent(Get<BlueprintActivatableAbility>(template).ComponentsArray.OfType<AddTriggerOnActivationChanged>().Single());
            var actions = (ActionList)FindField(typeof(AddTriggerOnActivationChanged), "m_ActionList").GetValue(trigger);
            BindTree(owner, actions);
            return trigger;
        }

        static BlueprintActivatableAbility MakeComboSelector(string key, Sprite icon, BlueprintActivatableAbility source)
        {
            var marker = B.Buff(key + "Choice", icon);
            var link = new ActivatableAbilitySetItem();
            SetField(link, "m_SetId", ActivatableAbilitySetId.ChimeraShifter);
            SetField(link, "m_ActivatableAbility", Reference<BlueprintActivatableAbilityReference>(source));
            var flags = FindField(typeof(BlueprintBuff), "m_Flags").GetValue(Get<BlueprintActivatableAbility>(StandardComboSelector).Buff);
            SetField(marker, "m_Flags", flags);
            AddComponents(marker, link);
            return Toggle(key + "ChoiceToggle", key, icon, marker, true);
        }

        static void BuildCombinedAbility(Sprite icon, List<BlueprintActivatableAbility> selectors)
        {
            var rootBuff = B.Buff("CombinedMinor", icon);
            var setSwitch = new ActivatableAbilitySetSwitch();
            SetField(setSwitch, "m_SetId", ActivatableAbilitySetId.ChimeraShifter);
            AddComponents(rootBuff, setSwitch);
            var ability = Toggle("CombinedMinorAction", "CombinedMinor", icon, rootBuff, false);
            var set = new ActivatableAbilitySet();
            SetField(set, "m_SetId", ActivatableAbilitySetId.ChimeraShifter);
            SetField(set, "m_SubordinateAbilities", selectors.Select(Reference<BlueprintActivatableAbilityReference>).ToArray());
            var grants = new AddFacts();
            SetField(grants, "m_Facts", selectors.Select(Reference<BlueprintUnitFactReference>).ToArray());
            AddComponents(ability, set, MinuteCost(), grants, ActivationFx(ability, StandardCombo));
            B.Grant(CombineTwo, ability);
            foreach (var tier in new[] { CombineTwo, CombineThree, CombineFive, CombineFive })
                AddComponents(tier, new IncreaseActivatableAbilityGroupSize { Group = ActivatableAbilityGroup.ShifterChimeraAspect });
        }
    }

    public class ManaWormDamage : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleCalculateWeaponStats>
    {
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt.Weapon == null || !evt.Weapon.Blueprint.IsNatural) return;
            int level = Owner.Progression.GetClassLevel(B.Shifter);
            evt.AddDamageModifier(level >= 15 ? 6 : level >= 8 ? 4 : 2, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
    }

    public sealed class LegacyMajorForms : UnitFactComponentDelegate, IAreaHandler, IGlobalSubscriber
    {
        public void OnAreaBeginUnloading() { }

        public void OnAreaDidLoad()
        {
            if (Owner.Progression.GetClassLevel(B.Shifter) >= Rules.MajorFormLevel) return;
            foreach (var shape in Forms.MajorBuffs.Values)
                Owner.Buffs.GetBuff(shape)?.Remove();
            foreach (var grant in Forms.MajorGrants)
                if (Owner.GetFact(grant) is Feature fact) Owner.RemoveFact(fact);
            if (Owner.GetFact(Forms.MajorUnlock) is Feature unlock) Owner.RemoveFact(unlock);
        }
    }
}
