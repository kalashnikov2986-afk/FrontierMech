using UnityEngine;

//-----------------------------------
// AnimSpeedCurveSMB
// - 挂到某个 Animator State 上
// - 用 AnimationCurve(0..1 -> speedMul) 驱动该 State 的速度倍率参数
//-----------------------------------
public class AnimSpeedCurveSMB : StateMachineBehaviour
{
    [Header("Animator Float Parameter Name (Speed Multiplier)")]
    public string m_SpeedMulParam = "AnimSpeedMul";

    [Header("Speed Curve: x=normalizedTime(0..1), y=speed multiplier")]
    public AnimationCurve m_SpeedCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f);

    [Header("Options")]
    public bool m_bIgnoreDuringTransition = true;   // 过渡时不改（避免影响别的 State）
    public bool m_bLoopUseFraction = true;          // 循环动画用小数部分当 0..1

    [Header("Clamp")]
    public float m_MinMul = 0.05f;
    public float m_MaxMul = 3.0f;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // 进入时先归一（可选）
        animator.SetFloat(m_SpeedMulParam, 1f);
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (m_bIgnoreDuringTransition)
        {
            if (animator.IsInTransition(layerIndex))
            {
                return;
            }
        }

        // normalizedTime：整数=循环次数，小数=当前循环进度(0..1):contentReference[oaicite:3]{index=3}
        float t = stateInfo.normalizedTime;

        if (m_bLoopUseFraction)
        {
            t = t - Mathf.Floor(t); // 取小数部分，映射到 0..1
        }
        else
        {
            // 非循环：如果跑到 >1，就当 1（保持曲线末端值）
            t = Mathf.Clamp01(t);
        }

        float mul = m_SpeedCurve.Evaluate(t);
        mul = Mathf.Clamp(mul, m_MinMul, m_MaxMul);

        animator.SetFloat(m_SpeedMulParam, mul);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // 退出时恢复，避免影响后续状态
        animator.SetFloat(m_SpeedMulParam, 1f);
    }
}
