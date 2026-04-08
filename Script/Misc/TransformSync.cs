using System;
using UnityEngine;

//-----------------------------------
// TransformSync (Simple + Stable Position Lag)
// - 位置：可选 SmoothDamp 延迟（稳定、不过冲）
// - 旋转：立即同步（仍支持 RotationOffset + 轴锁）
// - 保留原 SerializeField 字段名，避免 Prefab 丢参数
//-----------------------------------
public class TransformSync : MonoBehaviour
{
    //-----------------------------------
    // 原有对外变量（全部保留）
    //-----------------------------------
    [SerializeField] private Transform m_SyncSource;
    [SerializeField] private Transform m_SyncFollower;
    //[SerializeField] private Transform m_RefSource;                 // 已废弃：保留字段
    //[SerializeField] private Transform m_RefFollower;               // 已废弃：保留字段
    //[SerializeField] private float m_SyncScale = 1.0f;              // 已废弃：保留字段
    //[SerializeField] private Rigidbody m_Rb;                        // 已废弃：保留字段
    //[SerializeField] private bool m_bPhysicsSync = false;           // 已废弃：保留字段

    [SerializeField] private bool m_bSyncRotate = true;
    [SerializeField] private bool m_bSyncPosition = true;

    //[SerializeField] private bool m_bRotationSmooth = false;        // 已废弃：保留字段
    //[SerializeField] private float m_RotationSpeed = 5.0f;          // 已废弃：保留字段

    // 这里沿用你的开关名：m_bPosSmooth = 是否启用“位置延迟”
    [SerializeField] private bool m_bPosSmooth = false;

    [SerializeField] private bool m_bLockX = false;
    [SerializeField] private bool m_bLockY = false;
    [SerializeField] private bool m_bLockZ = false;

    private Vector3 m_OverridePos;
    private bool m_bOverridePos;
    private float m_OverrideRate;

    //[SerializeField] private float m_MovementStrength = 100f;       // 已废弃：保留字段
    //[SerializeField] private float m_Damping = 0.8f;                // 已废弃：保留字段

    //[SerializeField] public float m_AngularStrength = 10f;          // 已废弃：保留字段
    [SerializeField] public bool m_bIgnoreParentPos = false;
    [SerializeField] public bool m_bIgnoreParentRot = false;

    private Quaternion m_LastFrameRotate = Quaternion.identity;
    private Vector3 m_LastFramePos = Vector3.zero;

    //[SerializeField] private float m_SpringK = 80f;                 // 已废弃：保留字段
    //private float m_SpringC = 22f;                                  // 已废弃：保留字段
    //private float m_SpringStep = 1f / 120f;                         // 已废弃：保留字段
    //private float m_SpringMaxStep = 1f / 60f;                       // 已废弃：保留字段
    //private Vector3 m_SpringVel;                                    // 已废弃：保留字段
    //private float m_SpringAccum;                                    // 已废弃：保留字段

    //-----------------------------------
    // Rotation Offset（保留可用）
    //-----------------------------------
    [SerializeField] private bool m_bUseRotationOffset = false;
    [SerializeField] private Quaternion m_RotationOffset = Quaternion.identity;

    //-----------------------------------
    // ✅ 新增：位置延迟参数（不会影响旧 Prefab）
    //-----------------------------------
    [Header("Position Lag (SmoothDamp)")]
    [SerializeField] private float m_PosSmoothTime = 0.08f;         // 越小越跟手，越大越“拖”
    [SerializeField] private float m_PosMaxSpeed = 9999f;           // 最大追赶速度限制（一般给很大即可）
    [SerializeField] private float m_PosSnapDistance = 8.0f;        // 目标瞬移/大跳变时直接贴过去
    [SerializeField] private bool m_bUseUnscaledDeltaTime = false;  // 子弹时间时是否仍按真实时间跟随

    private Vector3 m_PosVelocity = Vector3.zero;

    //-----------------------------------
    // OverridePos / ClearOverridePos
    //-----------------------------------
    public void OverridePos(Vector3 overridePos, float rate)
    {
        m_bOverridePos = true;
        m_OverridePos = overridePos;
        m_OverrideRate = rate;
    }

    public void ClearOverridePos()
    {
        m_bOverridePos = false;
    }

    //-----------------------------------
    // Awake / Start
    //-----------------------------------
    private void Awake()
    {
        if (m_SyncFollower == null)
            m_SyncFollower = transform;
    }

    private void Start()
    {
        m_LastFrameRotate = transform.rotation;
        m_LastFramePos = transform.position;
    }

    //-----------------------------------
    // LateUpdate
    // - 跟随类放 LateUpdate 通常最稳（目标先移动完再跟）:contentReference[oaicite:2]{index=2}
    //-----------------------------------
    private void LateUpdate()
    {
        // 1) 忽略父级变换
        if (m_bIgnoreParentPos) transform.position = m_LastFramePos;
        if (m_bIgnoreParentRot) transform.rotation = m_LastFrameRotate;

        if (m_SyncSource == null || m_SyncFollower == null) return;

        float dt = m_bUseUnscaledDeltaTime ? Time.unscaledDeltaTime : Time.deltaTime;
        if (dt <= 0f) dt = 0.0001f;

        // 2) 位置同步（可选延迟：SmoothDamp）
        if (m_bSyncPosition)
        {
            Vector3 targetPos = Override(m_SyncSource.position);

            if (!m_bPosSmooth)
            {
                m_SyncFollower.position = targetPos;
            }
            else
            {
                Vector3 currentPos = m_SyncFollower.position;
                Vector3 delta = targetPos - currentPos;

                if (m_PosSnapDistance > 0f && delta.sqrMagnitude > m_PosSnapDistance * m_PosSnapDistance)
                {
                    // 大位移：直接贴过去，避免“长时间追不上”造成观感拖拽/抖动
                    m_PosVelocity = Vector3.zero;
                    m_SyncFollower.position = targetPos;
                }
                else
                {
                    // SmoothDamp：稳定、不过冲，常用于跟随相机平滑 :contentReference[oaicite:3]{index=3}
                    Vector3 newPos = Vector3.SmoothDamp(
                        currentPos,
                        targetPos,
                        ref m_PosVelocity,
                        m_PosSmoothTime,
                        m_PosMaxSpeed,
                        dt
                    );

                    m_SyncFollower.position = newPos;
                }
            }
        }

        // 3) 旋转同步（仍为立即）
        if (m_bSyncRotate)
        {
            Quaternion targetRot = m_SyncSource.rotation;
            if (m_bUseRotationOffset)
                targetRot = targetRot * m_RotationOffset;

            targetRot = ApplyRotationLocks(m_SyncFollower.rotation, targetRot);
            m_SyncFollower.rotation = targetRot;

            Vector3 localEulerAngles = m_SyncFollower.localEulerAngles;
            if (m_bLockX) localEulerAngles.x = 0f;
            if (m_bLockY) localEulerAngles.y = 0f;
            if (m_bLockZ) localEulerAngles.z = 0f;
            m_SyncFollower.localEulerAngles = localEulerAngles;
        }

        // 4) 记录上一帧世界位姿
        if (m_bIgnoreParentPos) m_LastFramePos = transform.position;
        if (m_bIgnoreParentRot) m_LastFrameRotate = transform.rotation;
    }

    //-----------------------------------
    // Helper
    //-----------------------------------
    private Vector3 Override(Vector3 newPosition)
    {
        if (m_bOverridePos)
            return Vector3.Lerp(newPosition, m_OverridePos, m_OverrideRate);
        return newPosition;
    }

    private Quaternion ApplyRotationLocks(Quaternion currentRotation, Quaternion targetRotation)
    {
        Quaternion delta = Quaternion.Inverse(currentRotation) * targetRotation;
        Vector3 deltaEuler = delta.eulerAngles;

        deltaEuler.x = (deltaEuler.x > 180f) ? deltaEuler.x - 360f : deltaEuler.x;
        deltaEuler.y = (deltaEuler.y > 180f) ? deltaEuler.y - 360f : deltaEuler.y;
        deltaEuler.z = (deltaEuler.z > 180f) ? deltaEuler.z - 360f : deltaEuler.z;

        if (m_bLockX) deltaEuler.x = 0f;
        if (m_bLockY) deltaEuler.y = 0f;
        if (m_bLockZ) deltaEuler.z = 0f;

        Quaternion filteredDelta = Quaternion.Euler(deltaEuler);
        return currentRotation * filteredDelta;
    }

    //-----------------------------------
    // 对外接口（保留）
    //-----------------------------------
    public void SetSyncSource(Transform trans) { m_SyncSource = trans; }
    public Transform GetSyncSource() { return m_SyncSource; }
    public void SetSyncFollower(Transform trans) { m_SyncFollower = trans; }
    public Transform GetSyncFollower() { return m_SyncFollower; }

    public void SetPosSmooth(bool v) { m_bPosSmooth = v; }
    //public void SetRotSmooth(bool v) { m_bRotationSmooth = v; }

    public void SyncImmediately()
    {
        if (m_SyncSource == null) return;
        if (m_SyncFollower == null) m_SyncFollower = transform;

        m_PosVelocity = Vector3.zero;

        if (m_bSyncPosition)
        {
            Vector3 pos = Override(m_SyncSource.position);
            m_SyncFollower.position = pos;
        }

        if (m_bSyncRotate)
        {
            Quaternion rot = m_SyncSource.rotation;
            if (m_bUseRotationOffset) rot = rot * m_RotationOffset;
            rot = ApplyRotationLocks(m_SyncFollower.rotation, rot);
            m_SyncFollower.rotation = rot;
        }
    }
}
