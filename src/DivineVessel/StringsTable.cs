using System.Collections.Generic;

namespace DivineVessel
{
    internal static class StringsTable
    {
        internal static readonly Dictionary<string,(string ko,string en)> Table = new Dictionary<string,(string,string)> {
            { "Archetype.name", ("디바인 베슬", "Divine Vessel") },
            { "Archetype.desc", ("신격의 두 도메인 권능을 배우고, 준비 주문을 포기하는 대신 매력으로 에너지를 전달합니다. 전달할 때마다 해금된 1~6단계 마법이 함께 발동합니다. 횟수를 하나 더 쓰면 7~9단계 주문 하나를 추가합니다.", "Trade cleric spellcasting for Charisma-based channeling and retain the powers of two domains. Each channel carries all unlocked spells of levels 1–6. Spend one additional use to include one spell of levels 7–9.") },
            { "Training.name", ("신성 전달", "Divine Channel") },
            { "Training.desc", ("본래 클레릭 방출 능력을 사용하세요. 휴식당 전달 횟수는 3 + 클레릭 레벨의 절반 + 매력 수정치(최소 1)입니다. 아군 지원 효과는 30피트 안의 모든 아군에게 전달됩니다. 적 또는 지점을 미리 지정하면 공격·소환 주문을 그곳으로 전달합니다.", "Use your cleric channel abilities. You have 3 + half your cleric level + your Charisma modifier uses per rest (minimum 1). Support spells affect all allies within 30 feet. Designate an enemy or location to direct hostile spells and summons.") },
            { "Focus.name", ("전달 표적 지정", "Designate Channel Target") },
            { "Focus.desc", ("자유 행동으로 적 또는 지점을 지정합니다. 지정하지 않으면 전투 중 가장 가까운 보이는 적을 우선하고, 소환할 표적도 없으면 시전자 위치에 소환합니다. 자신을 지정하면 이전 표적을 해제합니다.", "Mark a foe or location as a free action for your channeled spells. Select yourself to clear the mark. Without a mark, the closest visible foe in combat takes priority. With no target, summons appear at your position.") },
            { "Hallowed.name", ("신성 피해 전달", "Hallowed Strikes") },
            { "Hallowed.desc", ("전달받은 아군이 1라운드 안에 처음 무기나 자연 무기로 적중하면 신성 피해 1d6을 추가합니다. 10레벨에 2d6, 18레벨에 3d6이 됩니다.", "For one round after channeling, each recipient’s first weapon or natural attack that hits deals an extra 1d6 divine damage. This increases to 2d6 at level 10 and 3d6 at level 18.") },
            { "Swift.name", ("신속 전달 준비", "Ready Swift Channel") },
            { "Swift.desc", ("전투마다 한 번, 다음 표준 행동 치유 방출을 신속 행동으로 사용합니다. 다시 누르면 준비를 취소합니다. 전달 횟수 비용은 같습니다.", "Once per combat, use your next standard-action healing channel as a swift action. Use this command again to cancel. Channel costs are unchanged.") },
            { "MissingTarget", ("선택한 상급 주문의 유효한 표적을 지정하세요.", "Designate a valid target for your chosen greater spell.") }
        };

        static StringsTable()
        {
            Doctrine.AddStrings(Table);
            Faith.AddStrings(Table);
        }
    }
}
