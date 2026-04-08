using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//-------------------------------
// 战斗关卡阶段基类
//-------------------------------
public abstract class CombatLevelPhase
{
    // 阶段枚举
    public enum Phase
    {
        None,           // 无阶段
        //TacticalPhase,  // 战术阶段
        GamePlayPhase,  // 游戏阶段
        FinishPhase     // 结束阶段
    }

    public CombatLevelPhase() { }

    // 阶段入口逻辑（需在子类中实现）
    public abstract void EnterPhase(float blackTime, float fadeTime);

    // 阶段更新逻辑（需在子类中实现）
    public abstract void UpdatePhase();

    // 阶段退出逻辑（需在子类中实现）
    public abstract void ExitPhase();

    // 获取当前阶段类型（需在子类中实现）
    public abstract Phase GetPhase();
}
