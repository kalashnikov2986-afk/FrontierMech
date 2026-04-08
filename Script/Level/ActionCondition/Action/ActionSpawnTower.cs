using UnityEngine;

//-----------------------------------
// ActionSpawnTower
// 生成炮塔（指定位置或插槽）
//-----------------------------------
/*
public class ActionSpawnTower : ActionBase
{
    public Transform m_Pos;
    public TowerTypeId m_TowerTypeID;
    public int m_Level;
    public string m_TowerName;
    private bool m_bWait = false;
    public TacticalSlot m_Slot;

    public override void StartExecute(ConditionBase condition)
    {
        UnitCore uc = null;
        if (!m_Slot)
            uc = LevelCombatLevelManager.Instance.m_LevelCombatBuild.BuildTowerByType(m_TowerTypeID, m_Level, m_Pos.position, m_Pos.rotation);
        else
            uc = LevelCombatLevelManager.Instance.m_LevelCombatBuild.BuildTowerOnSlot(m_TowerTypeID, m_Level, m_Slot);

        uc.name = m_TowerName;
        m_bWait = true;
    }

    public override bool IsComplete() { return !m_bWait; }
    public override void UpdateExecute() { if (m_bWait) m_bWait = false; }
    public override void EndExecute() { }
}

*/