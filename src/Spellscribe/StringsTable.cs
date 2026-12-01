using System.Collections.Generic;

namespace Spellscribe
{
    internal static class StringsTable
    {
        internal static readonly Dictionary<string, (string ko, string en)> Table = Build();

        static Dictionary<string, (string ko, string en)> Build()
        {
            var table = new Dictionary<string, (string ko, string en)> {
                { "Archetype.name", ("스펠스크라이브", "Spellscribe") },
                { "Archetype.desc", (
                    "스펠스크라이브는 적의 시전을 관찰하고 그 주문을 마도서에 기록하는 바드입니다. 지능을 바탕으로 위저드 주문을 9단계까지 준비하며, 1레벨에 주문서 작성과 전투 필사를 얻습니다. 아카니스트와 같은 수의 주문을 준비하고, 준비한 주문 중에서 골라 같은 단계의 하루 시전 횟수를 씁니다. 9단계는 바드 18레벨에 열립니다. 경갑과 방패는 바드와 같은 조건으로 사용할 수 있습니다. 악기 연주, 음악과 공연을 사용할 수 없으며 메타매직 특기를 새로 배울 수 없습니다. 기존 메타매직 특기도 이 주문책에 적용할 수 없습니다. 메타매직 막대는 사용할 수 있습니다.",
                    "A spellscribe studies enemy spellcasting and records the spells in a grimoire. This bard prepares wizard spells up to 9th level using Intelligence and gains Scribe Scrolls and Combat Transcription at 1st level. Prepare the same number of spells as an arcanist and spend shared daily uses to cast any prepared spell of that level. Ninth-level spells unlock at bard level 18. Their spells follow the bard’s armor and shield rules. A spellscribe cannot play instruments, use music or performances, or acquire new metamagic feats. Existing metamagic feats cannot modify spells in this book. Metamagic rods can be used.") },
                { "Book.name", ("스펠스크라이브의 마도서", "Spellscribe’s Grimoire") },
                { "Restrictions.Music", ("스펠스크라이브는 음악과 공연을 사용할 수 없습니다.", "Spellscribes cannot use music or performances.") },
                { "Restrictions.Metamagic", ("스펠스크라이브 주문에는 메타매직 막대만 사용할 수 있습니다.", "Spellscribe spells can use metamagic rods only.") },
                { "Cantrips.name", ("비전 소마법", "Arcane Cantrips") },
                { "Cantrips.desc", (
                    "스펠스크라이브는 위저드의 소마법을 마도서에 기록하고 지능으로 시전합니다.",
                    "A spellscribe records wizard cantrips in the grimoire and casts them using Intelligence.") },
                { "Transcription.name", ("전투 필사", "Combat Transcription") },
                { "Transcription.desc", (
                    "전투 중 적이 시전을 마칠 때마다 행동을 소비하지 않고 지식(비전) 판정을 합니다. DC는 15 + 위저드 목록의 기본 주문 단계입니다. 성공하면 자신이 시전 가능한 1~9단계 위저드 주문 하나를 마도서 여백에 기록합니다. 기존 기록을 유지하거나 새 주문으로 교체할 수 있습니다. 적의 메타매직은 복사하지 않습니다. 같은 단계의 준비 주문에서 하루 시전 횟수 1회를 사용하면 기록한 주문을 한 번 시전합니다. 기록은 다음 전투에도 유지되며 사용·교체·휴식 시 사라집니다.",
                    "Whenever you see an enemy finish casting a spell in combat, make a Knowledge (Arcana) check at no action cost. The DC equals 15 + the spell’s base wizard level. On a success you may record a wizard spell of a level you can cast (1st–9th). Your margin holds one spell. Keep the current entry or replace it with the new spell. Enemy metamagic is not copied. Expend one shared daily use of the same level to cast the recorded spell once. The entry lasts across encounters until used, replaced, or cleared by resting.") }
            };
            Transcription.AddStrings(table);
            return table;
        }
    }
}
