using System.Collections.Generic;
using UnityEngine;

//토스트 표시. 알림 문구를 ToastCreator 풀에서 꺼낸 토스트(ToastMessageUI)에 담아 화면 위쪽 가운데에 쌓아 보여 주고, 일정 시간(unscaled)이 지나면 풀에 반납한다.
public class ToastUI : MonoBehaviour
{
    public int Count => entries.Count;

    [Header("참조")]
    [SerializeField] private ToastCreator toastCreator;

    [Header("레이아웃")]
    [SerializeField] private int maxCount = 4;
    [SerializeField] private float lifetime = 2.5f;
    [SerializeField] private float topMargin = 30f;          //인벤토리 열림 시 상단 여백
    [SerializeField] private float closedTopMargin = 30f;    //인벤토리 닫힘 시 상단 여백
    [SerializeField] private float entryGap = 6f;

    private readonly List<ToastMessageUI> entries = new();
    private bool inventoryOpen;

    private void Update()
    {
        Tick(Time.unscaledDeltaTime);
    }

    //Publics
    public void Show(string message)
    {
        while (entries.Count >= maxCount) RemoveAt(0);

        ToastMessageUI entry = toastCreator.GetToast(transform);
        entry.Show(message, lifetime);
        entries.Add(entry);
        Layout();
    }

    //인벤토리 열림 여부에 따라 시작 위치를 바꾼다(떠 있는 토스트도 즉시 이동)
    public void SetInventoryOpen(bool open)
    {
        if (inventoryOpen == open) return;
        inventoryOpen = open;
        Layout();
    }

    //시간을 흘려 보내 수명이 다한 토스트를 반납한다(Update에서 호출, 테스트에서도 직접 호출)
    public void Tick(float deltaTime)
    {
        bool removed = false;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            entries[i].Remaining -= deltaTime;
            if (entries[i].Remaining > 0f) continue;

            RemoveAt(i);
            removed = true;
        }
        if (removed) Layout();
    }

    public string GetMessage(int index)
    {
        return entries[index].Message;
    }

    //Privates
    //위에서부터 차례로 쌓는다(크기는 프리팹 기준)
    private void Layout()
    {
        float y = inventoryOpen ? topMargin : closedTopMargin;
        foreach (ToastMessageUI entry in entries)
        {
            RectTransform rect = (RectTransform)entry.transform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -y);
            y += rect.sizeDelta.y + entryGap;
        }
    }

    private void RemoveAt(int index)
    {
        ToastMessageUI entry = entries[index];
        entries.RemoveAt(index);
        toastCreator.ReleaseToast(entry);
    }
}
