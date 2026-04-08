using System;
//-----------------------------------
//任务事件总线
//例：拾取资源、击杀目标、清场、机关激活等，从这里广播给对应目标更新进度。
//使用方式：场景/系统中触发对应 Raise* 方法；在各 ObjectiveRuntime 内按需订阅。
//-----------------------------------
public static class MissionEventBus
{
    //public static Action<string, int> OnResourceCollected; // (resId, count)
    //public static Action<string> OnTargetKilled;           // (targetId)
    //public static Action OnAllEnemiesCleared;
    //public static Action OnSwitchActivated;

    // 任务 UI 事件
    public static event Action<ObjectiveRuntime> OnObjectiveCreated;
    public static event Action<ObjectiveRuntime> OnObjectiveStarted;
    public static event Action<ObjectiveRuntime> OnObjectiveCompleted;
    public static event Action<ObjectiveRuntime> OnObjectiveFailed;
    public static event Action<ObjectiveRuntime> OnObjectiveUpdate;
    //public static void RaiseResourceCollected(string resId, int count) => OnResourceCollected?.Invoke(resId, count);
    //public static void RaiseTargetKilled(string id) => OnTargetKilled?.Invoke(id);
    //public static void RaiseAllEnemiesCleared() => OnAllEnemiesCleared?.Invoke();
    //public static void RaiseSwitchActivated() => OnSwitchActivated?.Invoke();

    public static void RaiseObjectiveCreated(ObjectiveRuntime obj) => OnObjectiveCreated?.Invoke(obj);

    // 供运行时调用的触发器
    public static void RaiseObjectiveStarted(ObjectiveRuntime obj) => OnObjectiveStarted?.Invoke(obj);
    //public static void RaiseObjectiveProgress(ObjectiveRuntime obj, float cur, float max) => OnObjectiveProgress?.Invoke(obj, cur, max);
    public static void RaiseObjectiveCompleted(ObjectiveRuntime obj) => OnObjectiveCompleted?.Invoke(obj);
    public static void RaiseObjectiveFailed(ObjectiveRuntime obj) => OnObjectiveFailed?.Invoke(obj);
    public static void RaiseObjectiveUpdate(ObjectiveRuntime obj) => OnObjectiveUpdate?.Invoke(obj);
}
