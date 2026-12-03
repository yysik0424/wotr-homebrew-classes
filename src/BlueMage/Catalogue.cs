using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace BlueMage
{
    internal sealed class Technique
    {
        internal readonly int Tier;
        internal readonly string Source, Korean, English, Boss, Brain, LegacySource;
        internal BlueprintAbility Spell, LegacySpell;
        internal Technique(int tier, string source, string korean, string english, string boss = null, string brain = null, string legacySource = null)
        { Tier = tier; Source = source; Brain = brain; LegacySource = legacySource; Korean = korean; English = english; Boss = boss; }
    }

    internal static class Catalogue
    {
        internal static readonly Technique[] All = {
            new Technique(1, "d72908910a97ec742920c0e702aeb6dd", "산성 침", "Acid Spit"),
            new Technique(1, MarketTechniques.Gnaw, "쥐떼의 갉아먹기", "Swarm Gnaw", legacySource: "4ac47ddb9fa1eaf43a1b6809980cfbd2"),
            new Technique(1, MarketTechniques.Stench, "드레치의 악취", "Dretch Stench", brain: "86647d6fddd579840a06e4f4de114c20", legacySource: "bd81a3931aa285a4f9844585b5d97e51"),
            new Technique(1, MarketTechniques.Rend, "아브리칸딜루의 갑옷 찢기", "Abrikandilu Armor Rend", brain: "abd5d305d6181cf43b1e138d79956303", legacySource: "4783c3709a74a794dbe7c8e7e0b1b038"),
            new Technique(1, MarketTechniques.Claw, "그림자 악마의 서리 발톱", "Shadow Demon's Frost Claw", boss: "d4b8db4dd6e88754086a5bab18974422", legacySource: MarketTechniques.OldJudgment),
            new Technique(2, "ffe49c45f3686fe4ba4ee133b5267701", "화염 숨결", "Fiery Breath"),
            new Technique(2, "27695731aa092bc488c6092bfc68e31d", "육신 버리기", "Abandon Flesh"),
            new Technique(2, "3e4ab69ada402d145a5e0ad3ad4b8564", "거울상", "Mirror Image"),
            new Technique(2, "cdb106d53c65bbc4086183d54c3b97c7", "작열 광선", "Scorching Ray"),
            new Technique(2, "b7731c2b4fa1c9844a092329177be4c3", "뼈 흔들기", "Boneshaker", "973973a64d64bc645941f134ab39e478"),
            new Technique(3, "3e356401077df2c4dbdc3e8a089f32a9", "공포의 신음", "Frightful Moan"),
            new Technique(3, "19400435d35a3064b975861ef0a2c462", "포자 방출", "Spores"),
            new Technique(3, "486eaff58293f6441a5c2759c4872f98", "가속", "Haste"),
            new Technique(3, "e0a1e710b149a7944afea5ba52b45b9b", "산성 종양 투척", "Acid Tumor"),
            new Technique(3, "3cc7b57b8e065b04bbec70c93a5c7d21", "쇠약의 저주", "Curse of Weakness", "ddada83b9a60a8e4fbc3bb73ac36f66e"),
            new Technique(4, "2516409ac6d08764d9dfe7a460251443", "사슬창", "Chain Spear"),
            new Technique(4, "c3065199fdb09a44bba0e2e787127915", "자연 투명화", "Natural Invisibility"),
            new Technique(4, "30e1b50180b115840a94c611599de01e", "혼란의 날갯소리", "Drone"),
            new Technique(4, "f34fb78eaaec141469079af124bcfa0f", "기력 소진", "Enervation"),
            new Technique(4, "800a5fa90c01b0540b9ab9553f744e6e", "전쟁의 화신", "Aspect of War", "88f8535a8db0154488d5e72d74e0e466"),
            new Technique(5, "5ec140170c71f8c4c98b6dc600df6bb7", "기절의 비명", "Stunning Screech"),
            new Technique(5, "ed35b1f1c6809c54b9ab29ae8393afd3", "액체 도약", "Liquid Leap"),
            new Technique(5, "736d80cbc5e336047b6ffea741da407c", "구역질 점액", "Slime"),
            new Technique(5, "65e8d23aef5e7784dbeb27b1fca40931", "얼음 감옥", "Icy Prison"),
            new Technique(5, "160ee70acc6ef074faa88bfdb1634d1b", "데바라의 화염 숨결", "Devarra's Fiery Breath", "c540d81c08822c14da75761493427e4c"),
            new Technique(6, "37f9878f552f62f44b6eb5153f16a99a", "석화 광선", "Petrifying Ray"),
            new Technique(6, "bebd0ad20ed6fbf4d808070c9a52dfb1", "영혼 예속", "Enslave Soul"),
            new Technique(6, "c5b6fdcee6ff4e843a02dabc247210ca", "부정한 후광", "Unholy Nimbus"),
            new Technique(6, "700cfcbd0cb2975419bcab7dbb8c6210", "지옥불 광선", "Hellfire Ray"),
            new Technique(6, "1f2e6019ece86d64baa5effa15e81ecc", "환영 부패", "Phantasmal Putrefaction", "bb9fe2c12d6941a43bfd5d5090ac97b9"),
            new Technique(7, "7050231f1705f604c859f991fec4b523", "윙윙거리는 날개", "Droning Wings"),
            new Technique(7, "3e4d3b9a5bd03734d9b053b9067c2f38", "탈진의 파동", "Waves of Exhaustion"),
            new Technique(7, "5c8cde7f0dcec4e49bfa2632dfe2ecc0", "기합", "Ki Shout"),
            new Technique(7, "1e2d1489781b10a45a3b70192bba9be3", "황홀의 파동", "Waves of Ecstasy"),
            new Technique(7, "b22fd434bdb60fb4ba1068206402c4cf", "무지개 분사", "Prismatic Spray", "9dfed67e29a1cdc45900bdde24d66a4e"),
            new Technique(8, "2a39f99077de8004cbda6d89dd3b219f", "피의 비", "Rain of Blood"),
            new Technique(8, "06501fbe848142008b21b2065c4c7fbc", "땅속 잠복", "Burrow"),
            new Technique(8, "08323922485f7e246acb3d2276515526", "끔찍한 고사", "Horrid Wilting"),
            new Technique(8, "dd3dacafcf40a0145a5824c838e2698d", "파멸의 균열", "Rift of Ruin"),
            new Technique(8, "b37b9ae24e3e53a47983c2b1e6b309dd", "멜라즈메라의 음에너지 숨결", "Melazmera's Breath", "85c7a3fd80f93db43a3e588ba5f5f9bc"),
            new Technique(9, "55d4e184b76c111429c4a4493e60a97c", "영혼불 숨결", "Soul-Rending Breath"),
            new Technique(9, "3c17035ec4717674cae2e841a190e757", "괴물 지배", "Dominate Monster"),
            new Technique(9, "7f4b66a2b1fdab142904a263c7866d46", "집단 괴물 포박", "Mass Hold Monster"),
            new Technique(9, "b24583190f36a8442b212e45226c54fc", "밴시의 통곡", "Wail of the Banshee"),
            new Technique(9, "d2a4cebe77131b8459d6b8e396a863ee", "데스카리의 역병 숨결", "Deskari's Breath", "5a75db49bf7aeaf4c9f0264cac3eed5c"),
        };
    }
}
