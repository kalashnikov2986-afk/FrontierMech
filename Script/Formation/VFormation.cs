using UnityEngine;

//-----------------------------------
// V 形阵（尖角向前，固定开角 90°）
// 参数：spacing（沿翼步进距离）
// 队长在尖端(0,0,0)，其余沿左右两翼以 45° 朝向 -Z 后退
//-----------------------------------
public class VFormation : IFormation
{
    private readonly float m_Spacing;   // 沿翼步进距离（每排间隔）

    public VFormation(float spacing = 2f)
    {
        m_Spacing = Mathf.Max(0.1f, spacing);
    }

    public Vector3 GetLocalOffset(int index)
    {
        if (index == 0) return Vector3.zero;

        // idx→排数与左右翼：每排最多 2 人（左、右）
        int idx = index - 1;
        int row = (idx / 2) + 1;          // 第几排（1,2,3,...）
        bool isLeft = (idx % 2 == 0);     // 偶数→左翼；奇数→右翼

        // 固定半开角 45°（总开角 90°）
        float rad = 45f * Mathf.Deg2Rad;
        Vector3 leftDir = new Vector3(-Mathf.Sin(rad), 0f, -Mathf.Cos(rad)); // ≈(-√2/2, 0, -√2/2)
        Vector3 rightDir = new Vector3(Mathf.Sin(rad), 0f, -Mathf.Cos(rad));

        float dist = row * m_Spacing;
        Vector3 dir = isLeft ? leftDir : rightDir;
        return dir * dist;
    }

    public IFormation.FormationType GetFormationType()
    {
        return IFormation.FormationType.VShape;
    }
}
