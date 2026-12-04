using UnityEngine;
using UnityEngine.UI;

//토스트 한 개. 프리팹의 배경·글자에 문구를 넣고 남은 수명을 들고 있다(수명 계산·쌓기는 ToastUI, 생성·반납은 ToastCreator가 한다).
public class ToastMessageUI : MonoBehaviour
{
    public string Message => label != null ? label.text : string.Empty;
    public float Remaining { get; set; }

    [Header("부품")]
    [SerializeField] private Text label;

    //Publics
    public void Show(string message, float lifetime)
    {
        label.text = message;
        Remaining = lifetime;
    }

    //풀에 반납하기 전에 이전 문구·수명을 지운다
    public void ResetForReuse()
    {
        label.text = string.Empty;
        Remaining = 0f;
    }
}
