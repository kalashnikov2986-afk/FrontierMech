using UnityEngine;

//-----------------------------------
// ActionEnterVehicleTask
// 让当前控制者尝试进入指定 UnitCore 载具
//-----------------------------------
public class ActionEnterVehicleTask : ActionBase
{
    public UnitCore m_UnitCore;
    public string m_VehicleName;
    private bool m_bWait = false;

    public override void StartExecute(ConditionBase condition)
    {
        UnitCore uc = m_UnitCore;
        if (uc == null)
        {
            Transform node = LevelUnitManager.Instance.GetRootNode().Find(m_VehicleName);
            if (node) uc = node.GetComponent<UnitCore>();
        }
        if (uc)
        {
            if (LevelUnitManager.Instance.GetCurrentControl() == uc)
                return;

            VehicleSystem vehicle = uc.GetVehicleSystem();
            if (vehicle != null)
            {
                UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
                PilotSystem pilot = player.GetPilotSystem();
                if (pilot != null)
                {
                    pilot.TryExit();
                    pilot.TryEnter(uc);
                }
            }
        }
        m_bWait = true;
    }

    public override bool IsComplete() { return !m_bWait; }
    public override void UpdateExecute() { if (m_bWait) m_bWait = false; }
    public override void EndExecute() { }
}
