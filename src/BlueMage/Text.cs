using System.Collections.Generic;

namespace BlueMage
{
    internal static class StringsTable
    {
        internal static readonly Dictionary<string,(string ko,string en)> Table = Build();
        static Dictionary<string,(string,string)> Build()
        {
            var s = new Dictionary<string,(string,string)> {
                {"Archetype",("청마법사","Blue Mage")},
                {"Archetype.desc",("적의 기술을 관찰해 청마법서에 기록하는 지혜 기반 드루이드입니다. 야생 변신 전체를 교환합니다. 1~9단계 일반 기본 슬롯이 단계당 최대 2개 줄고, 개방한 단계마다 휴식 전에 청마법 2개를 준비할 수 있습니다. 자연의 유대와 자연의 동료 즉흥 소환을 유지합니다.","A Wisdom-based druid who records enemy techniques in a grimoire. You trade all wild shape forms and uses and up to two base druid slots per spell level for two prepared blue magic slots at each unlocked level from 1 to 9. You retain nature bond and spontaneous summoning.")},
                {"Ordinary",("드루이드 주문서","Druid Spellbook")},
                {"Blue",("청마법서","Blue Magic Grimoire")},
                {"Observation",("적 기술 관찰","Observe Enemy Technique")},
                {"Observation.desc",("본편에서는 적의 기술 사용을 볼 수 있는 상태에서 목격하고 그 적에게 승리하면 청마법서에 영구 기록합니다. 보스 기술은 지정된 보스에게서 배웁니다. 독립 DLC에서는 드루이드 주문 단계가 열릴 때마다 해당 기술 5개를 자동 기록합니다. 배운 기술을 준비하고 휴식하면 그 슬롯에서 시전할 수 있습니다.","In the main campaign, witness a visible enemy use a technique and defeat it to record the technique permanently. Boss techniques require their particular encounter. In a standalone DLC campaign, learn all five techniques of each unlocked druid spell level. Prepare a learned technique and rest to cast it from its slot.")},
                {"Burrow.desc",("한 라운드 동안 지하에 잠복합니다. 대상으로 지정되지 않으며 이동하거나 행동할 수 없습니다. 지속시간이 끝나면 같은 위치에 다시 나타납니다.","Burrow in place for one round. You cannot be targeted, move or act. You emerge automatically in the same space.")},
                {"Protection.desc",("1분 동안 자신의 방어도에 +1 신성 보너스를 얻습니다.","Gain a +1 sacred bonus to Armor Class for one minute.")},
                {"Flesh.desc",("신속 행동으로 자신을 2d6+3만큼 회복합니다.","As a swift action, heal yourself for 2d6+3 hit points.")},
                {"Aspect.desc",("한 라운드 동안 전쟁의 화신이 되어 기본 공격 보너스 +5, 피해 감소 10/– 및 방어구·하중으로 인한 이동 속도 페널티 면제를 얻습니다.","For one round, gain +5 base attack bonus, gain DR 10/– and ignore speed penalties for armor and encumbrance.")},
                {"Invisibility.desc",("1분 동안 투명화됩니다. 공격하면 효과가 끝납니다.","Become invisible for one minute. Attacking ends the effect.")},
                {"Learned",("{0}의 청마법서에 {1}({2}단계)이 기록되었습니다.","{0} records {1} (level {2}) in the Blue Magic Grimoire.")}
            };
            foreach (var t in Catalogue.All) s.Add(t.Source,(t.Korean,t.English));
            return s;
        }
    }
}
