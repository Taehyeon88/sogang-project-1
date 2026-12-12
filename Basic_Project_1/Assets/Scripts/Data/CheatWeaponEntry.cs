using System;
using UnityEngine;

//[치트·임시] 무기 지급 치트 한 항목. 어떤 무기를 어느 세대로 줄지 정의한다(등급은 일반, 레벨은 세대 시작 레벨).
[Serializable]
public class CheatWeaponEntry
{
    [field: SerializeField, Tooltip("지급할 무기")] public WeaponItemSO Weapon { get; private set; }
    [field: SerializeField, Tooltip("지급할 세대. 비우면 세대 없는 무기(공격력 0)로 들어온다")] public GenerationSO Generation { get; private set; }
}
