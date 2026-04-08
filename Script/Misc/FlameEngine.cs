//-----------------------------------
// FlameEngine
// - 根据移动方向/状态播放喷焰与悬停喷口 VFX + Feedback
//-----------------------------------
using UnityEngine;

public class FlameEngine : MonoBehaviour
{
    [Header("Move Flame")]
    [SerializeField] private JetFlameControl m_VFX;
    [SerializeField] private FeedbackPlayer m_FlamePlayFeedback;

    [Header("Hover Flame")]
    [SerializeField] private JetFlameControl m_HoverVFX;
    [SerializeField] private FeedbackPlayer m_HoverPlayFeedback;

    private Vector3 m_LastDirection;

    public enum Direction { Forward, Backward, Left, Right }

    void Start()
    {
        m_LastDirection = Vector3.zero;
    }

    //-----------------------------------
    // PlayFlameVFX：根据运动方向判定枚举并播放
    //-----------------------------------
    public void PlayFlameVFX(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.0001f)
            return;

        Direction d = GetDirection(direction.normalized);
        PlayMoveVFX(d);
        m_LastDirection = direction;
    }

    //-----------------------------------
    // 计算最近主方向
    //-----------------------------------
    private Direction GetDirection(Vector3 moveDir)
    {
        float f = Vector3.Dot(moveDir, transform.forward);
        float b = Vector3.Dot(moveDir, -transform.forward);
        float r = Vector3.Dot(moveDir, transform.right);
        float l = Vector3.Dot(moveDir, -transform.right);

        if (Mathf.Abs(f) > Mathf.Abs(b) && Mathf.Abs(f) > Mathf.Abs(r) && Mathf.Abs(f) > Mathf.Abs(l)) return Direction.Forward;
        if (Mathf.Abs(b) > Mathf.Abs(f) && Mathf.Abs(b) > Mathf.Abs(r) && Mathf.Abs(b) > Mathf.Abs(l)) return Direction.Backward;
        if (Mathf.Abs(r) > Mathf.Abs(l)) return Direction.Right;
        return Direction.Left;
    }

    //-----------------------------------
    // PlayMoveVFX：喷焰播放（此处方向未分支，仅触发）
    //-----------------------------------
    private void PlayMoveVFX(Direction d)
    {
        if (m_VFX == null) return;
        m_FlamePlayFeedback?.PlayFeedback(new FeedbackParam { m_bIsPlayerControl = true });
        m_VFX.Play();
    }

    //-----------------------------------
    // Stop
    //-----------------------------------
    public void StopFlameVFXs()
    {
        if (m_VFX != null) m_VFX.Stop();
    }

    //-----------------------------------
    // Hover
    //-----------------------------------
    public void PlayHoverVFX()
    {
        if (m_HoverVFX == null) return;
        m_HoverPlayFeedback?.PlayFeedback(new FeedbackParam { m_bIsPlayerControl = true });
        m_HoverVFX.Play();
    }

    public void StopHoverVFX()
    {
        if (m_HoverVFX == null) return;
        m_HoverVFX.Stop();
        if (m_HoverPlayFeedback != null && m_HoverPlayFeedback.IsPlaying())
            m_HoverPlayFeedback.Stop();
    }

    //-----------------------------------
    // UpdateHoverVFX：指向外部XZ
    //-----------------------------------
    public void UpdateHoverVFX(Vector3 worldXZ)
    {
        if (m_HoverVFX == null) return;
        if(worldXZ.magnitude < 0.0001f)
            return;
        m_HoverVFX.transform.forward = -worldXZ;
    }
}
