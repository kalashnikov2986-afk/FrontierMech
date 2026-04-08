using System;
using UnityEngine;

//-----------------------------------
// VisualLineArc
// - 抛物线预览（forward 模式）
// - 只用 Origin.forward(+PitchOffset) 作为初速度方向
// - 重力：m_GravityY（负数向下）
// - 分段 Raycast：取第一个相交点并截断
// - 线宽可调
// - 默认：Origin 为空则用自身 transform（可独立放场景运行）
//-----------------------------------
[RequireComponent(typeof(LineRenderer))]
public class VisualLineArc : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Transform m_Origin;                 // muzzle/firePoint（为空则用自身）
    [SerializeField] private Transform m_Decal;                  // 命中指示（可空）
                                                                 // 1) 字段：加一个本地旋转偏移（给美术纠偏用）
    [Header("Decal")]
    [SerializeField] private Vector3 m_DecalLocalEulerOffset = Vector3.zero; // 例如(90,0,0)

    [Header("Ballistic Params")]
    [SerializeField] private float m_Speed = 25.0f;              // 初速度大小
    [SerializeField] private float m_GravityY = -9.81f;          // 重力（负数向下）
    [SerializeField] private float m_AimPitchOffsetDeg = 0.0f;   // 额外仰角偏移（可选）

    [Header("Sim Params")]
    [SerializeField] private int m_Resolution = 48;              // 轨迹点数量
    [SerializeField] private float m_TimeStep = 0.06f;           // 时间步长
    [SerializeField] private float m_MaxTime = 5.0f;             // 最大模拟时间

    [Header("Line")]
    [SerializeField] private float m_LineWidth = 0.1f;           // 线宽
    [SerializeField] private bool m_AutoTickInUpdate = true;     // 独立放场景：自动刷新

    [Header("Collision")]
    [SerializeField] private LayerMask m_ObstacleMask = ~0;
    [SerializeField] private QueryTriggerInteraction m_QueryTrigger = QueryTriggerInteraction.Ignore;

    private LineRenderer m_Line;

    private bool m_HasHit = false;
    private Vector3 m_HitPoint = Vector3.zero;
    private Vector3 m_HitNormal = Vector3.up;

    //private bool m_HasTarget = false;
    //private Vector3 m_TargetPoint = Vector3.zero;

    //-----------------------------------
    // Unity
    //-----------------------------------
    private void Awake()
    {
        m_Line = GetComponent<LineRenderer>();
        m_Line.useWorldSpace = true;  // 直接喂 world 点，最不容易“多余旋转”
        m_Line.enabled = true;
        ApplyLineWidth();

        if (m_Origin == null)
            m_Origin = transform;

        if (m_Decal != null)
            m_Decal.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (m_AutoTickInUpdate)
            TickRender();
    }

    //-----------------------------------
    // External
    //-----------------------------------
    public void SetOrigin(Transform origin)
    {
        m_Origin = origin != null ? origin : transform;
    }

    // 防御式：避免外部把 0 写进来导致“速度/重力变 0”
    public void SetParabolaParams(float speed, float gravityY, float maxTime, float offset)
    {
        if (speed > 0.01f) m_Speed = speed;
        if (Mathf.Abs(gravityY) > 0.01f) m_GravityY = gravityY;
        if (maxTime > 0.01f) m_MaxTime = maxTime;
        m_AimPitchOffsetDeg = offset;
    }

    public void SetAimPitchOffset(float degrees)
    {
        m_AimPitchOffsetDeg = degrees;
    }

    public void SetLineWidth(float w)
    {
        m_LineWidth = w;
        ApplyLineWidth();
    }

    public bool HasHit() { return m_HasHit; }
    public Vector3 GetHitPoint() { return m_HitPoint; }
    public Vector3 GetHitNormal() { return m_HitNormal; }

    //-----------------------------------
    // TickRender
    //-----------------------------------
    public void TickRender()
    {
        if (m_Origin == null)
            m_Origin = transform;

        if (m_Line == null)
            m_Line = GetComponent<LineRenderer>();

        ApplyLineWidth();

        int count = Mathf.Max(2, m_Resolution);
        float maxT = Mathf.Max(0.001f, m_MaxTime);
        float dt = maxT / (count - 1);

        Vector3 start = m_Origin.position;

        // 方向：Origin.forward + pitch offset（围绕 Origin.right）
        Vector3 dir = m_Origin.forward;
        if (Mathf.Abs(m_AimPitchOffsetDeg) > 0.0001f)
        {
            Quaternion q = Quaternion.AngleAxis(m_AimPitchOffsetDeg, m_Origin.right);
            dir = q * dir;
        }
        if (dir.sqrMagnitude < 1e-6f)
            dir = Vector3.forward;
        dir.Normalize();

        float speed = Mathf.Max(0.01f, m_Speed);
        Vector3 v0 = dir * speed;

        Vector3 g = new Vector3(0.0f, m_GravityY, 0.0f);

        m_HasHit = false;
        m_HitPoint = start + dir * 2.0f;
        m_HitNormal = Vector3.up;

        m_Line.positionCount = count;

        float t = 0.0f;
        Vector3 prev = start;
        m_Line.SetPosition(0, start);

        int used = 1;

        while (used < count && t < maxT)
        {
            t += dt;
            Vector3 cur = start + v0 * t + 0.5f * g * t * t;

            RaycastHit hitInfo;
            if (!m_HasHit && SegmentRaycast(prev, cur, out hitInfo))
            {
                m_HasHit = true;
                m_HitPoint = hitInfo.point;
                m_HitNormal = hitInfo.normal;

                m_Line.SetPosition(used, hitInfo.point);
                used++;
                break;
            }

            m_Line.SetPosition(used, cur);
            prev = cur;
            used++;
        }

        m_Line.positionCount = used;

        if (m_Decal != null)
        {
            if (m_HasHit)
                UpdateDecal(m_HitPoint, m_HitNormal);
            else
                m_Decal.gameObject.SetActive(false);
        }
    }

    private bool SegmentRaycast(Vector3 from, Vector3 to, out RaycastHit hitInfo)
    {
        Vector3 dir = to - from;
        float dist = dir.magnitude;

        if (dist <= 0.0001f)
        {
            hitInfo = default(RaycastHit);
            return false;
        }

        return Physics.Raycast(from, dir / dist, out hitInfo, dist, m_ObstacleMask, m_QueryTrigger);
    }

    private void ApplyLineWidth()
    {
        if (m_Line == null)
            return;

        float w = Mathf.Max(0.0001f, m_LineWidth);
        m_Line.startWidth = w;
        m_Line.endWidth = w;
    }
    // 2) 可选：给外部/运行时设置
    public void SetDecalLocalEulerOffset(Vector3 euler)
    {
        m_DecalLocalEulerOffset = euler;
    }

    // 3) UpdateDecal：先对齐法线，再在本地追加偏移
    private void UpdateDecal(Vector3 pt, Vector3 normal)
    {
        if (m_Decal == null)
            return;

        m_Decal.gameObject.SetActive(true);
        m_Decal.position = pt + Vector3.up * 0.01f;

        Vector3 n = normal;
        if (n.sqrMagnitude < 0.0001f)
            n = Vector3.up;

        // 让 decal 的“上”对齐到法线（稳定，不引入绕法线自旋）
        m_Decal.rotation = Quaternion.FromToRotation(Vector3.up, n);

        // 追加美术纠偏：在 decal 自己的局部空间旋转
        if (m_DecalLocalEulerOffset.sqrMagnitude > 0.000001f)
        {
            m_Decal.Rotate(m_DecalLocalEulerOffset, Space.Self);
        }
    }
}
