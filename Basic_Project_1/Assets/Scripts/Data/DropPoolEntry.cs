using System;
using UnityEngine;

//드랍 풀의 한 항목. 드랍될 수 있는 아이템과 같은 종류·희귀도 안에서의 선택 가중치.
[Serializable]
public class DropPoolEntry
{
    [field: SerializeField, Tooltip("드랍될 수 있는 아이템")] public ItemDataSO Item { get; private set; }
    [field: SerializeField, Tooltip("같은 종류(무기·유물·지원) 안에서 이 아이템이 뽑힐 상대 가중치")] public float Weight { get; private set; } = 1f;
}
