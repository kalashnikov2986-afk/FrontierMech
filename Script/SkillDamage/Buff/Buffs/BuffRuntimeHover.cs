using System;
using System.Reflection;
using UnityEngine;

//-----------------------------------
// BuffRuntimeHover
//-----------------------------------
public class BuffRuntimeHover : BuffRuntimeBase
{
    private enum HoverState
    {
        Enter = 0,
        Hover = 1,
        Exit = 2,
    }

    private BuffHoverEffectData m_EffectData;

    private Transform m_Root;
    private CharacterController m_Controller;

    private Vector3 m_OriginWorldPos;

    private float m_Timer;

    private bool m_HasBlockedMove;

    private HoverState m_State;
    private float m_EnterT;
    private float m_ExitT;
    private float m_ExitStartY;

    private CollisionFlags m_LastMoveFlags;

    // --- 持续Feedback句柄（用于结束时Stop） ---
    private bool m_HasHoverFeedbackHandle = false;
    private GenericObjectHandle m_HoverFeedbackHandle;

    // 反射缓存：尽量不依赖你 FeedbackPlayerCreater 的具体 API 名字实现
    private static MethodInfo s_StopFeedbackMethod = null;
    private static MethodInfo s_HandleReleaseMethod = null;
    private static MethodInfo s_HandleDisposeMethod = null;

    public BuffRuntimeHover(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffHoverEffectData;
    }

    public override void StartBuff()
    {
        base.StartBuff();

        m_Root = m_Target != null ? m_Target.transform : null;

        m_Controller = null;
        if (m_Target != null && m_Target.GetAttachment() != null)
            m_Controller = m_Target.GetAttachment().m_CharacterController;
        if (m_Controller == null && m_Root != null)
            m_Controller = m_Root.GetComponent<CharacterController>();

        if (m_Root != null)
            m_OriginWorldPos = m_Root.position;

        m_Timer = UnityEngine.Random.Range(0.0f, 100.0f);

        ResetTargetVerticalVelocity();

        // Block Move
        m_HasBlockedMove = false;
        if (m_EffectData != null && m_EffectData.m_BlockMove && m_Target != null)
        {
            m_Target.GetActionAbilitySystem().Apply(
                (int)ActionAbilitySystem.AbilityAction.Move,
                ActionAbilitySystem.AbilityOp.Block);
            m_HasBlockedMove = true;
        }

        m_State = HoverState.Enter;
        m_EnterT = 0.0f;
        m_ExitT = 0.0f;
        m_ExitStartY = 0.0f;
        m_LastMoveFlags = 0;

        // --- NEW: 播放“持续Feedback” ---
        PlayHoverLoopFeedback();
    }

    public override bool UpdateBuff(float deltaTime)
    {
        if (m_EffectData == null || m_Root == null)
            return base.UpdateBuff(deltaTime);

        if (m_State == HoverState.Exit)
        {
            bool done = UpdateExit(deltaTime);
            if (done)
                return true;
            return false;
        }

        UpdateHoverMotion(deltaTime);

        bool baseDone = base.UpdateBuff(deltaTime);
        if (baseDone)
        {
            BeginExit();
            return false;
        }

        return false;
    }

    private void UpdateHoverMotion(float deltaTime)
    {
        m_Timer += deltaTime;

        if (m_State == HoverState.Enter)
        {
            float dur = Mathf.Max(0.01f, m_EffectData.m_EnterDuration);
            m_EnterT += deltaTime;

            float t01 = Mathf.Clamp01(m_EnterT / dur);
            t01 = SmoothStep01(t01);

            float baseY = Mathf.Lerp(m_OriginWorldPos.y, m_OriginWorldPos.y + m_EffectData.m_HoverHeight, t01);

            float bob = CalcBob(m_Timer, m_EffectData.m_BobFrequency, m_EffectData.m_BobAmplitude) * t01;

            MoveRootToY(baseY + bob, deltaTime);

            if (t01 >= 1.0f)
                m_State = HoverState.Hover;

            return;
        }

        // Hover
        if (m_State == HoverState.Hover)
        {
            float baseY = m_OriginWorldPos.y + m_EffectData.m_HoverHeight;
            float bob = CalcBob(m_Timer, m_EffectData.m_BobFrequency, m_EffectData.m_BobAmplitude);
            MoveRootToY(baseY + bob, deltaTime);
        }
    }

    private void BeginExit()
    {
        m_State = HoverState.Exit;
        m_ExitT = 0.0f;
        m_ExitStartY = m_Root.position.y;

        ResetTargetVerticalVelocity();
    }

    private bool UpdateExit(float deltaTime)
    {
        float dur = Mathf.Max(0.01f, m_EffectData.m_ExitDuration);
        m_ExitT += deltaTime;

        float t01 = Mathf.Clamp01(m_ExitT / dur);
        t01 = SmoothStep01(t01);

        float baseY = Mathf.Lerp(m_ExitStartY, m_OriginWorldPos.y, t01);

        // Exit阶段 bob 渐出
        float bob = CalcBob(m_Timer, m_EffectData.m_BobFrequency, m_EffectData.m_BobAmplitude) * (1.0f - t01);

        m_Timer += deltaTime;

        MoveRootToY(baseY + bob, deltaTime);

        if (t01 >= 1.0f)
        {
            float yDiff = Mathf.Abs(m_Root.position.y - m_OriginWorldPos.y);
            if (yDiff <= 0.01f)
                return true;

            if (m_Controller != null)
            {
                bool hitBelow = (m_LastMoveFlags & CollisionFlags.Below) != 0;
                if (hitBelow || m_Controller.isGrounded)
                    return true;
            }
            else
            {
                return true;
            }
        }

        return false;
    }

    private void MoveRootToY(float desiredY, float deltaTime)
    {
        Vector3 pos = m_Root.position;
        float deltaY = desiredY - pos.y;

        if (Mathf.Abs(deltaY) <= 0.00001f)
            return;

        float maxSpeed = 20.0f;
        float maxStep = maxSpeed * Mathf.Max(0.001f, deltaTime);
        deltaY = Mathf.Clamp(deltaY, -maxStep, maxStep);

        Vector3 delta = new Vector3(0.0f, deltaY, 0.0f);

        if (m_Controller != null)
        {
            m_LastMoveFlags = m_Controller.Move(delta);
        }
        else
        {
            m_Root.position = pos + delta;
        }
    }

    private float CalcBob(float timer, float freq, float amp)
    {
        if (amp <= 0.00001f || freq <= 0.00001f)
            return 0.0f;

        return Mathf.Sin(timer * freq) * amp;
    }

    private float SmoothStep01(float t01)
    {
        return t01 * t01 * (3f - 2f * t01);
    }

    private void ResetTargetVerticalVelocity()
    {
        if (m_Target == null)
            return;

        PlayerControlMovementSystem pcm = m_Target.GetPlayerControlMovementSystem();
        if (pcm != null)
        {
            pcm.ResetVerticalVelocity();
        }
    }

    //==================================================
    // 持续 Feedback：Start 播放 / End 停止
    //==================================================
    private void PlayHoverLoopFeedback()
    {
        if (m_EffectData == null || m_EffectData.m_BuffFeedbackCreater == null)
            return;

        if (m_EffectData.m_BuffFeedbackCreater.m_CreaterType != FeedbackPlayerCreater.FeedbackPlayerCreaterType.Open)
            return;

        // 防重复
        StopHoverLoopFeedback();

        // 用带回调的版本拿 handle，才能结束时 stop
        m_EffectData.m_BuffFeedbackCreater.PlayFeedbackPlayer(
            m_Target,
            GetAttachNode(), Vector3.zero,
            OnHoverFeedbackCreaterStart,
            OnHoverFeedbackCreaterEnd
        );
    }

    private void OnHoverFeedbackCreaterStart(GenericObjectHandle handle)
    {
        m_HoverFeedbackHandle = handle;
        m_HasHoverFeedbackHandle = true;
    }

    private void OnHoverFeedbackCreaterEnd(GenericObjectHandle handle)
    {
        // 这里一般表示播放完/销毁。持续型通常不会主动End
        // 但如果你的系统会在对象被回收时回调End，这里可同步清理标记
        if (m_HasHoverFeedbackHandle)
        {
            m_HasHoverFeedbackHandle = false;
        }
    }

    private void StopHoverLoopFeedback()
    {
        if (!m_HasHoverFeedbackHandle)
            return;

        // 1) 优先尝试：FeedbackPlayerCreater.StopFeedbackPlayer(GenericObjectHandle)
        FeedbackPlayerCreater creater = m_EffectData != null ? m_EffectData.m_BuffFeedbackCreater : null;
        if (creater != null)
        {
            if (s_StopFeedbackMethod == null)
            {
                Type createrType = creater.GetType();
                s_StopFeedbackMethod = createrType.GetMethod("StopFeedbackPlayer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                    new Type[] { typeof(GenericObjectHandle) }, null);
            }

            if (s_StopFeedbackMethod != null)
            {
                s_StopFeedbackMethod.Invoke(creater, new object[] { m_HoverFeedbackHandle });
                m_HasHoverFeedbackHandle = false;
                return;
            }
        }

        // 2) 如果没有 Stop API：尝试 handle.Release()/Dispose() 兜底
        Type handleType = m_HoverFeedbackHandle.GetType();

        if (s_HandleReleaseMethod == null)
            s_HandleReleaseMethod = handleType.GetMethod("Release", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        if (s_HandleReleaseMethod != null)
        {
            s_HandleReleaseMethod.Invoke(m_HoverFeedbackHandle, null);
            m_HasHoverFeedbackHandle = false;
            return;
        }

        if (s_HandleDisposeMethod == null)
            s_HandleDisposeMethod = handleType.GetMethod("Dispose", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        if (s_HandleDisposeMethod != null)
        {
            s_HandleDisposeMethod.Invoke(m_HoverFeedbackHandle, null);
            m_HasHoverFeedbackHandle = false;
            return;
        }

        // 找不到任何方式就只能清标记（至少不重复stop）
        m_HasHoverFeedbackHandle = false;
    }

    public override void EndBuff()
    {
        // --- NEW: 停止“持续Feedback” ---
        StopHoverLoopFeedback();

        if (m_Target != null && m_HasBlockedMove)
        {
            m_Target.GetActionAbilitySystem().Apply(
                (int)ActionAbilitySystem.AbilityAction.Move,
                ActionAbilitySystem.AbilityOp.Unblock);
            m_HasBlockedMove = false;
        }

        ResetTargetVerticalVelocity();

        base.EndBuff();
    }
}
