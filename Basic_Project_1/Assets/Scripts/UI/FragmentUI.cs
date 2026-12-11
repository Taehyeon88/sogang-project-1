using UnityEngine;
using UnityEngine.UI;

//보유 유물 조각 표시(골드 옆 아이콘 + 개수). FragmentSystem의 조각 변경 이벤트를 받아 숫자만 갱신한다. 아이콘은 프리팹의 Image에 임시 에셋을 걸어 둔다.
public class FragmentUI : MonoBehaviour
{
    public string Message => fragmentText != null ? fragmentText.text : string.Empty;

    [SerializeField] private FragmentSystem fragments;
    [SerializeField] private Text fragmentText;

    private void OnEnable()
    {
        if (fragments == null) return;

        fragments.OnFragmentsChanged += OnFragmentsChanged;
        OnFragmentsChanged(fragments.Fragments);
    }

    private void OnDisable()
    {
        if (fragments != null) fragments.OnFragmentsChanged -= OnFragmentsChanged;
    }

    //Privates
    private void OnFragmentsChanged(int amount)
    {
        if (fragmentText != null) fragmentText.text = amount.ToString();
    }
}
