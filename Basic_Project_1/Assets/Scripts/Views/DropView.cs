using UnityEngine;

//드랍 아이콘 표시. 적이 쓰러진 자리에 등급 색 아이콘(등급 빛기둥이 있으면 빛기둥)만 띄우고(무슨 아이템인지는 회수 뒤 인벤토리에서 보인다), 회수가 시작되면 목표(부대) 쪽으로 정해진 시간 동안 이동한다. 아이콘·이름은 프리팹에 미리 만든 자식을 쓴다.
public class DropView : MonoBehaviour
{
    public ItemDataSO Item { get; private set; }
    public bool IsCollecting { get; private set; }
    public bool IsCollected => IsCollecting && elapsed >= duration;
    public Color IconColor => icon != null ? icon.color : Color.clear;

    [Header("부품")]
    [SerializeField] private SpriteRenderer icon;
    [SerializeField] private TextMesh label;
    [SerializeField] private SpriteFrameAnimator beam;

    private Sprite defaultIcon;
    private Vector3 start;
    private Vector3 target;
    private float duration;
    private float elapsed;

    //Publics
    //아이콘(비우면 프리팹 기본 아이콘)·등급 색을 넣고 위치를 잡는다. 이름은 표시하지 않는다
    public void Initialize(ItemDataSO item, Sprite itemIcon, Color color, Vector3 position, VfxClipSO beamClip = null)
    {
        Item = item;
        transform.position = position;

        if (defaultIcon == null) defaultIcon = icon.sprite;
        icon.sprite = itemIcon != null ? itemIcon : defaultIcon;
        icon.color = color;
        label.text = string.Empty;

        // 빛기둥이 있으면 네모 아이콘은 숨기고 빛기둥만 보인다(IconColor는 회수 점 색으로 계속 쓴다)
        bool showBeam = beamClip != null && beam != null;
        icon.enabled = !showBeam;
        if (showBeam) beam.Play(beamClip);
        else if (beam != null) beam.Stop();
    }

    //풀 반납 시 회수 진행 상태와 이전 아이템 참조를 지운다
    public void ResetForReuse()
    {
        Item = null;
        IsCollecting = false;
        elapsed = 0f;
        duration = 0f;
        if (beam != null) beam.Stop();
        if (icon != null) icon.enabled = true;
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
