using UnityEngine;

public abstract class FeedbackBase : MonoBehaviour
{
    public enum FeedbackType
    {
        AnimatorFeedback,
        CameraShakeFeedback,
        ColorBlinkFeedback,
        DissolveFeedback,
        FloatingTextFeedback,
        FractureFeedback,
        HapticFeedback,
        PhysicsFeedback,
        PhysicFeedback,
        PoolingSFXFeedback,
        PoolingVFXFeedback,
        PositionPushBackFeedback,
        ScaleFeedback,
        SFXFeedback,
        VFXFeedback,
        DestroyFeedback,
        UnitColorBlinkFeedback,
        UnitAnimatorFeedback,
        UnitIndexPlayFeedback,
        BulletTrailFeedback,
        ScreenEffectToggleFeedback,
        ScreenEffectFeedback,
        GlobalSFXFeedback,
        ResetConditionFeedback,
        ScaleCurveFeedback,
        HighlightEffectFeedback,
        EnableFeedback,
        PhysicColliderEnableFeedback,
        ActiveFeedback,
        EnableRendererFeedback,
        CharacterTrailFeedback,
        StealthFeedback,
        ColliderActiveFeedback,
        ScreenFadeFeedback,
        LegacyAnimationFeedback,
    }
    [SerializeField]
    protected float m_Duration = 0.1f;
    [SerializeField]
    protected float m_StartDelay = 0;
    protected float m_TimeElapsed = 0f;
    protected FeedbackParam m_FeedbackParams;

    [SerializeField]
    protected float m_IntensityScale = 1.0f;
    [SerializeField]
    protected bool m_bUseIntensity = false;
    [SerializeField]
    public float m_BuildInScale = 1.0f;
    [SerializeField]
    protected bool m_bUsePoint = false;
    [SerializeField]
    protected bool m_bUseShooterToTargetDirection = false;
    [SerializeField]
    protected bool m_bOnlyPlayerControlPlay = false;
    [SerializeField]
    protected bool m_bOnlyPlayerNotControlPlay = false;
    [SerializeField]
    protected bool m_bIngnorePosition = false;
    [SerializeField]
    protected bool m_bUseBind = false;
    public abstract FeedbackType GetFeedbackType();

    protected FeedbackPlayer m_Parent;

    public void SetParams(FeedbackParam param, FeedbackPlayer fbplayer) 
    {
        m_Parent = fbplayer;
        m_FeedbackParams = param;
    }
    public virtual void StartFeedback() 
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;
        m_TimeElapsed = 0;
    }
    public virtual void StopFeedback() { }
    public virtual void UpdateFeedback(float dt) { }

    //protected virtual void Update() { UpdateFeedback(Time.deltaTime); }
    public float GetDuration()
    {
        return m_Duration;
    }
    public float GetStartDelay()
    {
        return m_StartDelay;
    }
}
