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
                {"Observation.desc",("본편에서는 1막 수호자의 심장에 처음 도착해 하일러에게 용병을 고용할 수 있게 되면 관찰을 시작합니다. 보이는 적이 기술을 쓰는 것을 목격하고 그 적에게 승리하면 청마법서에 영구 기록합니다. 보스 기술은 지정된 조우의 적에게서 배웁니다. 독립 DLC에서는 드루이드 주문 단계가 열릴 때마다 해당 기술 5개를 자동 기록합니다. 배운 기술을 준비하고 휴식하면 그 슬롯에서 시전할 수 있습니다.","In the main campaign, observation begins when you first reach Defender’s Heart in Act I and Hilor can recruit mercenaries. Witness a visible enemy use a technique and defeat it to record the technique permanently. Boss techniques require their particular encounter. In a standalone DLC campaign, learn all five techniques of each unlocked druid spell level. Prepare a learned technique and rest to cast it from its slot.")},
                {"Burrow.desc",("한 라운드 동안 지하에 잠복합니다. 대상으로 지정되지 않으며 이동하거나 행동할 수 없습니다. 지속시간이 끝나면 같은 위치에 다시 나타납니다.","Burrow in place for one round. You cannot be targeted, move or act. You emerge automatically in the same space.")},
                {MarketTechniques.OldJudgment,("보호의 심판","Judgment of Protection")},
                {MarketTechniques.Gnaw+".desc",("쥐떼처럼 주변을 휩쓸어 5피트 안의 모든 적에게 관통 피해 1d6을 줍니다.","Gnaw like a rat swarm, dealing 1d6 piercing damage to each enemy within 5 feet.")},
                {MarketTechniques.Stench+".desc",("악취를 내뿜습니다. 10피트 안의 적은 인내 내성에 실패하면 1라운드 동안 메스꺼워집니다(Sickened, 명중·무기 피해·내성 등에 –2).","Release a burst of stench. Enemies within 10 feet must succeed at a Fortitude save or become sickened for one round (–2 to attacks, weapon damage, saves and skill checks).")},
                {MarketTechniques.Rend+".desc",("인접한 적의 갑옷을 발톱으로 찢습니다. 시전자 레벨과 지혜를 사용해 갑옷 파괴 전투 책략을 시도합니다. 성공하면 1라운드 동안 갑옷 보너스를 잃고, 상대의 책략 방어를 5 초과할 때마다 1라운드 늘어납니다.","Rake an adjacent foe’s armor. Attempt a Sunder Armor maneuver using caster level and Wisdom. Success removes its armor bonus for one round, plus one round per 5 by which the check exceeds its CMD.")},
                {MarketTechniques.Claw+".desc",("서리 발톱으로 근접 접촉 공격을 합니다. 명중하면 베기 1d4와 냉기 1d4 피해를 줍니다.","Strike with a frost claw. A melee touch hit deals 1d4 slashing and 1d4 cold damage.")},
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
