using System;
using System.Collections.Generic;
using System.Linq;

namespace Golemancer
{
    // 재질 교체 시 본편 원소 신체의 변신 효과를 공유한다.
    public sealed class MaterialFxRow
    {
        public readonly string Slot, Reason;
        public MaterialFxRow(string slot, string reason) { Slot = slot; Reason = reason; }
    }

    public static class MaterialFxTable
    {
        // 원천(유일한 원장). 값 = blueprints.zip 2026-11-15 직독(시험 fusionfx: jbp 가 다시 확인).
        public const string SourceKey = "ElementalBodyIVEarth";
        public const string SourceGuid = "3c7c12df25d21b344b7cbe12a60038d8";
        public const string SourceName = "ElementalBodyIVEarthBuff";
        public const string SourceJbp = "Spells/Level7/ElementalBodyIVEarthBuff.jbp";
        public const string ExternalAssetGuid = "5687f6801ca6ea848a8d48298d892a8e"; // 원천 Polymorph.m_TransitionExternal.guid
        public const string ExternalAssetFileId = "11400000";                     // 같은 참조의 fileid(ScriptableObject 주 객체). 문자열 = 수치 다이얼 단일 블록 시험 밖(조율값이 아니라 식별자)
        public const string ElementalBodyNamePrefix = "ElementalBody"; // 원소 신체 16 버프 파일 이름 접두(…Buff.jbp, Spells/Level4~7) — 시험이 전부 같은 외부 에셋인지 센다

        // 우리 재질 형태 버프에 넣는 칸. 값의 출처 = 원천 버프 Polymorph 의 같은 칸(참조 공유 — 본편 객체에는 쓰지 않는다).
        public const string TransitionField = "m_TransitionExternal";
        public static readonly IReadOnlyList<MaterialFxRow> Copied = new[]
        {
            new MaterialFxRow(TransitionField, "원소 신체 변신 FX 는 전부 이 외부 전환 에셋에 있다 — 엔진이 이것이 있으면 이것만 쓴다(TryReplaceView @0188, RestoreView @0110)"),
        };

        public static readonly IReadOnlyList<MaterialFxRow> Users = new[]
        {
            new MaterialFxRow("Materials::BuildBuff","재질 버프 13(골렘) — 재질·단계(키 @T) 교체, 사실 빠짐 재적용 때 Reconcile 이 버프를 바꾸면 재생(로드·생성은 즉시 교체라 없음)"),
        };

        // 외부 에셋 안에서 비어 있으면 안 되는 칸(빌드 때 게임 쪽이 실제 객체로 확인, 비면 던진다).
        public static readonly IReadOnlyList<MaterialFxRow> RequiredInside = new[]
        {
            new MaterialFxRow("EnterTransition/OldPrefabFX", "재질 적용 — 사라지는 원래 모습 쪽 FX"),
            new MaterialFxRow("EnterTransition/NewPrefabFX", "재질 적용 — 나타나는 골렘 모습 쪽 FX"),
            new MaterialFxRow("ExitTransition/OldPrefabFX", "재질 해제 — 사라지는 골렘 모습 쪽 FX"),
            new MaterialFxRow("ExitTransition/NewPrefabFX", "재질 해제 — 돌아오는 원래 모습 쪽 FX"),
        };

        // 원천에 없어서 우리도 넣지 않는 칸(원천 jbp 에서 비어 있음을 시험이 확인 — 「복사 안 함」이 거짓이면 빨개진다).
        public static readonly IReadOnlyList<MaterialFxRow> AbsentInSource = new[]
        {
            new MaterialFxRow("FxOnStart", "원천 버프 FxOnStart = null"),
            new MaterialFxRow("FxOnRemove", "원천 버프 FxOnRemove = null"),
            new MaterialFxRow("m_EnterTransition.PrefabFX", "원천 인라인 전환 FX 없음(외부 에셋이 있으면 엔진이 읽지도 않는다)"),
            new MaterialFxRow("m_ExitTransition.PrefabFX", "원천 인라인 전환 FX 없음"),
        };

        // 외부 에셋에서 읽은 4칸(RequiredInside 순서)의 AssetId 를 받아 문제 목록을 낸다. 빈 목록 = 통과. null 배열·개수 불일치도 문제다(판정 불가 ≠ 통과).
        public static List<string> InsideProblems(string[] assetIds)
        {
            var p = new List<string>();
            if (assetIds == null) { p.Add("no asset ids (null)"); return p; }
            if (assetIds.Length != RequiredInside.Count) { p.Add("expected " + RequiredInside.Count + " asset ids, got " + assetIds.Length); return p; }
            for (int i = 0; i < assetIds.Length; i++)
                if (string.IsNullOrEmpty(assetIds[i])) p.Add(RequiredInside[i].Slot + " is empty (" + RequiredInside[i].Reason + ")");
            return p;
        }
    }
}
