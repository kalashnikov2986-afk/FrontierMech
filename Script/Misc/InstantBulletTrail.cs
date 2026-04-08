//-----------------------------------
// InstantBulletTrail
// - 即时子弹轨迹：两点绘制多条 LineRenderer，并在时长内淡出后隐藏
// - 做法：ShowTrail 设置点位/宽度，Update 用 MPB 改 _Color.a 做渐隐，结束后禁用
//-----------------------------------
using UnityEngine;
using System.Collections.Generic;

public class InstantBulletTrail : MonoBehaviour
{
    [Header("Renderers")]
    public List<LineRenderer> m_LineRenderers = new List<LineRenderer>();

    [Header("Timing")]
    public float m_TrailDuration = 0.1f;          // 淡出时长（秒）

    [Header("Appearance")]
    public float m_BaseStartWidth = 0.1f;         // 基础起始宽度
    public float m_BaseEndWidth = 0.05f;        // 基础末端宽度
    public Color m_Tint = Color.white;            // 轨迹颜色（含初始透明度）

    private float m_CurrentAlpha = 1f;
    private bool m_IsFading = false;
    private float m_InvDuration = 0f;             // 1 / m_TrailDuration
    private static readonly int _ColorID = Shader.PropertyToID("_Color");
    private MaterialPropertyBlock m_Mpb;          // 避免频繁实例化材质

    //-----------------------------------
    // ShowTrail：设置两点与宽度，重置淡出
    //-----------------------------------
    public void ShowTrail(Vector3 start, Vector3 end, float widthScale)
    {
        if (m_LineRenderers == null || m_LineRenderers.Count == 0) return;

        // 预计算倒数（修复：0 时长防除零）
        m_InvDuration = (m_TrailDuration > 0f) ? 1f / m_TrailDuration : 0f;

        for (int i = 0; i < m_LineRenderers.Count; ++i)
        {
            LineRenderer lr = m_LineRenderers[i];
            if (!lr) continue;

            lr.enabled = true;
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = m_BaseStartWidth * widthScale;
            lr.endWidth = m_BaseEndWidth * widthScale;
        }

        m_CurrentAlpha = 1f;
        m_IsFading = true;

        if (m_Mpb == null) m_Mpb = new MaterialPropertyBlock();
        ApplyAlphaToAll(m_CurrentAlpha); // 立刻刷新一次
    }

    //-----------------------------------
    // Update：按时长线性淡出，结束后隐藏
    //-----------------------------------
    private void Update()
    {
        if (!m_IsFading) return;

        if (m_InvDuration > 0f)
            m_CurrentAlpha -= Time.deltaTime * m_InvDuration;  // 线性衰减
        else
            m_CurrentAlpha = 0f;

        if (m_CurrentAlpha <= 0f)
        {
            m_CurrentAlpha = 0f;
            m_IsFading = false;
            ApplyAlphaToAll(m_CurrentAlpha);
            DisableAll(); // 收尾：隐藏/停用
            return;
        }

        ApplyAlphaToAll(m_CurrentAlpha);
    }

    //-----------------------------------
    // ApplyAlphaToAll：用 MPB 更新 _Color 与 start/endColor
    //-----------------------------------
    private void ApplyAlphaToAll(float a)
    {
        Color c = new Color(m_Tint.r, m_Tint.g, m_Tint.b, Mathf.Clamp01(a));

        for (int i = 0; i < m_LineRenderers.Count; ++i)
        {
            LineRenderer lr = m_LineRenderers[i];
            if (!lr) continue;

            // 渲染器颜色（大多数 LineRenderer Shader 也读 _Color）
            lr.startColor = c;
            lr.endColor = c;

            // 修复/优化：不要直接访问 lr.material 以免实例化材质；改用 MPB
            lr.GetPropertyBlock(m_Mpb);
            m_Mpb.SetColor(_ColorID, c);
            lr.SetPropertyBlock(m_Mpb);
        }
    }

    //-----------------------------------
    // DisableAll：结束时禁用渲染（可选清空点位）
    //-----------------------------------
    private void DisableAll()
    {
        for (int i = 0; i < m_LineRenderers.Count; ++i)
        {
            LineRenderer lr = m_LineRenderers[i];
            if (!lr) continue;
            lr.enabled = false;
            // 如需完全清空：
            // lr.positionCount = 0;
        }
    }
}
