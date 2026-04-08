using UnityEngine;

//-----------------------------------
// TaskEffectUnlockSystem (示例：解锁升级系统模块)
//-----------------------------------
[CreateAssetMenu(fileName = "TaskEffect_UnlockSystem_", menuName = "ScriptableObjects/Task/Effects/UnlockSystem")]
public class TaskEffectUnlockSystem : TaskEffectBase
{
    public UpgradableSystemType m_SystemType;

    public override void Apply(TaskContext ctx)
    {
        UpgradableSystemModule module =
            GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(m_SystemType);

        if (module != null)
            module.SetStatus(UpgradableSystemModule.SystemStatus.Unlocked);
    }
}