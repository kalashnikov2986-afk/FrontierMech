using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// DropMoveFeedback
// - 从上/下/指定方向移动到当前位置
// - 适合 DropPod / 物体入场 / UI 下落出现
//-----------------------------------
public class DropMoveFeedback : FeedbackBase
{
    public enum MoveSpace
    {
        World,
        Local,
    }

    [SerializeField]
    private List<Transform> m_Transforms = new List<Transform>();

    [SerializeField]
    private MoveSpace m_MoveSpace = MoveSpace.World;

    [SerializeField]
    private Vector3 m_Direction = Vector3.up;

    [SerializeField]
    private float m_MinDistance = 10.0f;

    [SerializeField]
    private float m_MaxDistance = 15.0f;

    [SerializeField]
    private bool m_bRandomDistance = true;

    [SerializeField]
    private AnimationCurve m_PositionCurve = AnimationCurve.Linear(0, 0, 1, 1);

    private readonly List<Vector3> m_TargetPositions = new List<Vector3>();
    private readonly List<Vector3> m_StartPositions = new List<Vector3>();

    private bool m_bApplied = true;
    private float m_CurDistance = 0.0f;
    private float m_CurDuration = 0.0f;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.PositionPushBackFeedback;
    }

    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;

        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;

        base.StartFeedback();

        m_TargetPositions.Clear();
        m_StartPositions.Clear();

        m_CurDuration = m_FeedbackParams != null && m_FeedbackParams.m_bDuration
            ? m_FeedbackParams.m_Duration
            : m_Duration;

        if (m_bRandomDistance)
        {
            m_CurDistance = Random.Range(m_MinDistance, m_MaxDistance);
        }
        else
        {
            m_CurDistance = m_MaxDistance;
        }

        Vector3 dir = m_Direction.sqrMagnitude > 0.0001f ? m_Direction.normalized : Vector3.up;
        Vector3 offset = dir * m_CurDistance;

        for (int i = 0; i < m_Transforms.Count; ++i)
        {
            Transform t = m_Transforms[i];
            if (t == null)
            {
                m_TargetPositions.Add(Vector3.zero);
                m_StartPositions.Add(Vector3.zero);
                continue;
            }

            if (m_MoveSpace == MoveSpace.World)
            {
                Vector3 target = t.position;
                Vector3 start = target - offset;
                m_TargetPositions.Add(target);
                m_StartPositions.Add(start);
                t.position = start;
            }
            else
            {
                Vector3 target = t.localPosition;
                Vector3 start = target - offset;
                m_TargetPositions.Add(target);
                m_StartPositions.Add(start);
                t.localPosition = start;
            }
        }

        m_TimeElapsed = -m_StartDelay;
        m_bApplied = false;
    }

    public override void StopFeedback()
    {
        FinishAtTarget();
        m_bApplied = true;
    }

    public override void UpdateFeedback(float dt)
    {
        if (m_bApplied)
            return;

        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0)
            return;

        float duration = Mathf.Max(0.0001f, m_CurDuration);
        float normalizedTime = Mathf.Clamp01(m_TimeElapsed / duration);
        float eval = m_PositionCurve.Evaluate(normalizedTime);

        for (int i = 0; i < m_Transforms.Count; ++i)
        {
            Transform t = m_Transforms[i];
            if (t == null)
                continue;

            Vector3 pos = Vector3.Lerp(m_StartPositions[i], m_TargetPositions[i], eval);

            if (m_MoveSpace == MoveSpace.World)
            {
                t.position = pos;
            }
            else
            {
                t.localPosition = pos;
            }
        }

        if (normalizedTime >= 1.0f)
        {
            FinishAtTarget();
            m_bApplied = true;
        }
    }

    private void FinishAtTarget()
    {
        for (int i = 0; i < m_Transforms.Count; ++i)
        {
            Transform t = m_Transforms[i];
            if (t == null)
                continue;

            if (m_MoveSpace == MoveSpace.World)
            {
                t.position = m_TargetPositions[i];
            }
            else
            {
                t.localPosition = m_TargetPositions[i];
            }
        }
    }
}