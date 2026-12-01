using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//토스트 표시. 알림 문구를 화면 위쪽 가운데에 쌓아 보여 주고, 일정 시간(unscaled)이 지나면 지운다. 일시정지 중에도 동작한다.
public class ToastUI : MonoBehaviour
{
    public int Count => entries.Count;

    [Header("레이아웃")]
    [SerializeField] private int maxCount = 4;
    [SerializeField] private float lifetime = 2.5f;
    [SerializeField] private float topMargin = 30f;
    [SerializeField] private Vector2 entrySize = new Vector2(700f, 44f);
    [SerializeField] private float entryGap = 6f;

    [Header("글자·색")]
    [SerializeField] private int fontSize = 26;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.7f);

    private readonly List<Entry> entries = new();

    private void Update()
    {
        Tick(Time.unscaledDeltaTime);
    }

    //Publics
    public void Show(string message)
    {
        while (entries.Count >= maxCount) RemoveAt(0);

        Entry entry = CreateEntry(message);
        entries.Add(entry);
        Layout();
    }

    //시간을 흘려 보내 수명이 다한 토스트를 지운다(Update에서 호출, 테스트에서도 직접 호출)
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
        return entries[index].Label.text;
    }

    //Privates
    private Entry CreateEntry(string message)
    {
        GameObject root = new("Toast", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(transform, false);

        Image background = root.GetComponent<Image>();
        background.color = backgroundColor;
        background.raycastTarget = false;

        GameObject labelObject = new("Label", typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(root.transform, false);

        Text label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = fontSize;
        label.color = textColor;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        label.text = message;

        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        return new Entry { Root = root, Label = label, Remaining = lifetime };
    }

    private void Layout()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            RectTransform rect = (RectTransform)entries[i].Root.transform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = entrySize;
            rect.anchoredPosition = new Vector2(0f, -(topMargin + i * (entrySize.y + entryGap)));
        }
    }

    private void RemoveAt(int index)
    {
        GameObject root = entries[index].Root;
        entries.RemoveAt(index);

        if (Application.isPlaying) Destroy(root);
        else DestroyImmediate(root);
    }

    private class Entry
    {
        public GameObject Root;
        public Text Label;
        public float Remaining;
    }
}
