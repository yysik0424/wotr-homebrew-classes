using System.Collections.Generic;

namespace ElementalAvatar
{
    internal static class StringsTable
    {
        static readonly string[] Korean = { "불", "물", "대지", "공기", "나무", "공허", "에테르" };
        static readonly string[] KoreanTier = { "중형", "대형", "장로" };
        internal static readonly Dictionary<string,(string ko,string en)> Table = Build();
        static Dictionary<string,(string,string)> Build()
        {
            var strings = new Dictionary<string,(string,string)>();
            void Add(string key,string ko,string en,string kd,string ed)
            {
                strings.Add(key+".name",(ko,en));
                strings.Add(key+".desc",(kd,ed));
            }
            const string burnKo = "첫 원소만으로 이루어진 단일·동종 복합 블라스트의 기본 블라스트 번을 지불하지 않습니다. 주입·메타키네시스와 혼합 원소 블라스트는 원래 비용을 사용합니다.";
            const string burnEn = "Blasts made solely of your first element, including same-element composites, cost no base blast burn. Infusions, metakinesis and mixed-element blasts use their normal costs.";
            Add("Archetype","원소의 화신","Elemental Avatar",
                "자신의 존재를 첫 원소에 맞추는 키네티시스트입니다. 원소 능력의 주 능력치와 최대 번 한도에 매력을 사용합니다. 원소 과부하를 대신해 6·12·20레벨에 첫 원소의 중형·대형·장로 정령 형상을 얻습니다. 모든 형상의 실제 크기는 중형입니다. 변신 중에는 "+burnKo,
                "An elemental avatar uses Charisma as the kineticist's main ability score and for maximum burn. In place of elemental overflow, you become a medium, greater or elder spirit of your first element at levels 6, 12 and 20. Every form occupies a Medium space. While in your form, "+burnEn);
            Add("Uses","정령 변신 횟수","Elemental Form Uses","6레벨에 하루 1회, 12레벨에 하루 2회입니다. 20레벨에는 횟수를 소모하지 않습니다.",
                "One use per day at 6th level, two at 12th. Elder forms cost no uses.");
            Add("FormMenu","정령 형상","Elemental Form","처음 선택한 원소의 정령으로 변신합니다. 배운 가장 높은 등급의 형상을 사용합니다.",
                "Assume the highest form you have learned for your original elemental focus.");
            Add("Dismiss","정령 형상 해제","Dismiss Elemental Form","자유 행동으로 원래 모습으로 돌아옵니다.",
                "Return to your original body as a free action.");
            strings.Add("Require.desc",("첫 원소에 맞는 형상이어야 하며 다른 모습으로 변신 중에는 먼저 해제해야 합니다.",
                "Choose the form of your first element and dismiss any current polymorph first."));
            for (int t=0;t<Rules.Tiers.Length;t++)
            {
                string ko = t == 2 ? "지속시간과 횟수의 제한이 없습니다." :
                    "하루 "+(t+1)+"회, 키네티시스트 레벨당 1분 동안 유지합니다.";
                string en = t == 2 ? "You may assume the form at will and maintain it indefinitely." :
                    (t == 0 ? "Once" : "Twice")+" per day, for one minute per kineticist level.";
                Add(Rules.Tiers[t]+"Training",KoreanTier[t]+" 정령 변신",Rules.Tiers[t]+" Elemental Form",
                    "표준 행동으로 첫 원소의 "+KoreanTier[t]+" 정령 형상을 취합니다. "+ko,
                    "Assume the "+Rules.Tiers[t].ToLowerInvariant()+" form of your original element as a standard action. "+en);
                for (int e=0;e<Korean.Length;e++)
                {
                    string defenseKo = "변신 중 수면·마비·독·출혈·기절·치명타·정밀 피해에 면역이고 협공당하지 않습니다." + (e == 0 ? " 화염 피해에 면역입니다." : e == 1 ? " 냉기 피해에 면역입니다." : e == 3 ? " 넘어뜨리기·쓰러짐과 지면 효과에 면역입니다." : "");
                    string defenseEn = "While transformed you are immune to sleep, paralysis, poison, bleed, stun, critical hits and precision damage, and cannot be flanked." + (e == 0 ? " You are immune to fire damage." : e == 1 ? " You are immune to cold damage." : e == 3 ? " You are immune to trip, prone and ground effects." : "");
                    string key = Rules.Elements[e]+Rules.Tiers[t]+"Buff";
                    Add(key,Korean[e]+" 정령 형상 · "+KoreanTier[t],Rules.Elements[e]+" Elemental Form · "+Rules.Tiers[t],
                        "공간은 중형이며 정령의 육체 "+new[]{"II","III","IV"}[t]+"에 해당하는 신체 보너스와 자연 무기를 얻습니다. "+defenseKo+" "+burnKo,
                        "You occupy a Medium space and gain the physical bonuses and natural weapons of the corresponding Elemental Body "+new[]{"II","III","IV"}[t]+". "+defenseEn+" "+burnEn);
                }
            }
            for (int e=0;e<Korean.Length;e++)
                Add(Rules.Elements[e]+"Form",Korean[e]+" 정령 변신","Assume "+Rules.Elements[e]+" Form",
                    "표준 행동으로 첫 원소의 정령 형상을 취합니다. 6·12레벨에는 레벨당 1분, 20레벨부터 해제할 때까지 유지합니다.",
                    "Assume the form of your first element as a standard action. At levels 6 and 12 the duration is one minute per kineticist level. At level 20 the form lasts until dismissed.");
            return strings;
        }
    }
}
