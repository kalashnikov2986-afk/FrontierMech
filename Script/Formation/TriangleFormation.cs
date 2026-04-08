using UnityEngine;

//-----------------------------------
// 三角阵（尖角向前，近似 90°）
// 参数：spacing（行距=列距）
// 每行人数：1,2,3,... 队长在尖端，向 -Z 展开，左右对称
//-----------------------------------
public class TriangleFormation : IFormation
{
    private readonly float m_Spacing;

    public TriangleFormation(float spacing = 2f)
    {
        m_Spacing = Mathf.Max(0.1f, spacing);
    }

    public Vector3 GetLocalOffset(int index)
    {
        if (index == 0) return Vector3.zero;

        // 去掉队长，从三角阵的第 1 行（行号 0）开始编号
        int k = index - 1;

        // 行容量序列：1,2,3,...；累积和 T(r)=r*(r+1)/2
        int row = 0;
        int used = 0;
        while (true)
        {
            int capacity = row + 1;
            if (k < used + capacity) break;
            used += capacity;
            row++;
        }
        int idxInRow = k - used;      // 本行序号 [0..row]
        int count = row + 1;       // 本行总数

        float z = -row * m_Spacing;
        float xStart = -0.5f * (count - 1) * m_Spacing;
        float x = xStart + idxInRow * m_Spacing;

        return new Vector3(x, 0f, z);
    }

    public IFormation.FormationType GetFormationType()
    {
        return IFormation.FormationType.Triangle;
    }
}
