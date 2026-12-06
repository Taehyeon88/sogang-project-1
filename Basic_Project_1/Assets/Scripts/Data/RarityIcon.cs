using System;
using UnityEngine;

//등급별 아이콘 한 항목. 같은 등급이라도 격자에 놓을 때(블록 모양 전체)와 한 칸짜리 자리(창고·강화 칸·필드 드랍)에 다른 그림을 쓴다.
[Serializable]
public class RarityIcon
{
    [field: SerializeField, Tooltip("이 아이콘을 쓰는 등급")] public RarityType Rarity { get; private set; }
    [field: SerializeField, Tooltip("격자용 아이콘. 회전 0 기준 블록 사각 영역(가로 칸 수 × 세로 칸 수)과 같은 비율의 그림")] public Sprite GridIcon { get; private set; }
    [field: SerializeField, Tooltip("한 칸용 아이콘. 창고·강화 칸·필드 드랍처럼 정사각형 한 칸에 들어가는 그림")] public Sprite SlotIcon { get; private set; }
}
