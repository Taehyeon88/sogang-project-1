using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//회수 연출 UI(최상단 오버레이 캔버스). LootSystem이 회수 시작을 알리면 드랍이 놓였던 화면 위치에서 도착 칸까지 등급 색 점을 CollectDuration 동안 가속하며 날린다. 도착지는 인벤토리 창이 열려 있으면 격자 아이템 영역·창고 칸, 아니면 인벤토리 버튼이며, 사라진 아이템(DISCARDED)은 제자리에서 위로 뜨며 옅어진다. 날아가는 동안 도착지의 새 아이템은 숨기고 도착하면 보인다. 계산 없이 표시만 한다.
public class CollectFlightUI : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private LootSystem loot;
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private WindowSystem windowSystem;
    [SerializeField] private CollectDotCreator dotCreator;
    [SerializeField] private GridUI gridUI;
    [SerializeField] private TrayPanelUI trayPanel;
    [SerializeField] private BattleWindowUI battleWindow;
    [SerializeField, Tooltip("드랍(월드) 위치를 화면 좌표로 바꿀 카메라. 비우면 메인 카메라")] private Camera worldCamera;

    [Header("점")]
    [SerializeField, Tooltip("점 크기(캔버스 단위)")] private Vector2 dotSize = new Vector2(24f, 24f);
    [SerializeField, Tooltip("사라진 아이템의 점이 옅어지며 위로 뜨는 거리(캔버스 단위)")] private float driftDistance = 40f;

    private sealed class Flight
    {
        public Image Dot;
        public Vector2 Start;
        public Vector2 End;
        public bool Fly;
        public float Elapsed;
        public int HiddenItemId = -1;
        public int HiddenSlot = -1;
    }

    private readonly List<Flight> flights = new();
    private LootSystem subscribedLoot;
    private float duration;

    private void OnEnable()
    {
        subscribedLoot = loot;
        if (subscribedLoot == null) return;

        subscribedLoot.OnCollectStarted += OnCollectStarted;
        subscribedLoot.OnCollectFinished += OnCollectFinished;
    }

    private void OnDisable()
    {
        if (subscribedLoot != null)
        {
            subscribedLoot.OnCollectStarted -= OnCollectStarted;
            subscribedLoot.OnCollectFinished -= OnCollectFinished;
        }
        subscribedLoot = null;
        ReleaseAll();
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    //Publics
    //날아가는 점을 진행하고, 도착한 점은 도착지 아이템을 보이게 한 뒤 풀에 반납한다
    public void Tick(float deltaTime)
    {
        for (int i = flights.Count - 1; i >= 0; i--)
        {
            Flight flight = flights[i];
            flight.Elapsed += deltaTime;
            float t = Mathf.Clamp01(flight.Elapsed / duration);

            RectTransform rect = (RectTransform)flight.Dot.transform;
            Color color = flight.Dot.color;
            if (flight.Fly)
            {
                rect.localPosition = Vector2.Lerp(flight.Start, flight.End, t * t);
            }
            else
            {
                rect.localPosition = flight.Start + Vector2.up * (driftDistance * t);
                color.a = 1f - t;
                flight.Dot.color = color;
            }

            if (t < 1f) continue;

            Release(flight);
            flights.RemoveAt(i);
        }
    }

    //Privates
    private void OnCollectStarted(IReadOnlyList<CollectFlight> list)
    {
        Camera camera = worldCamera != null ? worldCamera : Camera.main;
        if (camera == null || dotCreator == null || DataSystem.Instance == null) return;

        duration = Mathf.Max(DataSystem.Instance.Balance.CollectDuration, 0.0001f);
        foreach (CollectFlight source in list)
        {
            Flight flight = new() { Start = ScreenToLocal(camera.WorldToScreenPoint(source.WorldStart)) };
            ResolveTarget(source.Result, flight);

            Image dot = dotCreator.GetDot(transform);
            dot.transform.SetAsLastSibling();
            ((RectTransform)dot.transform).sizeDelta = dotSize;
            ((RectTransform)dot.transform).localPosition = flight.Start;
            dot.color = source.RarityColor;
            flight.Dot = dot;
            flights.Add(flight);
        }
    }

    //회수 시간이 끝나면 남은 점을 치우고 숨겼던 아이템을 모두 보이게 한다(안전장치)
    private void OnCollectFinished()
    {
        ReleaseAll();
    }

    //도착지를 정한다. 창이 열려 있으면 새 아이템 자리(격자 아이템·창고 칸, 그 아이템은 도착까지 숨김), 아니면 인벤토리 버튼. 갈 곳이 없으면(사라진 아이템 등) 제자리에서 옅어진다
    private void ResolveTarget(AcquireResult result, Flight flight)
    {
        bool windowOpen = windowSystem != null && windowSystem.IsInventoryOpen;
        bool toSlot = result.Outcome == AcquireOutcomeType.PLACED || result.Outcome == AcquireOutcomeType.TRAY;
        if (!toSlot) return;

        if (windowOpen && result.Outcome == AcquireOutcomeType.PLACED && TryFindPlaced(result.InstanceId, out PlacedItem placed)
            && gridUI != null && gridUI.isActiveAndEnabled)
        {
            flight.End = ScreenToLocal(gridUI.GetItemScreenRect(placed).center);
            flight.Fly = true;
            flight.HiddenItemId = result.InstanceId;
            gridUI.SetItemHidden(result.InstanceId, true);
            return;
        }

        if (windowOpen && result.Outcome == AcquireOutcomeType.TRAY && windowSystem.TrayOpen && trayPanel != null && trayPanel.isActiveAndEnabled)
        {
            Rect slotRect = trayPanel.GetSlotScreenRect(result.SlotIndex);
            if (slotRect.width > 0f)
            {
                flight.End = ScreenToLocal(slotRect.center);
                flight.Fly = true;
                flight.HiddenSlot = result.SlotIndex;
                trayPanel.SetSlotHidden(result.SlotIndex, true);
                return;
            }
        }

        if (battleWindow == null) return;

        Rect buttonRect = battleWindow.GetInventoryButtonScreenRect();
        if (buttonRect.width <= 0f) return;

        flight.End = ScreenToLocal(buttonRect.center);
        flight.Fly = true;
    }

    private bool TryFindPlaced(int instanceId, out PlacedItem found)
    {
        found = null;
        if (inventory == null || inventory.Current == null) return false;

        foreach (PlacedItem item in inventory.Current.Grid.Items)
        {
            if (item.InstanceId != instanceId) continue;

            found = item;
            return true;
        }
        return false;
    }

    private void Release(Flight flight)
    {
        if (flight.HiddenItemId >= 0 && gridUI != null) gridUI.SetItemHidden(flight.HiddenItemId, false);
        if (flight.HiddenSlot >= 0 && trayPanel != null) trayPanel.SetSlotHidden(flight.HiddenSlot, false);
        if (dotCreator != null) dotCreator.ReleaseDot(flight.Dot);
    }

    private void ReleaseAll()
    {
        foreach (Flight flight in flights) Release(flight);
        flights.Clear();
    }

    //화면 좌표 → 이 UI(오버레이 캔버스 안)의 로컬 좌표. 캔버스 배율을 반영한다
    private Vector2 ScreenToLocal(Vector2 screenPoint)
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Camera eventCamera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screenPoint, eventCamera, out Vector2 local);
        return local;
    }
}
