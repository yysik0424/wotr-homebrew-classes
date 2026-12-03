using System.Collections.Generic;
namespace ProphecyBreaker
{
    internal static class StringsTable
    {
        internal static readonly Dictionary<string,(string ko,string en)> Table = new Dictionary<string,(string ko,string en)> {
            {"Archetype.name", ("예언 파괴자","Prophecy Breaker")},
            {"Archetype.desc", ("그에게도 신탁은 내려졌다. 그러나 강력한 의지 또는 외부의 개입으로 그는 그 신탁의 내용을 알지 못한다. 그는 자신에게 내려진 힘을 분석했고, 그 힘을 다루는 법을 스스로 터득하기 시작했다.\n\n신비와 계시를 포기하고 지능으로 신성 주문을 시전하며, 비전 주문을 직접 연구합니다. 오라클의 저주와 치유 또는 가해 선택을 유지합니다. 기본 공격 보너스는 오라클 레벨의 절반(내림)입니다. 연구 주문의 기본 내성 DC는 10 + 주문 단계 + 지능 수정치이며, 주문 집중과 주문 고양도 적용됩니다.","A prophecy was given to him, too. Whether through sheer force of will or outside intervention, its message remains unknown to him. He began to study the power it left him and, through his own efforts, learned to wield it.\n\nIn exchange for mysteries and revelations, you cast divine spells with Intelligence and study arcane magic. You retain your curse and choice of cure or inflict spells. Your base attack bonus equals half your oracle level, rounded down. Research spells use a base save DC of 10 + spell level + Intelligence modifier, including the usual adjustments for Spell Focus and Heighten Spell.")},
            {"Divine", ("예언 파괴자의 신성 주문서","Prophecy Breaker’s Divine Spellbook")},
            {"Research", ("비전 연구서","Arcane Research Book")},
            {"Research.desc", ("오라클 1·4·6·8·10·12·14·16·18레벨에 새 주문 단계가 열립니다. 단계마다 위저드 주문 4종을 골라 영구적으로 배웁니다. 네 주문을 준비 없이 즉흥 시전하며, 같은 단계에서 하루 2회를 공유합니다. 같은 주문을 두 번 써도 됩니다. 휴식하면 횟수를 회복합니다. 주문을 교체하거나 두루마리를 필사할 수 없습니다. 열린 단계마다 신성 일일 슬롯 2칸을 배정합니다. 연구서 시전자 레벨은 오라클 레벨이고 기본 내성 난이도는 10 + 주문 단계 + 지능 수정치입니다.","At oracle levels 1, 4, 6, 8, 10, 12, 14, 16 and 18, permanently learn four wizard spells of the new tier. Cast any of the four spontaneously. They share two casts per day at that tier, including casting one spell twice. Rest restores uses. These spells cannot be exchanged or copied from scrolls. Each unlocked tier draws two daily slots from the divine book. Research caster level equals oracle level. Base save DC equals 10 + spell level + Intelligence modifier.")},
            {"ChooseMissing", ("기존 연구서의 {0}단계 빈칸에 영구 습득할 주문을 선택하세요.","Choose a permanent spell for an empty tier {0} slot in your existing research book.")},
            {"Learn", ("영구 습득","Learn permanently")},
            {"Cancel", ("취소","Cancel")}
        };
    }
}
