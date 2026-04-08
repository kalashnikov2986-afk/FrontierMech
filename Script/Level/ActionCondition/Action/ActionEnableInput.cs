using UnityEngine;

//-----------------------------------
// ActionEnableControl
// 设置玩家控制开关（旋转/射击与移动）
//-----------------------------------
public class ActionEnableInput : ActionBase
{
    public bool m_bEnableInput;
    public GameMain.LockLevel m_LockLevel;
    public override void StartExecute(ConditionBase condition)
    {
        GameMain.Instance.RequestBlockInput(m_bEnableInput, m_LockLevel);
        //LevelCombatLevelManager.Instance.m_LevelCombatPlayerControl.EnableControl(m_bRotate, m_bFireAndMovement);
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
