using UnityEngine;
using UnityEngine.UI;

//보유 골드 표시(인벤토리 창 아래 줄 오른쪽). GoldSystem의 골드 변경 이벤트를 받아 숫자만 갱신한다.
public class GoldUI : MonoBehaviour
{
    public string Message => goldText != null ? goldText.text : string.Empty;

    [SerializeField] private GoldSystem gold;
    [SerializeField] private Text goldText;

    private void OnEnable()
    {
        if (gold == null) return;

        gold.OnGoldChanged += OnGoldChanged;
        OnGoldChanged(gold.Gold);
    }

    private void OnDisable()
    {
        if (gold != null) gold.OnGoldChanged -= OnGoldChanged;
    }

    //Privates
    private void OnGoldChanged(int amount)
    {
        if (goldText != null) goldText.text = $"골드 {amount}";
    }
}
