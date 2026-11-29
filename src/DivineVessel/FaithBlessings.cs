using System;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Utility;
using static WotrClassMod.Common.BlueprintUtil;

namespace DivineVessel
{
    internal static class FaithBlessings
    {
        internal static readonly Dictionary<Alignment,BlueprintBuff> Boons = new Dictionary<Alignment,BlueprintBuff>();
        internal static BlueprintBuff Holy, Spent;

        static readonly (Alignment alignment, string ko, string en, string koEffect, string enEffect)[] descriptions = {
            (Alignment.LawfulGood,"수호","Guard","+2 방어도","+2 AC"),
            (Alignment.NeutralGood,"자비","Mercy","시전자의 매력 수정치만큼 임시 생명력(최소 1)","temporary hit points equal to the channeler’s Charisma modifier (minimum 1)"),
            (Alignment.ChaoticGood,"해방","Freedom","이동 속도에 +10피트 강화 보너스","a +10-foot enhancement bonus to movement speed"),
            (Alignment.LawfulNeutral,"굳건함","Steadfastness","전투 책략 방어에 +2","+2 CMD"),
            (Alignment.TrueNeutral,"균형","Balance","모든 내성에 +1","+1 on all saving throws"),
            (Alignment.ChaoticNeutral,"기민함","Agility","반사 내성에 +2","+2 on Reflex saves"),
            (Alignment.LawfulEvil,"징벌","Punishment","무기나 자연 무기 적중마다 부정 에너지 피해 1d6 추가","an extra 1d6 negative energy damage on every weapon or natural weapon hit"),
            (Alignment.NeutralEvil,"인내","Endurance","산성·냉기·전기·화염·음파 저항 5","resistance 5 to acid, cold, electricity, fire and sonic damage"),
            (Alignment.ChaoticEvil,"파괴","Destruction","무기나 자연 무기의 물리 피해가 적의 피해 감소를 최대 5점 무시","the ability to ignore up to 5 points of physical damage reduction on weapon and natural weapon hits")
        };

        internal static void AddStrings(Dictionary<string,(string ko,string en)> table)
        {
            foreach (var row in descriptions)
            {
                var key = "Faith" + row.alignment;
                table.Add(key + ".name", ("신격의 은총 · " + row.ko, "Deity’s Boon — " + row.en));
                table.Add(key + ".desc", ("에너지 전달 후 1라운드 동안 다음 효과를 얻습니다. " + row.koEffect + ".", "For one round after channeling, gain " + row.enEffect + "."));
            }
            table.Add("FaithSpent.name", ("신성 일격 소모", "Hallowed Strike Expended"));
            table.Add("FaithSpent.desc", ("이번 라운드의 신성 일격을 사용했습니다.", "You have used your hallowed strike this round."));
        }

        static BlueprintBuff Buff(string key)
        {
            return Blueprints.Make<BlueprintBuff>(key + "Buff", b => {
                Blueprints.Name(b,key,Blueprints.Training.Icon);
                b.FxOnStart = new PrefabLink();
                b.FxOnRemove = new PrefabLink();
                b.Stacking = StackingType.Replace;
            });
        }

        static AddStatBonus Stat(StatType stat,int amount,ModifierDescriptor descriptor = ModifierDescriptor.UntypedStackable)
            => new AddStatBonus { Stat = stat, Value = amount, Descriptor = descriptor };

        internal static void Build()
        {
            foreach (var row in descriptions) Boons[row.alignment] = Buff("Faith" + row.alignment);
            AddComponents(Boons[Alignment.LawfulGood], Stat(StatType.AC,2));
            var rank = new ContextRankConfig();
            SetField(rank,"m_BaseValueType",ContextRankBaseValueType.StatBonus);
            SetField(rank,"m_Stat",StatType.Charisma);
            SetField(rank,"m_UseMin",true);
            SetField(rank,"m_Min",1);
            AddComponents(Boons[Alignment.NeutralGood], rank, new TemporaryHitPointsFromAbilityValue {
                Value = new ContextValue { ValueType = ContextValueType.Rank }, Descriptor = ModifierDescriptor.UntypedStackable
            });
            AddComponents(Boons[Alignment.ChaoticGood], Stat(StatType.Speed,10,ModifierDescriptor.Enhancement));
            AddComponents(Boons[Alignment.LawfulNeutral], Stat(StatType.AdditionalCMD,2));
            AddComponents(Boons[Alignment.TrueNeutral], Stat(StatType.SaveFortitude,1), Stat(StatType.SaveReflex,1), Stat(StatType.SaveWill,1));
            AddComponents(Boons[Alignment.ChaoticNeutral], Stat(StatType.SaveReflex,2));
            AddComponents(Boons[Alignment.LawfulEvil], new VesselStrike { Negative = true });
            foreach (var energy in new[]{ DamageEnergyType.Acid,DamageEnergyType.Cold,DamageEnergyType.Electricity,DamageEnergyType.Fire,DamageEnergyType.Sonic })
                AddComponents(Boons[Alignment.NeutralEvil],new AddDamageResistanceEnergy { Type = energy, Value = 5 });
            AddComponents(Boons[Alignment.ChaoticEvil],new VesselStrike { Bypass = true });
            Holy = Buff("Hallowed");
            AddComponents(Holy,new VesselStrike());
            Spent = Buff("FaithSpent");
            var flags = HarmonyLib.AccessTools.Field(typeof(BlueprintBuff),"m_Flags");
            SetField(Spent, "m_Flags", Enum.Parse(flags.FieldType, "HiddenInUi"));
            AddComponents(Spent,new ResetVesselStrike());
        }

        internal static int HolyDice(int level) => level >= 18 ? 3 : level >= 10 ? 2 : level >= 2 ? 1 : 0;

        internal static void Apply(UnitEntityData caster,UnitEntityData[] allies,Alignment deity,MechanicsContext context)
        {
            int dice = HolyDice(caster.Progression.GetClassLevel(Blueprints.Cleric));
            foreach (var ally in allies)
            {
                // An immediate second channel cannot refill temporary HP or reset the one-round window.
                var boon = Boons[deity];
                if (ally.Buffs.GetBuff(boon)?.Context?.MaybeCaster != caster)
                    ally.Buffs.AddBuff(boon,context,new Rounds(1).Seconds);
                if (dice == 0) continue;
                var previous = ally.Buffs.GetBuff(Holy)?.Context?.MaybeCaster;
                if (previous == null || HolyDice(previous.Progression.GetClassLevel(Blueprints.Cleric)) < dice)
                    ally.Buffs.AddBuff(Holy,context,new Rounds(1).Seconds);
            }
        }
    }

    public sealed class VesselStrike : UnitBuffComponentDelegate, IInitiatorRulebookHandler<RulePrepareDamage>
    {
        public bool Negative, Bypass;

        public void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            var hit = evt.ParentRule?.AttackRoll;
            var weapon = evt.DamageBundle.Weapon;
            if (hit == null || !hit.IsHit || hit.IsFake || weapon == null || hit.Weapon != weapon ||
                weapon.Blueprint.Category == WeaponCategory.Ray || weapon.Blueprint.Category == WeaponCategory.Touch ||
                evt.DamageBundle.WeaponDamage == null) return;
            if (Bypass)
            {
                if (evt.DamageBundle.WeaponDamage is PhysicalDamage physical)
                    physical.ReductionPenalty.Add(new Modifier(5, Fact, ModifierDescriptor.UntypedStackable));
                return;
            }
            int dice = 1;
            if (!Negative)
            {
                if (Owner.HasFact(FaithBlessings.Spent)) return;
                var caster = Context?.MaybeCaster;
                dice = caster == null ? 0 : FaithBlessings.HolyDice(caster.Progression.GetClassLevel(Blueprints.Cleric));
                if (dice == 0) return;
                Owner.Buffs.AddBuff(FaithBlessings.Spent,Context,new Rounds(1).Seconds);
            }
            evt.Add(new EnergyDamage(new DiceFormula(dice,DiceType.D6),Negative ? DamageEnergyType.NegativeEnergy : DamageEnergyType.Divine)
                    { SourceFact = Fact, CriticalModifier = 1 });
        }
        public void OnEventDidTrigger(RulePrepareDamage evt) { }
    }

    public sealed class ResetVesselStrike : UnitBuffComponentDelegate, IUnitNewCombatRoundHandler
    {
        public void HandleNewCombatRound(UnitEntityData unit) { if (unit == Owner) Buff.Remove(); }
    }
}
