using UnityEngine;

//-----------------------------------
// SkillRuntimeChargerCharge
//-----------------------------------
public class SkillRuntimeChargerCharge : SkillRuntime
{
    private bool m_bChargeStarted = false;

    public SkillRuntimeChargerCharge(SkillSystem skillSys, SkillData data)
        : base(skillSys, data)
    {
    }

    protected override void OnSubClassStart()
    {
        m_bChargeStarted = false;
    }

    protected override void OnSubClassUpdate(float dt)
    {
        if (m_bChargeStarted)
            return;

        // 等到“动画延迟点”再真正启动冲撞（更接近你旧逻辑：动画 -> 冲撞）
        if (m_Timer < m_SkillData.m_AnimDelay)
            return;

        UnitCore uc = m_UnitCore;
        if (uc == null)
            return;

        Vector3 dir = uc.GetBasicSystem().GetVelocity();
        dir = Utility.PlaneDirection(dir);

        if (dir.sqrMagnitude > 1e-6f)
        {
            uc.GetChargeSystem().StartCharge(dir.normalized);
        }
        else
        {
            // 没速度：对齐相机朝向再冲
            //PlayerControlMovementSystem pcm = uc.GetPlayerControlMovementSystem();
            //if (pcm != null)
            //    pcm.SnapFacingToCameraYawImmediate();

            Vector3 forward = uc.transform.forward;
            forward.y = 0.0f;
            if (forward.sqrMagnitude < 1e-6f)
                forward = Vector3.forward;

            uc.GetChargeSystem().StartCharge(forward.normalized);
        }

        m_bChargeStarted = true;
    }

    protected override void OnSubClassStop()
    {
        // 这里通常不需要额外处理：冲撞停止如果有独立接口可在此调用
        // 例如：m_UnitCore.GetChargeSystem().StopCharge();
        //m_bChargeStarted = false;

        UnitCore uc = m_UnitCore;
        if (uc != null && uc.GetChargeSystem() != null)
        {
            // 你项目若有 StopCharge/EndCharge，优先用它：
            // uc.GetChargeSystem().StopCharge();

            // 没有就用你已有的“退出悬浮/冲刺态”类接口做兜底
            uc.GetChargeSystem().StartHovering(false);
        }

        m_bChargeStarted = false;
    }
}
