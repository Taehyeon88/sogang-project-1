using System;
using UnityEngine;

//유물 석판에 얹는 룬 한 개. 룬 스프라이트와 석판 위 위치·크기·좌우 반전을 가진다. 유물 석판 굽기 도구가 이 값으로 아이콘을 합성한다.
[Serializable]
public class RelicRune
{
    [field: SerializeField, Tooltip("룬 스프라이트(Art/Relics/Runes/.../Glow). 유물 등급 색 폴더를 쓴다: 일반 White, 희귀 Blue, 에픽 Red")] public Sprite Sprite { get; private set; }
    [field: SerializeField, Tooltip("룬 중심 위치(칸 단위). (0,0) = 모양의 왼쪽 아래 칸 중심, x 오른쪽·y 위쪽. 두 칸 사이(0.5 단위)면 두 칸을 합친 영역 안에 놓인다")] public Vector2 Center { get; private set; }
    [field: SerializeField, Tooltip("룬 글자 최대 높이(칸 높이 배율). 노션 시안 기본 0.69. 덮은 칸의 테두리 안쪽에 안 들어가면 더 줄이고, 눕혀서 더 크게 들어가면 시계 방향 90°로 눕혀 가운데 정렬한다")] public float Height { get; private set; } = 0.69f;
    [field: SerializeField, Tooltip("켜면 룬을 좌우로 뒤집어 얹는다(거울 글자)")] public bool Mirror { get; private set; }
}
