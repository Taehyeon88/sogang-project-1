using System;
using UnityEngine;

//이펙트 재생 한 건의 설정. 어떤 클립을 얼마나 크게·얼마나 오래·어디에 띄울지만 든다(재생은 VfxView·VfxCreator).
[Serializable]
public class VfxCue
{
    [field: SerializeField, Tooltip("재생할 이펙트 클립. 비우면 이 이펙트는 재생하지 않는다")] public VfxClipSO Clip { get; private set; }
    [field: SerializeField, Min(0f), Tooltip("이펙트 크기 배율(1 = 원본 크기)")] public float Scale { get; private set; } = 1f;
    [field: SerializeField, Min(0f), Tooltip("재생 시간(초). 0 = 클립을 한 번만 재생(반복 클립은 한 바퀴). 0보다 크면 반복 클립은 반복하며 이 시간만큼 재생한 뒤 끝난다")] public float Duration { get; private set; }
    [field: SerializeField, Tooltip("재생 위치에 더하는 월드 좌표 오프셋(월드 단위). 예: 머리 위로 띄우려면 y를 올린다")] public Vector3 Offset { get; private set; }
}
