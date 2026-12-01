using System.Collections.Generic;
using UnityEngine;

//드래그 미리보기 결과. 후보 배치의 판정, 점유 셀, 인원 변화량, (유물일 때) 표식 위치, (교체일 때) 밀려날 아이템을 담는다. 읽기 전용.
public class PlacementPreview
{
    public PlaceCheckType Type { get; }
    public PlacedItem Original { get; }
    public PlacedItem Candidate { get; }
    public IReadOnlyList<Vector2Int> CandidateCells { get; }
    public WeaponSynergy CandidateSynergy { get; }
    public IReadOnlyList<HeadcountChange> HeadcountChanges { get; }
    public IReadOnlyList<MarkerPreview> Markers { get; }
    public PlacedItem Displaced { get; }
    public bool ReplaceAllowed { get; }
    public bool FromTray { get; }
    public bool IsReplace => Type == PlaceCheckType.REPLACE;
    public bool CanDrop => Type == PlaceCheckType.VALID || (IsReplace && ReplaceAllowed);

    public PlacementPreview(PlaceCheckType type, PlacedItem original, PlacedItem candidate,
        IReadOnlyList<Vector2Int> candidateCells, WeaponSynergy candidateSynergy,
        IReadOnlyList<HeadcountChange> headcountChanges, IReadOnlyList<MarkerPreview> markers,
        PlacedItem displaced = null, bool replaceAllowed = false, bool fromTray = false)
    {
        Type = type;
        Original = original;
        Candidate = candidate;
        CandidateCells = candidateCells;
        CandidateSynergy = candidateSynergy;
        HeadcountChanges = headcountChanges;
        Markers = markers;
        Displaced = displaced;
        ReplaceAllowed = replaceAllowed;
        FromTray = fromTray;
    }
}
