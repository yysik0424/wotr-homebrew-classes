using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace ManaShifter
{
    internal static class BeastEffects
    {
        internal const string BearGrab = "fad3b744c99d42a48196ffd4d5557d15";
        internal const string BiteGrab = "3640816d1ca94d2a9ea0722c6b465962";
        internal const string SeeInvisible = "0adecbf63b614e846bfe15c33f34507e";
        internal const string ShifterWeb = "c393f5515be54e0c9f9b557d9bafd68b";
        internal const string SpiderVenom = "56ec8788092b6314e8f3c1c502e8433f";
        internal const string WormVenom = "22b6bcaad210ddb45bb8554c365845a7";
        internal const string Demoralize = "a01c7bb06d1e47e699780215f9402e04";
        internal const string Dweomerleap = "cde8c0c172c9fa34cba7703ba4824d32";
        static readonly Dictionary<string, BlueprintAbilityResource> uses =
            new Dictionary<string, BlueprintAbilityResource>();
        internal static BlueprintBuff SpiderMajor;
        internal static BlueprintBuff WormPoison;
        internal static BlueprintAbility Leap;

        internal static bool HasSaveForm(UnitDescriptor unit)
        {
            return new[] { "Worm", "Spider" }.Any(key =>
                Forms.Learned.TryGetValue(key, out var form) && unit.HasFact(form));
        }

        static void Stat(BlueprintBuff buff, StatType stat, int amount, ModifierDescriptor descriptor)
        {
            AddComponents(buff, new AddStatBonus { Stat = stat, Value = amount, Descriptor = descriptor });
        }

        static void Grant(BlueprintBuff buff, params string[] ids)
        {
            var component = new AddFacts();
            SetField(component, "m_Facts", ids.Select(id => Ref<BlueprintUnitFactReference>(id)).ToArray());
            AddComponents(buff, component);
        }

        internal static void RegisterText()
        {
            B.Text("WormPoison", "퍼플 웜의 독", "Purple Worm Venom",
                "독침에 맞아 인내 내성에 실패하면 라운드마다 힘 피해 1d4를 받습니다. 최대 6라운드 동안 지속되며 인내 내성에 세 번 성공하면 해제됩니다.",
                "A victim that fails a Fortitude save takes 1d4 Strength damage per round for up to 6 rounds. Three successful Fortitude saves end the poison.");
            B.Text("SphinxDispel", "스핑크스의 통찰", "Sphinx's Insight",
                "적의 이로운 주문 효과 하나에 마법 해제를 시도합니다. 시전자 레벨은 쉬프터 레벨이며 휴식당 1회입니다.",
                "Attempt to dispel one beneficial spell on an enemy at your shifter caster level. Once per rest.");
            B.Text("CatLeap", "마력 도약", "Dweomerleap",
                "지난 1라운드 안에 자신에게 주문을 쓰거나 범위 주문에 자신을 포함한 적 시전자 곁으로 순간이동합니다. 신속 행동입니다.",
                "As a swift action, teleport beside an enemy whose spell targeted or affected you within the last round.");
            B.Text("BuletteLeap", "뷸렛의 도약", "Bulette Leap",
                "30피트 안의 적 곁으로 뛰어들어 착지점 10피트 안의 적마다 넘어뜨리기를 시도하고 지정한 적을 한 번 뭅니다.",
                "Leap to an enemy within 30 feet. Attempt to trip each enemy within 10 feet of the landing site and bite your chosen target once.");
            B.Text("OwlbearRoar", "올빼미곰의 포효", "Owlbear Roar",
                "30피트 안의 적마다 위협으로 사기 꺾기를 시도합니다.",
                "Attempt an Intimidate check to demoralize each enemy within 30 feet.");
            B.Text("UnicornTouch", "유니콘의 치유", "Healing Horn",
                "자신이나 인접한 아군의 생명력을 1d8 + 쉬프터 레벨(최대 +5) 회복합니다. 휴식당 3회입니다.",
                "Heal yourself or an adjacent ally for 1d8 + shifter level (maximum +5). Three times per rest.");
        }

        static BlueprintAbility Action(BlueprintBuff form, string id,
            AbilityRange range, bool friendly, UnitCommand.CommandType action,
            BeastPower power)
        {
            var ability = B.Make<BlueprintAbility>(id, a => {
                B.Name(a, id, form.Icon);
                a.Type = AbilityType.Supernatural;
                a.Range = range;
                a.ActionType = action;
                a.CanTargetSelf = friendly || range == AbilityRange.Personal;
                a.CanTargetFriends = friendly;
                a.CanTargetEnemies = !friendly && range != AbilityRange.Personal;
                if (range == AbilityRange.Custom) a.CustomRange = new Feet(30);
            });
            AddComponents(ability, new BeastAction { Power = power });
            Grant(form, ability.AssetGuid.ToString());
            return ability;
        }

        static void LimitedUses(string form, string actionKey, BlueprintAbility action, int count)
        {
            var resource = B.Make<BlueprintAbilityResource>(form + "DailyUses", r => {
                r.LocalizedName = Strings.L(actionKey + ".name");
                r.LocalizedDescription = Strings.L(actionKey + ".desc");
                SetField(r, "m_Icon", action.Icon);
                var amount = Activator.CreateInstance(FindField(typeof(BlueprintAbilityResource), "m_MaxAmount").FieldType);
                SetField(amount, "BaseValue", count);
                SetField(r, "m_MaxAmount", amount);
            });
            uses.Add(form, resource);
            var spend = new AbilityResourceLogic { Amount = 1 };
            SetField(spend, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(resource.AssetGuid.ToString()));
            SetField(spend, "m_IsSpendResource", true);
            AddComponents(action, spend);
        }

        // Grant resources on the permanently learned aspect. Leaving and re-entering a shape must not refill them.
        internal static void GrantDailyResources(BlueprintFeature feature, string key)
        {
            if (key != "Sphinx" && key != "Unicorn") return;
            var give = new AddAbilityResources { RestoreAmount = true };
            SetField(give, "m_Resource", Ref<BlueprintAbilityResourceReference>(uses[key].AssetGuid.ToString()));
            AddComponents(feature, give);
        }

        internal static void Configure(string key, BlueprintBuff minor, BlueprintBuff major)
        {
            switch (key)
            {
                case "Hydra":
                    Stat(minor, StatType.AttackOfOpportunityCount, 1, ModifierDescriptor.UntypedStackable);
                    break; // All heads, including their separate attack slots, come from the polymorph.
                case "Sphinx":
                    Stat(minor, StatType.SkillPerception, 2, ModifierDescriptor.Competence);
                    Stat(minor, StatType.SkillKnowledgeArcana, 2, ModifierDescriptor.Competence);
                    Grant(major, SeeInvisible);
                    var dispel = Action(major, "SphinxDispel",
                        AbilityRange.Medium, false, UnitCommand.CommandType.Standard, BeastPower.Dispel);
                    LimitedUses(key, "SphinxDispel", dispel, 1);
                    break;
                case "Worm":
                    AddComponents(minor, new Blindsense { Range = new Feet(10), Blindsight = true });
                    Grant(major, BiteGrab);
                    var nativePoison = Get<BlueprintBuff>(WormVenom);
                    WormPoison = B.Buff("WormPoison", nativePoison.Icon);
                    WormPoison.Stacking = nativePoison.Stacking;
                    WormPoison.FxOnStart = nativePoison.FxOnStart;
                    var poisonEffects = nativePoison.ComponentsArray.Where(c =>
                        c is Kingmaker.Designers.Mechanics.Buffs.BuffPoisonStatDamage ||
                        c is SpellDescriptorComponent);
                    // Omit the monster's Constitution-based DC calculator. Each native poison tick inherits the shifter's on-hit DC.
                    AddComponents(WormPoison, poisonEffects.Select(c => (BlueprintComponent)DreamThief.CloneKit.CopyOf(c,
                        o => o is SimpleBlueprint || o is UnityEngine.Object, 48)).ToArray());
                    AddComponents(major, new BeastOnHit { Kind = BeastHit.WormSting });
                    break;
                case "Bear":
                    AddComponents(minor, new BeastOnHit { Kind = BeastHit.BearRend });
                    Grant(major, BearGrab);
                    break;
                case "Spider":
                    SpiderMajor = major;
                    AddComponents(minor, new BeastOnHit { Kind = BeastHit.SpiderFirst });
                    AddComponents(major, new BeastOnHit { Kind = BeastHit.SpiderBite });
                    Grant(major, ShifterWeb);
                    break;
                case "Cat":
                    AddComponents(minor, new BeastSpellWard());
                    AddComponents(major, new BeastSpellTarget());
                    Leap = Action(major, "CatLeap",
                        AbilityRange.Unlimited, false, UnitCommand.CommandType.Swift, BeastPower.CatLeap);
                    AddComponents(Leap, new BeastLandingRestriction { Reactive = true });
                    break;
                case "Bulette":
                    Stat(minor, StatType.AC, 2, ModifierDescriptor.NaturalArmorEnhancement);
                    var jump = Action(major, "BuletteLeap",
                        AbilityRange.Custom, false, UnitCommand.CommandType.Standard, BeastPower.BuletteLeap);
                    AddComponents(jump, new BeastLandingRestriction());
                    AddComponents(jump, new BeastJumpDelivery());
                    break;
                case "Hodag":
                    AddComponents(minor, new BeastSpines());
                    AddComponents(major, new BeastOnHit { Kind = BeastHit.HodagCharge });
                    break;
                case "Owlbear":
                    Stat(minor, StatType.CheckIntimidate, 2, ModifierDescriptor.Competence);
                    Action(major, "OwlbearRoar",
                        AbilityRange.Personal, false, UnitCommand.CommandType.Standard, BeastPower.Roar);
                    break;
                case "Unicorn":
                    AddComponents(minor, new SavingThrowBonusAgainstDescriptor {
                        Value = 2, Bonus = 0, SpellDescriptor = SpellDescriptor.Poison, ModifierDescriptor = ModifierDescriptor.Racial });
                    var heal = Action(major, "UnicornTouch",
                        AbilityRange.Touch, true, UnitCommand.CommandType.Standard, BeastPower.Heal);
                    LimitedUses(key, "UnicornTouch", heal, 3);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown magical beast");
            }
        }
    }
}
