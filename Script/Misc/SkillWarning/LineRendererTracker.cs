using UnityEngine;

//-----------------------------------
// LineRendererTracker
// - 功能：在 m_Src 与 m_Dest（或固定点）之间绘制一条带“遮挡截断”的直线
// - 新增：m_bUseFixDestPos 开启后，使用 m_FixedDestWorldPos（世界坐标）作为终点
// - 说明：
//   * m_UseLocalSpace 决定向 LineRenderer 写入局部/世界坐标
//   * 当启用固定终点时，m_Dest 可为 null
//-----------------------------------
public class LineRendererTracker : MonoBehaviour
{
    public Transform m_Src;                     // 线段起点（必需）
    public Transform m_Dest;                    // 线段终点（常规模式）
    public bool m_UseLocalSpace = true;         // 向 LineRenderer 填写的坐标空间

    public LineRenderer m_Line;                 // 需要外部指定
    public bool m_bUseFixDestPos = false;       // 是否使用固定世界坐标作为终点
    public Vector3 m_FixedDestWorldPos = Vector3.zero; // 固定终点（世界坐标）

    void Awake()
    {
        if (m_Line == null)
        {
            m_Line = GetComponent<LineRenderer>();
        }
        if (m_Line != null)
        {
            m_Line.positionCount = 2;
        }
    }

    void Update()
    {
        // 起点必须存在
        if (m_Src == null)
        {
            return;
        }
        // “常规模式”需要 m_Dest；“固定点模式”不强制
        if (!m_bUseFixDestPos && m_Dest == null)
        {
            return;
        }
        if (m_Line == null)
        {
            return;
        }

        //-----------------------------------
        // 1) 计算起点与终点（世界坐标）
        //-----------------------------------
        Vector3 origin = m_Src.position;

        Vector3 destWorldPos;
        if (m_bUseFixDestPos)
        {
            destWorldPos = m_FixedDestWorldPos; // 固定终点（世界）
        }
        else
        {
            destWorldPos = m_Dest.position;     // 目标变换（世界）
        }

        Vector3 direction = destWorldPos - origin;
        float dist = direction.magnitude;

        if (dist <= 0.0001f)
        {
            // 起点与终点重合：直接把两点写为相同位置即可
            WriteLinePositions(origin, origin);
            return;
        }

        direction /= dist; // 归一化

        //-----------------------------------
        // 2) Raycast 截断（遇障碍以命中点为终点）
        //-----------------------------------
        Vector3 hitPoint = destWorldPos;
        RaycastHit hit;
        if (Physics.Raycast(origin, direction, out hit, dist, GameConstants.ObstacleLayerMask))
        {
            hitPoint = hit.point;
        }

        //-----------------------------------
        // 3) 写入 LineRenderer（根据配置转换坐标）
        //-----------------------------------
        WriteLinePositions(origin, hitPoint);
    }

    //-----------------------------------
    // 辅助：按 m_UseLocalSpace 写入 LineRenderer
    //-----------------------------------
    private void WriteLinePositions(Vector3 worldStart, Vector3 worldEnd)
    {
        if (m_Line == null)
        {
            return;
        }

        if (m_UseLocalSpace)
        {
            Vector3 localStart = transform.InverseTransformPoint(worldStart);
            Vector3 localEnd = transform.InverseTransformPoint(worldEnd);
            m_Line.SetPosition(0, localStart);
            m_Line.SetPosition(1, localEnd);
        }
        else
        {
            m_Line.SetPosition(0, worldStart);
            m_Line.SetPosition(1, worldEnd);
        }
    }
}
