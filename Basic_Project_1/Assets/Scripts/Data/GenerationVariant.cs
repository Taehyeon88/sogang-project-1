using System;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

//세대별 외형 한 항목. 같은 무기라도 세대가 다르면 다른 아이콘을 쓰고, 스켈레톤을 지정하면 그 세대 무기에서 나온 유닛도 다른 Spine 외형으로 그린다(1세대 무난, 2세대 화려).
[Serializable]
public class GenerationVariant
{
    [field: SerializeField, Tooltip("이 외형을 쓰는 세대")] public GenerationSO Generation { get; private set; }
    [field: SerializeField, Tooltip("이 세대에서 쓰는 아이콘")] public Sprite Icon { get; private set; }
    [field: SerializeField, Tooltip("이 세대의 등급별 아이콘 목록(격자용·한 칸용). 개체 등급과 같은 항목이 있으면 Icon 대신 그것을 쓴다")] public List<RarityIcon> RarityIcons { get; private set; } = new();
    [field: SerializeField, Tooltip("이 세대 무기에서 나온 유닛의 Spine 스켈레톤. 비우면 직업(UnitClassSO)의 Skeleton을 쓴다")] public SkeletonDataAsset Skeleton { get; private set; }
}
