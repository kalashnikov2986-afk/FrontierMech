using UnityEngine;
//-----------------------------------------
//  AbilitySystemScout
//-----------------------------------------
public class AbilitySystemScout : AbilitySystemBase
{
    protected override void OnControllerInput(CustomEventData eventData)
    {
        if (!GameMain.Instance.IsInputEnable())
            return;
        ControllerInputEventData evt = (ControllerInputEventData)eventData;
        // 只处理按下帧
        if ((evt.primaryButton == GlobalInputManager.CtrlButton.Q_KEY
            || evt.primaryButton == GlobalInputManager.CtrlButton.E_KEY
            || evt.primaryButton == GlobalInputManager.CtrlButton.V_KEY
            || evt.primaryButton == GlobalInputManager.CtrlButton.H_KEY) && evt.bDown == 1)
        {
            m_UnitCore.GetSkillSystem().TryCastHotkey(evt.primaryButton, null);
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
                m_UnitCore.GetPlayerControlMovementSystem().SnapFacingToCameraYawImmediate();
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
