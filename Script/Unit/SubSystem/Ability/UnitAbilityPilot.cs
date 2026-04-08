using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------------
//  AbilitySystemScout
//-----------------------------------------
public class AbilitySystemPilot : AbilitySystemBase
{
    protected override void OnInitialize()
    {

    }

    protected override void OnUninitialize()
    {

    }

    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetSkillSystem().AddIconSkill("MechScoutLaserBeam");
        m_UnitCore.GetSkillSystem().AddIconSkill("MechScoutAutoAimSkill");
    }
    protected override void OnControllerInput(CustomEventData eventData)
    {
        if (!GameMain.Instance.IsInputEnable())
            return;
        ControllerInputEventData evt = (ControllerInputEventData)eventData;
        // E键：技能
        if (evt.primaryButton == GlobalInputManager.CtrlButton.E_KEY && evt.bDown == 1)
        {

        }
        // V键：终极技能
        if (evt.primaryButton == GlobalInputManager.CtrlButton.V_KEY && evt.bDown == 1)
        {
            SkillRuntime skill = m_UnitCore.GetSkillSystem().GetSkill("MechScoutLaserBeam");
            if (m_UnitCore.GetSkillSystem().SkillSystemCanUseSkill(skill))
            {
                m_UnitCore.GetSkillSystem().UseSkill(skill, () =>{},
                (sk) =>
                {
                    sk.m_Pos = LevelCameraManager.Instance.GetCameraCenterPt(out bool bValide);
                }, LevelCameraManager.Instance.GetCameraCenterPt(out bool bValide));
            }
                
        }
        // Q键：触发装备1技能
        if (evt.primaryButton == GlobalInputManager.CtrlButton.Q_KEY && evt.bDown == 1)
        {
            SkillRuntime skill = m_UnitCore.GetSkillSystem().GetSkill("MechScoutAutoAimSkill");
            if(m_UnitCore.GetSkillSystem().SkillSystemCanUseSkill(skill))
            {
                m_UnitCore.GetSkillSystem().UseSkill(skill, () =>
                {
                    //GoToMainSkill();
                }, m_UnitCore, m_UnitCore.GetCombatSystem().GetDefaultDamageTarget());
            }
            
        }
        
        if (evt.primaryButton == GlobalInputManager.CtrlButton.RMB)
        {
            if (evt.bDown == 1 || evt.bDown == 0)
            {
                LevelCameraManager.Instance.Aim(GlobalInputManager.Instance.m_RightMouseButtonValue, GameConstants.m_AimingFOV);
            }
        }
        
        //SPACE键：冲刺
        if (evt.primaryButton == GlobalInputManager.CtrlButton.SHIFT_KEY && evt.bDown == 1)
        {
            Vector3 dir = m_UnitCore.GetBasicSystem().GetVelocity();
            dir = Utility.PlaneDirection(dir);
            if (dir.magnitude > 0)
            {
                m_UnitCore.GetChargeSystem().StartDash(dir);
                m_UnitCore.GetChargeSystem().ReadyForHovering();
            }
            else
            {
                dir = GetUnitCore().transform.forward;
                m_UnitCore.GetChargeSystem().StartDash(dir);
                m_UnitCore.GetChargeSystem().ReadyForHovering();
            }
        }
        if (evt.primaryButton == GlobalInputManager.CtrlButton.SHIFT_KEY && evt.bDown == 0)
        {
            m_UnitCore.GetChargeSystem().StartHovering(false);
        }
    }

}
