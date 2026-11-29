using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;

namespace ManaShifter
{
    internal static partial class Forms
    {
        sealed class FormSpec
        {
            internal readonly string Key, Ko, En, Unit, Donor, MinorKo, MinorEn, MajorKo, MajorEn;
            internal readonly StatType Stat;
            internal readonly ModifierDescriptor Descriptor;
            internal FormSpec(string key, string ko, string en, string unit, string donor, StatType stat, ModifierDescriptor descriptor,
                string minorKo, string minorEn, string majorKo, string majorEn)
            {
                Key = key; Ko = ko; En = en; Unit = unit; Donor = donor;
                Stat = stat; Descriptor = descriptor;
                MinorKo = minorKo; MinorEn = minorEn; MajorKo = majorKo; MajorEn = majorEn;
            }
        }

        // Source: installed Units/Monsters and the Areshkagal quest sphinx. The donor is a base
        // shifter buff used for its transformation transition and selectable aspect icon.
        static readonly FormSpec[] Roster =
        {
            new FormSpec("Hydra", "히드라", "Hydra", "00a10a2129fc7de45889a7f10e06ea92", "0b15a8dce67746e1979dfc597f13827f",
                StatType.Initiative, ModifierDescriptor.UntypedStackable, "우선권 보너스와 라운드당 추가 기회공격 1회를 얻습니다.",
                "Gain an initiative bonus and one additional attack of opportunity per round.", "다섯 머리로 뭅니다. 각 물기에 현재의 원소 변이를 적용합니다.",
                "Bite with five heads. Each bite carries the active elemental mutation."),
            new FormSpec("Sphinx", "아레슈카갈의 스핑크스", "Areshkagal's Sphinx", "4bab54283a7316542945097f7309c990", "7a5da4b80a494bf2b96fa7756d3f89cc",
                StatType.Intelligence, ModifierDescriptor.Inherent, "지능이 오르고 지각과 지식(비전)에 +2를 받습니다.",
                "Gain Intelligence and +2 to Perception and Knowledge (Arcana).", "투명을 간파하고 휴식당 1회 적의 이로운 주문 하나에 해제를 시도합니다.",
                "See invisibility and attempt to dispel one beneficial spell from an enemy once per rest."),
            new FormSpec("Worm", "퍼플 웜", "Purple Worm", "6f01354cb3a0c8f459c35668cf888643", "7e90cc7393624b13b6d319774bf6d812",
                StatType.AdditionalDamage, ModifierDescriptor.UntypedStackable, "자연 공격 피해가 증가하고 10피트 안의 적을 진동으로 감지합니다.",
                "Gain natural attack damage and detect nearby foes through tremors within 10 feet.", "거대한 입으로 물어 붙잡고 꼬리 독침으로 공격합니다.",
                "Seize prey with a bite and strike with a venomous tail."),
            new FormSpec("Bear", "윈터선의 마수 곰", "Wintersun Beast Bear", "cca3387e88317974da2c37693cd7591a", "68ca4094f4e7488c8e869af833e153f1",
                StatType.Constitution, ModifierDescriptor.Inherent, "건강이 오릅니다. 같은 적에게 라운드 두 번째 자연 공격을 적중시키면 추가 베기 피해 1d6을 줍니다.",
                "Gain Constitution. Your second natural hit against each foe in a round deals +1d6 slashing damage.",
                "앞발로 적을 붙들고 물어뜯습니다.", "Grapple your prey and follow with a bite."),
            new FormSpec("Spider", "거대 독거미", "Venomous Giant Spider", "a21493b15142420bb7623cf97ebad1c9", "58e7d688873242f38b6cc66a7ae3d794",
                StatType.AC, ModifierDescriptor.Dodge, "회피 방어도가 오르고 라운드 첫 자연 공격 적중 시 독을 주입합니다.",
                "Gain a dodge bonus to AC. The first natural hit each round delivers venom.", "독니로 물고 거미줄로 적을 묶습니다.",
                "Deliver venom with your bite and bind foes with webs."),
            new FormSpec("Cat", "드웨오머캣", "Dweomercat", "6b7b4ea363264df4a9fdf97182ef57ff", "7a5da4b80a494bf2b96fa7756d3f89cc",
                StatType.Wisdom, ModifierDescriptor.Inherent, "지혜가 오르고 적 주문에 대한 내성에 +2를 받습니다.",
                "Gain Wisdom and +2 on saves against hostile spells.", "자신을 겨냥하거나 범위에 포함한 적 주문에 반응해 시전자 곁으로 도약할 수 있습니다.",
                "React to a hostile spell that targets or encompasses you by leaping to its caster."),
            new FormSpec("Bulette", "뷸렛", "Bulette", "18fa241bd1afd77438564ec92614f7f1", "c6b493bf01ec4478bbb7247f56d670f8",
                StatType.SaveFortitude, ModifierDescriptor.Inherent, "인내 내성이 오르고 자연 방어도에 강화 보너스 +2를 받습니다.",
                "Gain Fortitude and a +2 enhancement bonus to natural armor.", "적진에 도약해 착지점의 적을 넘어뜨리고 큰턱으로 공격합니다.",
                "Leap into the fray, trip foes upon landing, and bite."),
            new FormSpec("Hodag", "호닥", "Hodag", "c3524f96954a1d94f8525b86e7626633", "bdbc24300ebd4fd6810172e4d4b1ab19",
                StatType.Dexterity, ModifierDescriptor.Inherent, "민첩이 오릅니다. 매 라운드 처음 자신을 근접 자연 무기나 비무장 공격으로 적중시킨 적에게 관통 피해 1d6을 돌려줍니다.",
                "Gain Dexterity. Each round the first foe to land a melee natural or unarmed hit on you takes 1d6 piercing damage.",
                "돌진 적중 후 전투기동으로 적을 들어 던집니다.", "Hurl a foe with a combat maneuver after hitting on a charge."),
            new FormSpec("Owlbear", "올빼미베어", "Owlbear", "d6e0acbdbdb56114898922063ae2cba0", "68ca4094f4e7488c8e869af833e153f1",
                StatType.Strength, ModifierDescriptor.Inherent, "힘이 오르고 적의 사기를 꺾는 위협 판정에 +2를 받습니다.",
                "Gain Strength and +2 on Intimidate checks to demoralize.", "양발톱과 부리로 공격하고 포효로 주변 적의 사기를 꺾습니다.",
                "Attack with both claws and beak, and roar to demoralize nearby foes."),
            new FormSpec("Unicorn", "유니콘", "Unicorn", "60542cba4f54e404193725ab0e7bdad2", "b3e5540f487d4a2b9aa50aad34c60ec3",
                StatType.Charisma, ModifierDescriptor.Inherent, "매력이 오르고 독에 대한 내성에 +2를 받습니다.",
                "Gain Charisma and +2 on saves against poison.", "뿔과 두 발굽으로 공격합니다. 휴식당 세 번 뿔로 자신이나 인접 아군을 치유합니다.",
                "Gore and strike with both hooves. Heal yourself or an adjacent ally with your horn three times per rest.")
        };
    }
}
