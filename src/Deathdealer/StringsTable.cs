using System.Collections.Generic;

namespace Deathdealer
{
    internal static class StringsTable
    {
        internal static readonly Dictionary<string,(string ko,string en)> Table = Build();
        static Dictionary<string,(string ko,string en)> Build()
        {
            var t = new Dictionary<string,(string ko,string en)>();
            void Add(string key,string ko,string en,string kd,string ed)
            {
                t.Add(key+".name",(ko,en)); t.Add(key+".desc",(kd,ed));
            }
            Add("Archetype","데스딜러","Deathdealer","특수한 마법 룬 문자를 문신으로 새기고 독을 바른 무기로 상대를 살해하는 스페셜리스트입니다. 연구 대상의 행동을 읽고 공격, 이동, 주문 시전에 대응하는 슬레이어입니다. 일반 근접·원거리 무기 명중에는 기존 능력치·힘·지능 중 가장 높은 수정치를 한 번 적용합니다. 자신에게 비전 주문유사 능력을 사용합니다.","A specialist tattooed with magical runes, the deathdealer kills with poisoned weapons. This slayer anticipates a studied enemy's attacks, movement and spells, and uses personal arcane spell-like abilities. For an ordinary melee or ranged weapon attack, use the highest of its normal attack modifier, Strength or Intelligence once.");
            Add("Menu","비전 주문유사 능력","Arcane Abilities","배운 능력을 골라 자신에게 사용합니다. 각 능력은 하루 1회, 일반 행동으로 발동합니다. 시전자 레벨은 슬레이어 레벨입니다.","Choose a personal spell-like ability. Each is usable once per day as a standard action, with caster level equal to your slayer level.");
            Add("Coat","독 바르기","Coat Weapon","소지품에서 해로운 물약이나 공격용 폭탄·플라스크 하나를 골라 표준 행동으로 손에 든 무기에 바릅니다. 지능 수정치만큼 명중할 때마다 맞은 적 하나에게 효과를 전달합니다. 폭탄의 확산과 바닥 효과는 발생하지 않습니다. 지능 수정치가 +1 이상이어야 합니다. 빗나가면 횟수를 보존하고, 다시 바르면 남은 효과를 교체합니다.","Coat a wielded weapon with one harmful potion, offensive bomb, or flask from your inventory as a standard action. A number of hits equal to your Intelligence modifier (minimum +1 to use) deliver the effect to the struck enemy alone. Bombs leave no splash or ground effect. Misses preserve uses. Recoating replaces the previous dose.");
            Add("QuickCoat","신속 바르기","Swift Coating","11레벨부터 신속 행동으로 해로운 물약이나 공격용 폭탄·플라스크 하나를 무기에 바릅니다. 지능에 관계없이 다음 명중 한 번에만 발동합니다. 빗나가면 유지됩니다.","At level 11, spend a swift action to coat a wielded weapon with one harmful potion, offensive bomb, or flask. Its effect applies on your next hit once, regardless of Intelligence. A miss preserves the dose.");
            t.Add("coat.choice",("{0} · {1} ({2}회)","{0} · {1} ({2} hits)"));
            t.Add("coat.remaining",("{0} · {1}회 남음","{0} · {1} hits left"));
            Add("Counter","연구 반격","Studied Riposte","위협하는 연구 대상의 무기 공격이 끝나면 적중 여부와 무관하게 한 번 반격합니다. 세 반응은 한 라운드에 합쳐 한 번, 기회공격 한 번을 사용합니다. 반응 명중에는 기존 능력치와 지능 중 높은 값을 씁니다.","After a threatened studied target makes a weapon attack, strike once, hit or miss. The three reactions share one use per round and spend an attack of opportunity. Use the better of Intelligence and your normal attack ability.");
            Add("Trip","이동 저지","Intercept Movement","위협하는 연구 대상이 자발적으로 이동하면 떠나기 전에 넘어뜨립니다. 지능과 통상 전법 능력치 중 높은 값을 사용합니다.","Trip a threatened studied target as it starts moving voluntarily. Use the higher of Intelligence and the normal maneuver ability.");
            Add("Interrupt","시전 대응","Disrupt Casting","위협하는 연구 대상이 주문을 시전하면 효과가 나오기 전에 공격합니다. 명중 시 치명타 위협이 되며 피해를 받은 시전자는 집중을 판정합니다.","Strike a threatened studied target before its spell resolves. A hit threatens a critical. Damage can disrupt the spell through concentration.");
            Add("Research","심화 연구","Intensive Study","자신의 연구 대상에게 무기 명중 +2를 얻고 치명타 위협을 자동 확정합니다.","Gain +2 on weapon attack rolls and automatically confirm critical threats against your studied target.");
            Add("Mastery","향상된 심화 연구","Improved Intensive Study","자신의 연구 대상을 공격할 때 무기 치명타 배율이 한 단계 증가합니다.","Increase your weapon's critical multiplier by one against your studied target.");
            var ko = new[]{"진정한 일격","거울상","가속","돌가죽","정령화신","상급 영웅심","전설적인 비율","바다의 망토","예지"};
            var en = new[]{"True Strike","Mirror Image","Haste","Stoneskin","Geniekind","Greater Heroism","Legendary Proportions","Seamantle","Foresight"};
            for (int i=0;i<ko.Length;i++)
                Add("Tier"+(i+1),ko[i],en[i],"자신에게 "+ko[i]+" 효과를 부여합니다. 하루 1회, 일반 행동.",
                    "Gain the effects of "+en[i]+" on yourself once per day as a standard action.");
            return t;
        }
    }
}
