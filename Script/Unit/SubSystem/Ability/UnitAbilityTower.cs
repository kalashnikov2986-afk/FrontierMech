using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------------
//  AbilitySystemTower
//-----------------------------------------
public class AbilitySystemTower : AbilitySystemBase
{
    protected override void OnInitialize()
    {

    }

    protected override void OnUninitialize()
    {

    }

    protected override void OnControllerInput(CustomEventData eventData)
    {
        if (!GameMain.Instance.IsInputEnable())
            return;
        ControllerInputEventData evt = (ControllerInputEventData)eventData;
 
        if (evt.primaryButton == GlobalInputManager.CtrlButton.RMB)
        {
            if (evt.bDown == 1 || evt.bDown == 0)
            {
                LevelCameraManager.Instance.Aim(GlobalInputManager.Instance.m_RightMouseButtonValue, GameConstants.m_AimingFOV);
            }
        }
        // 只处理按下帧
        if ((evt.primaryButton == GlobalInputManager.CtrlButton.Q_KEY
            || evt.primaryButton == GlobalInputManager.CtrlButton.E_KEY
            || evt.primaryButton == GlobalInputManager.CtrlButton.V_KEY) && evt.bDown == 1)
        {
            m_UnitCore.GetProxyUnitCore().GetSkillSystem().TryCastHotkey(evt.primaryButton, null);
        }
    }
}
