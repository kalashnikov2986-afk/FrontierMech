using UnityEngine;

//-----------------------------------
// 矩形/方阵
// 参数：spacing（单位间隔）、widthCols（每行列数）
// 行数按人数自适应，队长居前（其余向 -Z 排）
//-----------------------------------
public class RectFormation : IFormation
{
    private readonly float m_Spacing;   // 同时用于左右/前后间隔
    private readonly int m_WidthCols; // 每行列数（>=1）

    public RectFormation(int widthCols, float spacing = 2f)
    {
        m_WidthCols = Mathf.Max(1, widthCols);
        m_Spacing = Mathf.Max(0.1f, spacing);
    }

    public Vector3 GetLocalOffset(int index)
    {
        if (index == 0) return Vector3.zero;

        int linear = index - 1;
        int r = linear / m_WidthCols;    // 行号（从 0 开始）
        int c = linear % m_WidthCols;    // 列号（从 0 开始）

        // 横向：行内左右居中；纵向：队长在最前，其余沿 -Z 递增
        float xStart = -0.5f * (m_WidthCols - 1) * m_Spacing;
        float x = xStart + c * m_Spacing;
        float z = -r * m_Spacing;

        return new Vector3(x, 0f, z);
    }

    public IFormation.FormationType GetFormationType()
    {
        return IFormation.FormationType.Rectangle;
    }
}
