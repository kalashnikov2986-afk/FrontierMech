using System;

/// <summary>
/// 这里提供一个极简的“任务信号”占位工具：
/// - 真正项目中请替换为你的战斗系统/事件总线/黑板的查询接口；
/// - 也可以由 MissionManager 在关卡开始时注册这些委托。
/// </summary>
public static class MissionSignals
{
    // 【示例】是否清空当前波/段所有敌人（请替换为真实逻辑）
    public static Func<bool> AreAllEnemiesCleared = () => false;

    // 【示例】特定目标是否死亡（请替换为真实逻辑）
    public static Func<string, bool> IsTargetDead = (id) => false;
}
