using System;
using UnityEngine;

//세대별 외형 한 항목. 같은 무기라도 세대가 다르면 다른 아이콘을 쓴다(1세대 무난, 2세대 화려).
[Serializable]
public class GenerationVariant
{
    [field: SerializeField] public GenerationSO Generation { get; private set; }
    [field: SerializeField] public Sprite Icon { get; private set; }
}
