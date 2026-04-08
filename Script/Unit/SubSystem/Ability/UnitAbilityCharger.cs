using UnityEngine;
//-----------------------------------------
//  UnitAbilityCharger
//-----------------------------------------
public class UnitAbilityCharger : AbilitySystemBase
{
    protected override void OnControllerInput(CustomEventData eventData)
    {
        if (!GameMain.Instance.IsInputEnable())
            return;
        ControllerInputEventData evt = (ControllerInputEventData)eventData;

        // 只处理按下帧
        if((evt.primaryButton == GlobalInputManager.CtrlButton.Q_KEY
            || evt.primaryButton == GlobalInputManager.CtrlButton.E_KEY
            || evt.primaryButton == GlobalInputManager.CtrlButton.V_KEY) && evt.bDown == 1)
        {
            m_UnitCore.GetSkillSystem().TryCastHotkey(evt.primaryButton, null);
        }

        //SHIFT键：冲刺
        if (evt.primaryButton == GlobalInputManager.CtrlButton.SHIFT_KEY && evt.bDown == 1)
        {
            Vector3 dir = GetUnitCore().GetBasicSystem().GetVelocity();
            dir = Utility.PlaneDirection(dir);
            if (dir.magnitude > 0)
            {
                m_UnitCore.GetChargeSystem().StartDash(dir);
                //m_UnitCore.GetChargeSystem().ReadyForHovering();
            }
            else
            {
                m_UnitCore.GetPlayerControlMovementSystem().SnapFacingToCameraYawImmediate();
                dir = GetUnitCore().transform.forward;
                m_UnitCore.GetChargeSystem().StartDash(dir);
                //m_UnitCore.GetChargeSystem().ReadyForHovering();
            }
        }
        if (evt.primaryButton == GlobalInputManager.CtrlButton.SHIFT_KEY && evt.bDown == 0)
        {
            m_UnitCore.GetChargeSystem().StartHovering(false);
        }
    }
}
