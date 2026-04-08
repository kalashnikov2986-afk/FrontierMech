//-----------------------------------
// TaskEffectBase
//-----------------------------------
using UnityEngine;

public struct TaskContext
{
    public PlayerProfileRuntime m_Profile;
}

public abstract class TaskEffectBase : ScriptableObject
{
    public abstract void Apply(TaskContext ctx);
}
