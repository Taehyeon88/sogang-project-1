using System.Collections.Generic;
using UnityEngine;

//아이템 공통 데이터(추상). 무기·유물·지원 아이템이 공유하는 이름·모양·아이콘을 정의한다. 등급·세대·레벨은 개체(ItemInstance)가 가진다.
public abstract class ItemDataSO : ScriptableObject
{
    [Header("기본 정보")]
    [field: SerializeField] public string Id { get; private set; }
    [field: SerializeField] public string DisplayName { get; private set; }
    [field: SerializeField, TextArea] public string Description { get; private set; }

    [Header("모양 (회전 0 = 세로 기준)")]
    [field: SerializeField] public List<Vector2Int> ShapeCells { get; private set; } = new();

    [Header("표시")]
    [field: SerializeField] public Sprite Icon { get; private set; }
}
