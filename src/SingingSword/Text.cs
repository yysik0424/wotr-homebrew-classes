using System.Collections.Generic;

namespace SingingSword
{
    internal static class StringsTable
    {
        internal static readonly string[] Ko = { "공격적 검무", "방어적 검무", "선풍의 검무", "유수의 검무", "반격의 검무", "파진의 검무" };
        internal static readonly string[] En = { "Offensive Spin", "Defensive Spin", "Whirlwind Dance", "Flowing Dance", "Riposte Dance", "Linebreaker Dance" };
        internal static readonly string[] Stage = { nameof(Movement.Prelude), nameof(Movement.Recitative), nameof(Movement.Aria), nameof(Movement.Finale) };
        static readonly string[] basicsKo = {
            "이동 속도에 +20피트 강화 보너스, 근접 명중·피해 +2, 전력 공격 추가 타격 1회, 근접 무기 기본 피해 극대화. 가속과 함께 쓸 수 있습니다. 이동 보너스는 높은 값만 적용하며 가속과 검무의 추가 공격은 합쳐서 1회입니다.",
            "제자리에서 방어도에 스칼드 레벨만큼 회피 보너스를 받습니다(최대 +10).",
            "선풍 베기를 표준 행동으로 사용해 무기 사거리 내 적을 한 번씩 공격합니다. 지정한 적부터 벱니다.",
            "자기 차례에 근접 적중 후 라운드당 한 번 유수의 발걸음으로 이동 속도의 절반까지 이동합니다. 지점이나 적을 지정합니다.",
            "사거리 내 적이 자신을 근접 공격해 빗맞히면 기회공격을 써서 라운드당 한 번 응수합니다.",
            "표준 행동으로 파진의 일격을 가해 적중하면 적을 밀어냅니다." };
        static readonly string[] basicsEn = {
            "Gain a +20-foot enhancement bonus to speed, +2 on melee attack and damage rolls, one extra attack on a full attack and maximized base melee weapon dice. You can use this spin with haste. Use the higher speed bonus and gain one extra attack between the two effects.",
            "Root yourself and gain a dodge bonus to AC equal to your skald level (maximum +10).",
            "Use Whirlwind Slash as a standard action to attack each enemy in reach once, starting with your chosen target.",
            "After a melee hit on your turn, use Flowing Step once per round to move half your speed toward a point or foe.",
            "When a foe in reach misses you in melee, spend an attack of opportunity to riposte once per round.",
            "Use Breaking Strike as a standard action to strike a foe and bull rush it on a hit." };
        static readonly string[,] ko = {
            {"처음 벤 적에게 빈틈을 남깁니다.","빈틈 난 적을 베면 다음 검무의 첫 명중에 무기 피해를 더합니다.","빈틈 난 적의 갑옷 파괴를 시도하고 다음 검무의 첫 타격이 그 적의 피해 감소를 일부 관통합니다.","빈틈 난 적에게 처음 명중할 때 무기 기본 주사위를 한 벌 더 굴립니다."},
            {"처음 자신을 근접 공격한 적에게 빈틈을 남깁니다.","빈틈 난 적이 가하는 첫 물리 피해를 줄입니다.","빈틈 난 적이 자신을 빗맞히면 무장 해제를 시도합니다.","방어 대상 지정으로 빈틈 난 적 하나를 선택해 첫 무기 명중을 흘립니다."},
            {"처음 휘둘러 맞힌 적 최대 둘에게 빈틈을 남깁니다.","빈틈 난 적을 맞히면 같은 선풍 베기에 맞은 적에게도 빈틈을 남깁니다.","맞힌 빈틈 난 적의 속도를 한 라운드 절반으로 줄이고 우선 대상 한 명을 넘어뜨립니다.","맞힌 빈틈 난 적 최대 둘에게 후속 공격을 합니다."},
            {"이동이 끝날 때 무기가 닿는 적 하나에게 빈틈을 남깁니다.","빈틈 난 적 곁에 도착하면 그 옆의 적 하나에게 빈틈을 남깁니다.","빈틈 난 적을 향한 검무 이동 거리가 두 배가 되고 돌파를 시도합니다.","빈틈 난 적에게 이동 속도의 절반까지 접근하여 즉시 한 번 공격합니다."},
            {"첫 반격의 기회공격 소모를 면제하고 명중하면 빈틈을 남깁니다.","빈틈 난 적에 대한 반격 명중 굴림을 한 번 다시 굴려 더 좋은 결과를 씁니다.","동료를 빗맞힌 빈틈 난 적에게도 반격하며, 빈틈 난 적을 반격으로 맞히면 얽힘을 시도합니다.","빈틈 난 적이 자신을 근접 공격할 때 한 번 먼저 반격합니다."},
            {"밀어내는 일격이 명중하면 밀기 성공 여부와 관계없이 빈틈을 남깁니다.","빈틈 난 적을 5피트 더 밀어냅니다.","빈틈 난 적을 밀어내면 한 라운드 동안 그 적의 기회공격을 봉쇄합니다.","빈틈 난 적을 밀어내면 넘어뜨리기도 시도합니다."} };
        static readonly string[,] en = {
            {"Mark the first foe you hit in melee.","Hit a marked foe to empower the next dance's first hit.","Attempt to sunder a marked foe's armor and pierce part of its DR on the next dance's first hit against it.","Roll an extra set of base weapon dice on the first hit against a marked foe."},
            {"Mark the first foe that attacks you in melee.","Reduce the first physical damage from a marked foe.","Attempt to disarm a marked foe that misses you in melee.","Use Choose Opponent to parry the first weapon hit from one marked foe."},
            {"Mark up to two foes hit with a sweep.","Hitting a marked foe spreads its opening to the other foes hit by that sweep.","Halve the speed of marked foes hit for one round and attempt to trip one, prioritizing the selected target.","Make a follow-up attack against up to two marked foes hit by the sweep."},
            {"Mark one foe within reach after stepping.","Step beside a marked foe to mark another adjacent foe.","Double your step distance toward a marked foe and attempt to overrun it.","Move up to half speed toward a marked foe and strike once upon reaching it."},
            {"Your first riposte is free and marks the foe on hit.","Roll twice for a riposte against a marked foe and take the better result.","Riposte when a marked foe misses an ally. A riposte hit on a marked foe attempts a dirty trick to entangle it.","Riposte before one marked foe resolves its melee attack against you."},
            {"Mark a foe hit with Breaking Strike even if the push fails.","Push a marked foe an extra five feet.","A marked foe you push cannot make attacks of opportunity for one round.","After pushing a marked foe, attempt to trip it."} };
        internal static readonly Dictionary<string,(string ko,string en)> Table = Build();
        static Dictionary<string,(string ko,string en)> Build()
        {
            var t = new Dictionary<string,(string,string)>();
            void Add(string k,string a,string b,string c,string d) { t.Add(k+".name",(a,b)); t.Add(k+".desc",(c,d)); }
            Add("Archetype","노래하는 검","Singing Sword",$"전투 중 라운드마다 한 번 신속 행동으로 검무를 켭니다. 같은 검무를 다시 켜도 {string.Join(" → ", Stage)} 순으로 진행합니다. Prelude에서만 하루 연계 1회를 씁니다. 1레벨에 하루 1회, 이후 5·9·13·17레벨에 각 1회 늘어납니다. 각 악절은 {Rules.Duration}라운드 동안 지속됩니다. 그 안에 검무를 다시 켜면 다음 악절로 넘어갑니다. 시간이 다 되거나 전투가 끝나면 연계가 끝납니다.",$"Once per combat round, use a swift action to enter any learned dance, including your current dance. Each entry advances {string.Join(" → ", Stage)}. Only Prelude spends a daily use. You gain one use at level 1 and one more at levels 5, 9, 13 and 17. Each movement lasts {Rules.Duration} rounds. Enter a dance before it expires to advance. The sequence ends when the movement expires or combat ends.");
            Add("FinesseTraining","기교 훈련","Finesse Training","스칼드 3·11·19레벨에 로그의 기교 훈련 목록에서 무기 종류를 하나씩 선택합니다. 선택한 무기의 근접 피해에 힘 대신 민첩 수정치를 적용합니다.","At skald levels 3, 11 and 19, choose one weapon type from the rogue’s Finesse Training list. Use Dexterity instead of Strength for melee damage with each chosen weapon type.");
            Add("FinesseProficiencies","기교 무기 숙련","Finesse Weapon Proficiencies","무기 기교가 적용되는 모든 장비 무기에 숙련됩니다. 알도리 결투검, 에스톡, 엘프 곡도, 톱날 세이버와 경방패 타격도 포함합니다.","Gain proficiency with all wieldable Weapon Finesse weapons, including dueling swords, estocs, elven curve blades, sawtooth sabres and light shield bashes.");
            Add("LinkedDances","이어지는 검무","Linked Dances","스칼드 10레벨부터 같은 연계에서 다른 검무로 넘어가면 직전 검무의 기본 효과가 2라운드 더 지속됩니다. 이전 악절의 특수 효과는 끝납니다. 다시 다른 검무로 전환하면 직전 검무만 이어집니다.","From skald level 10, switching to a different dance in a sequence keeps the previous dance’s basic effects for two rounds. Its movement-specific effects end. Switching again carries only the dance you just left.");
            Add("Opening","검무의 빈틈","Opening","이 빈틈을 만든 스칼드의 다음 검무가 이용할 수 있습니다.","The skald who created this opening can exploit it in later dances.");
            Add("Book","노래하는 검 주문서","Singing Sword Spellbook","지능으로 스칼드 주문을 즉흥 시전합니다.","Cast skald spells spontaneously using Intelligence.");
            Add("Cantrips","노래하는 검의 소마법","Singing Sword Cantrips","스칼드의 소마법을 지능으로 시전합니다.","Cast skald cantrips using Intelligence.");
            t.Add("Bar.next",("다음 악절 · {0}","Next movement · {0}"));
            t.Add("Bar.active",("{0} · {1}   →   {2}","{0} · {1}   →   {2}"));
            t.Add("Bar.locked",("{0}레벨","Lv {0}"));
            string[] shortKo={"공격적","방어적","선풍","유수","반격","파진"};
            string[] shortEn={"Offensive","Defensive","Whirlwind","Flowing","Riposte","Linebreaker"};
            for(int i=0;i<shortKo.Length;i++) t.Add("Bar.dance"+i,(shortKo[i],shortEn[i]));
            var description=t["Archetype.desc"];
            t["Archetype.desc"]=("1레벨에 무기 기교를 보너스 특기로 얻고 모든 기교 무기에 숙련됩니다. 기교 무기의 근접 명중에 민첩을, 주문 시전과 검무 전법에 지능을 씁니다. 3·11·19레벨 기교 훈련에서 선택한 무기는 근접 피해에도 민첩을 씁니다. "+description.Item1,
                "At level 1 you gain Weapon Finesse as a bonus feat and proficiency with all finesse weapons. Dexterity can govern melee attack rolls with finesse weapons. Intelligence governs spellcasting and dance maneuvers. Finesse Training at levels 3, 11 and 19 grants Dexterity to melee damage with each selected weapon type. "+description.Item2);
            Add("Slow","흐트러진 보폭","Broken Stride","한 라운드 동안 이동 속도 절반.","Half movement speed for one round.");
            Add("Silence","무너진 전열","Broken Line","한 라운드 동안 기회공격을 할 수 없습니다.","Cannot make attacks of opportunity for one round.");
            Add("Sweep","선풍 베기","Whirlwind Slash",basicsKo[2],basicsEn[2]);
            Add("Step","유수의 발걸음","Flowing Step",basicsKo[3],basicsEn[3]);
            Add("Push","파진의 일격","Breaking Strike",basicsKo[5],basicsEn[5]);
            Add("Choose","방어 대상 지정","Choose Opponent",ko[1,3],en[1,3]);
            for (int i=0; i<Ko.Length; ++i)
            {
                Add("Lingering"+i,"이어지는 검무 · "+Ko[i],"Linked Dances · "+En[i],basicsKo[i],basicsEn[i]);
                var a=basicsKo[i]; var b=basicsEn[i];
                for (int j=0;j<Stage.Length;++j)
                {
                    a+="\n"+Stage[j]+" — "+ko[i,j]; b+="\n"+Stage[j]+" — "+en[i,j];
                    Add("Active"+i+"_"+j,Ko[i]+" · "+Stage[j],En[i]+" · "+Stage[j],ko[i,j],en[i,j]);
                }
                Add("Dance"+i,Ko[i],En[i],a,b);
            }
            return t;
        }
    }
}
