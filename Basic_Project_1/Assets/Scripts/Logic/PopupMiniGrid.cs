using System.Collections.Generic;

//유물 팝업에 그릴 미니 격자. 본체·표식 칸을 감싸는 최소 크기와 칸 목록(읽기 전용)
public class PopupMiniGrid
{
    public int Width { get; }
    public int Height { get; }
    public IReadOnlyList<PopupMiniCell> Cells { get; }

    public PopupMiniGrid(int width, int height, IReadOnlyList<PopupMiniCell> cells)
    {
        Width = width;
        Height = height;
        Cells = cells;
    }
}
