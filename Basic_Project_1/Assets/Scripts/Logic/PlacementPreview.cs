using System.Collections.Generic;
using UnityEngine;

//드래그 미리보기 결과. 후보 배치의 판정, 점유 셀, 인원 변화량, (유물일 때) 표식 위치를 담는다. 읽기 전용.
public class PlacementPreview
{
    public PlaceCheckType Type { get; }
    public PlacedItem Original { get; }
    public PlacedItem Candidate { get; }
    public IReadOnlyList<Vector2Int> CandidateCells { get; }
    public WeaponSynergy CandidateSynergy { get; }
    public IReadOnlyList<HeadcountChange> HeadcountChanges { get; }
    public IReadOnlyList<MarkerPreview> Markers { get; }
    public bool CanDrop => Type == PlaceCheckType.VALID;

    public PlacementPreview(PlaceCheckType type, PlacedItem original, PlacedItem candidate,
        IReadOnlyList<Vector2Int> candidateCells, WeaponSynergy candidateSynergy,
        IReadOnlyList<HeadcountChange> headcountChanges, IReadOnlyList<MarkerPreview> markers)
    {
        Type = type;
        Original = original;
        Candidate = candidate;
        CandidateCells = candidateCells;
        CandidateSynergy = candidateSynergy;
        HeadcountChanges = headcountChanges;
        Markers = markers;
    }
}
