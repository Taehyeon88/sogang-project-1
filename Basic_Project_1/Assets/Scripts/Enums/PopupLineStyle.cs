//아이템 팝업 한 줄의 모양. 글자 크기와 배치를 정한다(색은 PopupLineType).
//제목(이름 | 등급) / 부제(세대 | 최대 레벨) / 큰 이름표 / 큰 숫자 / 구역 제목 / 스탯(이름 | 값 열) / 본문 / 빈 줄 / 설명 / 미니 격자(PopupContent.MiniGrid를 그리는 자리) / 제약 조건(배경 띠)
public enum PopupLineStyle
{
    TITLE,
    SUBTITLE,
    BIG_LABEL,
    BIG_VALUE,
    SECTION,
    STAT,
    BODY,
    SPACER,
    DESCRIPTION,
    MINI_GRID,
    CONDITION
}
