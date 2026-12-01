using System;
using Kingmaker.Enums.Damage;

namespace ManaShifter
{
    internal enum MutationKind
    {
        Fire, Cold, Electricity, Acid, Empower, Reach, Burn, Rime, Flare, Bolster, Pierce,
        Extend, Heighten, Intensify, Quicken, Persistent, Maximize, Crystal, Perfect
    }

    internal sealed class MutationOption
    {
        internal readonly MutationKind Kind;
        internal readonly int Level;
        internal readonly string Ko, En, KoreanDescription, EnglishDescription, IconId;
        internal MutationOption(MutationKind kind, int level, string ko, string en,
            string koreanDescription, string englishDescription, string iconId)
        {
            Kind = kind; Level = level; Ko = ko; En = en;
            KoreanDescription = koreanDescription;
            EnglishDescription = englishDescription;
            IconId = iconId;
        }
    }

    internal static class MutationCatalog
    {
        internal static readonly MutationOption[] Choices = {
            new MutationOption(MutationKind.Empower, 1, "강화 변이", "Empowering Mutation",
                "켜면 자연 무기의 피해 주사위가 한 단계 커집니다. 마나 결정체에서는 원소와 함께 쓸 수 있습니다.",
                "Activate to increase your natural weapon damage dice by one size step. In crystal form, this works alongside your element.", "a1de1e4f92195b442adb946f0e2b9d4e"),
            new MutationOption(MutationKind.Reach, 1, "거리 연장 변이", "Reaching Mutation",
                "근접 자연 무기의 사거리가 5피트 늘어납니다.", "Your melee natural weapons gain 5 feet of reach.", "46fad72f54a33dc4692d3b62eca7bb78"),
            new MutationOption(MutationKind.Burn, 3, "연소 변이", "Burning Mutation",
                "화염·산성으로 적중하면 반사 내성 실패 시 다음 라운드에 같은 원소로 1d4 피해를 줍니다. 대상마다 라운드당 한 번 시도합니다.",
                "A fire or acid hit attempts a Reflex save once per target per round. Failure deals 1d4 damage of that element next round.", "9a46dfd390f943647ab4395fc997936d"),
            new MutationOption(MutationKind.Rime, 3, "서리 변이", "Rime Mutation",
                "냉기로 적중하면 인내 내성 실패 시 1라운드 동안 얽힙니다. 대상마다 라운드당 한 번 시도합니다.",
                "A cold hit attempts a Fortitude save once per target per round. Failure entangles for 1 round.", "9af2ab69df6538f4793b2f9c3cc85603"),
            new MutationOption(MutationKind.Flare, 3, "섬광 변이", "Flaring Mutation",
                "화염·전기로 적중하면 인내 내성 실패 시 1라운드 동안 눈부심을 줍니다. 대상마다 라운드당 한 번 시도합니다.",
                "A fire or electricity hit attempts a Fortitude save once per target per round. Failure dazzles for 1 round.", "ce7dad2b25acf85429b6c9550787b2d9"),
            new MutationOption(MutationKind.Bolster, 5, "보강 변이", "Bolstering Mutation",
                "매 라운드 첫 원소 적중 시 대상의 5피트 이내 다른 적에게 원소 피해 주사위당 2점의 파편 피해를 줍니다.",
                "Your first elemental hit each round deals 2 damage per elemental die to other enemies within 5 feet of the target.", "fbf5d9ce931f47f3a0c818b3f8ef8414"),
            new MutationOption(MutationKind.Pierce, 5, "관통 변이", "Piercing Mutation",
                "자신의 변이로 주는 원소 피해가 해당 원소 저항을 5점까지 관통합니다. 원소 면역은 적용됩니다.",
                "Your mutation damage bypasses up to 5 points of energy resistance. Energy immunity still applies.", "92681f181b507b34ea87018e8f7a528a"),
            new MutationOption(MutationKind.Extend, 7, "지속시간 연장 변이", "Extending Mutation",
                "연소·서리·섬광의 지속시간이 두 배가 됩니다. 이 셋 중 하나를 알아야 합니다.",
                "Double the duration of Burning, Rime and Flaring Mutation. Requires one of those mutations.", "f180e72e4a9cbaa4da8be9bc958132ef"),
            new MutationOption(MutationKind.Heighten, 7, "고양 변이", "Heightening Mutation",
                "형상과 변이 능력의 내성 난이도가 2 증가합니다. 내성을 요구하는 형상 또는 변이가 필요합니다.",
                "Increase the save DC of your form and mutation abilities by 2. Requires a form or mutation that allows a save.", "2f5d1e705c7967546b72ad8218ccf99c"),
            new MutationOption(MutationKind.Intensify, 9, "심화 변이", "Intensifying Mutation",
                "원소 피해 주사위의 성장 한도가 3d4에서 5d4로 증가합니다.",
                "Increase the cap of your elemental damage from 3d4 to 5d4.", "2d81362af43aeac4387a3d4fced489c3"),
            new MutationOption(MutationKind.Quicken, 11, "신속 변이", "Quickening Mutation",
                "신속 행동과 마나 1점을 써서 사거리 안의 적에게 주력 자연 무기 공격 1회를 합니다.",
                "Spend a swift action and 1 mana to attack an enemy within reach once with your primary natural weapon.", "ef7ece7bb5bb66a41b256976b27f424e"),
            new MutationOption(MutationKind.Persistent, 11, "집요 변이", "Persistent Mutation",
                "형상이나 변이 효과를 막는 첫 내성에 성공한 적은 내성을 한 번 더 굴려야 합니다. 내성을 요구하는 형상 또는 변이가 필요합니다.",
                "An enemy that saves against your form or mutation ability must succeed on a second save. Requires a form or mutation that allows a save.", "cd26b9fa3f734461a0fcedc81cafaaac"),
            new MutationOption(MutationKind.Maximize, 14, "극대화 변이", "Maximizing Mutation",
                "마나 1점을 사용합니다. 다음 자연 공격 적중 시 자연 무기와 자기 원소 변이의 피해 주사위가 최댓값이 됩니다.",
                "Spend 1 mana. On your next natural weapon hit, maximize the base weapon dice and your elemental mutation dice.", "7f2b282626862e345935bbea5e66424b")
        };

        internal static readonly MutationKind[] Elements = {
            MutationKind.Fire, MutationKind.Cold, MutationKind.Electricity, MutationKind.Acid
        };
        internal static readonly MutationKind[] Riders = {
            MutationKind.Burn, MutationKind.Rime, MutationKind.Flare
        };
        internal static bool IsElement(MutationKind kind) => kind >= MutationKind.Fire && kind <= MutationKind.Acid;
        internal static bool IsRider(MutationKind kind) => kind == MutationKind.Burn || kind == MutationKind.Rime || kind == MutationKind.Flare;
        internal static bool IsSustained(MutationKind kind) => kind >= MutationKind.Empower &&
            kind <= MutationKind.Persistent && kind != MutationKind.Quicken;
        internal static int Dice(int level, bool intensified) => Math.Min(intensified ? 5 : 3, 1 + level / 5);
        internal static DamageEnergyType Energy(MutationKind kind)
        {
            switch (kind)
            {
                case MutationKind.Fire: return DamageEnergyType.Fire;
                case MutationKind.Cold: return DamageEnergyType.Cold;
                case MutationKind.Electricity: return DamageEnergyType.Electricity;
                case MutationKind.Acid: return DamageEnergyType.Acid;
                default: throw new ArgumentException("Unknown elemental mutation: " + kind);
            }
        }
        internal static bool Matches(MutationKind kind, DamageEnergyType element)
        {
            switch (kind)
            {
                case MutationKind.Burn: return element == DamageEnergyType.Fire || element == DamageEnergyType.Acid;
                case MutationKind.Rime: return element == DamageEnergyType.Cold;
                case MutationKind.Flare: return element == DamageEnergyType.Fire || element == DamageEnergyType.Electricity;
                default: return false;
            }
        }
    }
}
