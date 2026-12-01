using UnityEngine;

//드랍 아이콘 표시. 적이 쓰러진 자리에 희귀도 색 정사각형과 아이템 이름을 띄우고, 회수가 시작되면 목표(부대) 쪽으로 정해진 시간 동안 이동한다.
public class DropView : MonoBehaviour
{
    public ItemDataSO Item { get; private set; }
    public bool IsCollecting { get; private set; }
    public bool IsCollected => IsCollecting && elapsed >= duration;
    public Color IconColor => icon != null ? icon.color : Color.clear;

    private const float iconSize = 0.22f;
    private const float labelGap = 0.08f;

    private SpriteRenderer icon;
    private Vector3 start;
    private Vector3 target;
    private float duration;
    private float elapsed;

    //Publics
    public void Initialize(ItemDataSO item, Color color, Vector3 position)
    {
        Item = item;
        transform.position = position;

        GameObject iconObject = new("Icon", typeof(SpriteRenderer));
        iconObject.transform.SetParent(transform, false);
        iconObject.transform.localScale = new Vector3(iconSize, iconSize, 1f);

        icon = iconObject.GetComponent<SpriteRenderer>();
        icon.sprite = item != null && item.Icon != null ? item.Icon : PlaceholderSprites.White;
        icon.color = color;
        icon.sortingOrder = 5;

        string label = item == null ? "?" : string.IsNullOrEmpty(item.DisplayName) ? item.Id : item.DisplayName;
        TextMesh text = PlaceholderSprites.CreateText(transform, "Name", label, 0.02f, Color.white, 6);
        text.transform.localPosition = new Vector3(0f, iconSize + labelGap, 0f);
    }

    public void StartCollect(Vector3 targetPosition, float seconds)
    {
        IsCollecting = true;
        start = transform.position;
        target = targetPosition;
        duration = Mathf.Max(seconds, 0.0001f);
        elapsed = 0f;
    }

    //시간을 흘려 목표 쪽으로 옮긴다(회수 중일 때만)
    public void Tick(float deltaTime)
    {
        if (!IsCollecting) return;

        elapsed = Mathf.Min(elapsed + deltaTime, duration);
        transform.position = Vector3.Lerp(start, target, elapsed / duration);
    }
}
