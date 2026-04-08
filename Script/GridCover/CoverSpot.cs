using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

//-----------------------------------
// CoverSpot（多出击/多射界）
// - 仅保留 AttackOptions
// - 每个 option：AttackOffset + CenterAngle + SpotAngle + Enabled
// - 提供：按 option 取 AttackPos / CenterDir / SpotAngle
// - 提供：PickBestAttackOptionIndex（AI 选中 spot 后决定用哪套出击方案）
//-----------------------------------
public class CoverSpot : MonoBehaviour
{
    //-----------------------------------
    // AttackOption
    //-----------------------------------
    [Serializable]
    public class AttackOption
    {
        public bool m_bEnabled = true;

        [Tooltip("相对 CoverSpot transform 的局部偏移，射击起点（探头/出击位）")]
        public Vector3 m_AttackOffset = Vector3.zero;

        [Tooltip("以 transform.forward 为基准的偏转角（度），扇形中心方向")]
        public float m_CenterAngle = 0.0f;

        [Tooltip("扇形总角度（度）")]
        public float m_SpotAngle = 60.0f;
    }

    //-----------------------------------
    // Data
    //-----------------------------------
    [Header("Multi Attack Options")]
    public List<AttackOption> m_AttackOptions = new List<AttackOption>();

    [Header("Designer Static Value")]
    public float m_StaticValue = 1.0f;

    [Header("Runtime")]
    public PawnAISystem m_Unit;

    // Grid properties
    public Vector2Int CurrentCell { get; set; }

    private void OnEnable()
    {
        if (!Application.isPlaying) return;
        if (LevelCoverSpotManager.Instance == null) return;
        LevelCoverSpotManager.Instance.RegisterSpot(this);
    }

    private void OnDisable()
    {
        if (!Application.isPlaying) return;
        if (LevelCoverSpotManager.Instance != null)
            LevelCoverSpotManager.Instance.UnregisterSpot(this);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        //-----------------------------------
        // 保证至少有 1 个 option，避免空列表导致运行时无效
        //-----------------------------------
        if (m_AttackOptions == null)
            m_AttackOptions = new List<AttackOption>();

        if (m_AttackOptions.Count == 0)
            m_AttackOptions.Add(new AttackOption());
    }
#endif

    //-----------------------------------
    // Basic getters
    //-----------------------------------
    public Vector3 GetCoverPos()
    {
        return transform.position;
    }

    public int GetAttackOptionCount()
    {
        if (m_AttackOptions == null)
            return 0;
        return m_AttackOptions.Count;
    }

    public bool IsAttackOptionEnabled(int optionIndex)
    {
        if (m_AttackOptions == null)
            return false;
        if (optionIndex < 0 || optionIndex >= m_AttackOptions.Count)
            return false;

        AttackOption opt = m_AttackOptions[optionIndex];
        if (opt == null)
            return false;

        return opt.m_bEnabled;
    }

    //-----------------------------------
    // Option-based world data
    //-----------------------------------
    public Vector3 GetAttackPos(int optionIndex)
    {
        AttackOption opt = GetOption(optionIndex);
        Vector3 attackPos = transform.TransformPoint(opt.m_AttackOffset);
        return attackPos;
    }

    public Vector3 GetCenterDirectionInWorld(int optionIndex)
    {
        AttackOption opt = GetOption(optionIndex);

        Quaternion centerRot = Quaternion.Euler(0.0f, opt.m_CenterAngle, 0.0f);
        Vector3 centerDir = (transform.rotation * centerRot) * Vector3.forward;
        return centerDir.normalized;
    }

    public float GetSpotAngle(int optionIndex)
    {
        AttackOption opt = GetOption(optionIndex);
        return opt.m_SpotAngle;
    }

    //-----------------------------------
    // Pick best option for current context
    // - 有目标：优先能看到目标；都看不到则中心方向更接近目标方向
    // - 无目标：中心方向更贴合 NoTargetDirection
    //-----------------------------------
    public int PickBestAttackOptionIndex(SpotSearchParams searchParams)
    {
        int count = GetAttackOptionCount();
        if (count <= 0)
            return -1;

        if (count == 1)
            return 0;

        //-----------------------------------
        // Have target
        //-----------------------------------
        if (searchParams != null && searchParams.m_bHaveTarget)
        {
            // 1) Any visible wins
            int i = 0;
            while (i < count)
            {
                if (!IsAttackOptionEnabled(i))
                {
                    i++;
                    continue;
                }

                Vector3 attackPos = GetAttackPos(i);
                Vector3 centerDir = GetCenterDirectionInWorld(i);
                float spotAngle = GetSpotAngle(i);

                bool bVisible = LevelAIManager.Instance.IsTargetVisible(
                    attackPos,
                    searchParams.m_SpotterHeight,
                    searchParams.m_TargetPosition,
                    searchParams.m_TargetHeight,
                    searchParams.m_Spotter.GetVisionRange() * GameConstants.m_VisionRangeMultiplier,
                    centerDir,
                    spotAngle
                );

                if (bVisible)
                    return i;

                i++;
            }

            // 2) Closest to target direction
            Vector3 toTarget = (searchParams.m_TargetPosition - GetCoverPos());
            toTarget.y = 0.0f;
            if (toTarget.sqrMagnitude < 0.0001f)
                return 0;

            toTarget.Normalize();

            int bestIndex = 0;
            float bestDot = -999.0f;

            for (int j = 0; j < count; j++)
            {
                if (!IsAttackOptionEnabled(j))
                    continue;

                Vector3 centerDir = GetCenterDirectionInWorld(j);
                float dot = Vector3.Dot(centerDir, toTarget);
                if (dot > bestDot)
                {
                    bestDot = dot;
                    bestIndex = j;
                }
            }

            return bestIndex;
        }

        //-----------------------------------
        // No target: align to NoTargetDirection
        //-----------------------------------
        if (searchParams != null)
        {
            int bestIndex = 0;
            float bestDot = -999.0f;

            for (int j = 0; j < count; j++)
            {
                if (!IsAttackOptionEnabled(j))
                    continue;

                Vector3 centerDir = GetCenterDirectionInWorld(j);
                float dot = Vector3.Dot(centerDir, searchParams.m_NoTargetDirection);
                if (dot > bestDot)
                {
                    bestDot = dot;
                    bestIndex = j;
                }
            }

            return bestIndex;
        }

        return 0;
    }

    //-----------------------------------
    // Internal: get option safely
    //-----------------------------------
    private AttackOption GetOption(int optionIndex)
    {
        if (m_AttackOptions == null || m_AttackOptions.Count == 0)
            throw new Exception("CoverSpot has no AttackOptions.");

        if (optionIndex < 0 || optionIndex >= m_AttackOptions.Count)
            throw new IndexOutOfRangeException("Invalid optionIndex: " + optionIndex);

        AttackOption opt = m_AttackOptions[optionIndex];
        if (opt == null)
            throw new Exception("AttackOption is null at index: " + optionIndex);

        return opt;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (m_AttackOptions == null || m_AttackOptions.Count == 0)
            return;

        Camera sceneCamera = LevelMapGridManager.GetSceneViewCamera();
        if (sceneCamera == null)
        {
            return;
        }
        Vector3 camPos = sceneCamera.transform.position;
        float maxDist = LevelMapGridManager.m_GizmoMaxDistance;
        float maxDistSqr = maxDist * maxDist;

        float sqr = (transform.position - camPos).sqrMagnitude;
        if (sqr > maxDistSqr)
        {
            return;
        }


        float viewDistance = 5.0f;

        // Cover pos
        Gizmos.color = Color.gray;
        Gizmos.DrawSphere(transform.position, 0.15f);

        int count = m_AttackOptions.Count;
        for (int i = 0; i < count; i++)
        {
            if (!IsAttackOptionEnabled(i))
                continue;

            float tt = (count <= 1) ? 0.5f : (float)i / (float)Mathf.Max(1, count - 1);
            Color color = Color.HSVToRGB(tt, 0.8f, 1.0f);

            Vector3 attackOrigin = GetAttackPos(i);
            Vector3 centerDir = GetCenterDirectionInWorld(i);
            float viewAngle = GetSpotAngle(i);

            Quaternion leftRot = Quaternion.AngleAxis(-viewAngle * 0.5f, Vector3.up);
            Quaternion rightRot = Quaternion.AngleAxis(viewAngle * 0.5f, Vector3.up);

            Vector3 leftDir = leftRot * centerDir;
            Vector3 rightDir = rightRot * centerDir;

            Gizmos.color = color;

            // Center line
            Gizmos.DrawLine(attackOrigin, attackOrigin + centerDir.normalized * viewDistance);

            // Bounds
            Gizmos.DrawLine(attackOrigin, attackOrigin + leftDir.normalized * viewDistance);
            Gizmos.DrawLine(attackOrigin, attackOrigin + rightDir.normalized * viewDistance);

            // Arc
            Handles.color = color;
            Handles.DrawWireArc(
                attackOrigin,
                Vector3.up,
                leftDir.normalized,
                viewAngle,
                viewDistance
            );

            // Attack origin
            Gizmos.DrawSphere(attackOrigin, 0.12f);

            // Offset arrow
            Vector3 offsetWorld = attackOrigin - transform.position;
            if (offsetWorld.sqrMagnitude > 0.001f)
            {
                Handles.ArrowHandleCap(
                    0,
                    transform.position,
                    Quaternion.LookRotation(offsetWorld),
                    offsetWorld.magnitude,
                    EventType.Repaint
                );
            }

            Handles.Label(attackOrigin + Vector3.up * 0.2f, "Opt " + i);
        }
    }
#endif
}
