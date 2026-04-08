using UnityEngine;

//-----------------------------------
// 直线阵（横向左右交替居中）
// 仅保留单位间隔 spacing
//-----------------------------------
public class LineFormation : IFormation
{
    private readonly float m_Spacing;

    public LineFormation(float spacing = 2f)
    {
        m_Spacing = Mathf.Max(0.1f, spacing);
    }

    public Vector3 GetLocalOffset(int index)
    {
        if (index == 0) return Vector3.zero;

        // 居中左右交替：-1x, +1x, -2x, +2x, ...
        int side = (index % 2 == 0) ? -1 : 1;
        int col = ((index - 1) / 2) + 1;
        return new Vector3(side * col * m_Spacing, 0f, 0f);
    }

    public IFormation.FormationType GetFormationType()
    {
        return IFormation.FormationType.Line;
    }
}
