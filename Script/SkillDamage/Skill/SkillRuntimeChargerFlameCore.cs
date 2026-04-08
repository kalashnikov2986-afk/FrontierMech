using UnityEngine;

//-----------------------------------
// SkillRuntimeChargerFlameCore
//-----------------------------------
public class SkillRuntimeChargerFlameCore : SkillRuntime
{
    public SkillRuntimeChargerFlameCore(SkillSystem skillSys, SkillData data)
        : base(skillSys, data)
    {
    }

    protected override void OnSubClassStart()
    {
        UnitCore uc = m_UnitCore;
        if (uc == null)
            return;

        //PlayerControlMovementSystem pcm = uc.GetPlayerControlMovementSystem();
        //if (pcm != null)
        //{
            // 与你旧 UnitAbilityCharger 的 V 键逻辑一致：先对齐相机Yaw
        //    pcm.SnapFacingToCameraYawImmediate();
        //}
    }

    protected override void OnSubClassUpdate(float dt)
    {
        // FlameCore 你如果有“蓄力中锁定朝向/禁用某些输入”等需求，放这里
    }

    protected override void OnSubClassStop()
    {
        // FlameCore 若需要结束时复位（比如解除锁定/恢复移动），放这里
    }
}
