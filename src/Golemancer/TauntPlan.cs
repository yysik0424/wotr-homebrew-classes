using System;
using System.Collections.Generic;

namespace Golemancer
{
    // [순수] 도발 오라의 기대 원천(계획 T2 TauntPlan, R2-04·R3-02). 게임 형식 없음.
    // None/Golem/Master = 기대 원천. Both = 관측 전용(Taunt.SourceOf 가 두 곳 다 붙은 것을 본 경우) — 기대값으로는 쓸 수 없다.
    public enum TauntSource { None, Golem }
}
