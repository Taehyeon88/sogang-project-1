using UnityEngine;

//전투 바닥 표시. 스테이지가 바뀌면 그 스테이지의 바닥 스프라이트(StageSO.GroundSprite)로 갈아 끼운다. 비어 있으면 프리팹 기본 바닥으로 돌린다. 크기(fill.size)는 건드리지 않는다.
public class GroundView : MonoBehaviour
{
    [SerializeField] private StageSystem stage;
    [SerializeField, Tooltip("바닥 스프라이트를 바꿀 SpriteRenderer(BattleGround/Fill)")] private SpriteRenderer fill;

    private Sprite defaultSprite;

    private void Awake()
    {
        if (fill != null) defaultSprite = fill.sprite;
    }

    private void OnEnable()
    {
        if (stage == null) return;

        stage.OnProgressChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (stage != null) stage.OnProgressChanged -= Refresh;
    }

    //Privates
    private void Refresh()
    {
        if (fill == null) return;

        StageSO current = stage.CurrentStage;
        Sprite sprite = current != null && current.GroundSprite != null ? current.GroundSprite : defaultSprite;
        if (fill.sprite != sprite) fill.sprite = sprite;
    }
}
