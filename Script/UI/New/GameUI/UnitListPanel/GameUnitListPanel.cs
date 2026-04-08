using System.Collections.Generic;
using UnityEngine;

public class GameUnitListPanel : GenericPanelBase
{
    [SerializeField]
    private List<GenericItemUI> m_Turrets;
    [SerializeField]
    private GenericItemUI m_Mech;

    [SerializeField]
    private Sprite m_EmptyIcon;
    public void UpdateIcon()
    {
        UnitCore cur = LevelUnitManager.Instance.GetCurrentControl();
        for (int i = 0; i < m_Turrets.Count; i++)
        {
            UnitCore turret = LevelUnitManager.Instance.GetTurret(i);
            if (turret != null)
            {
                TowerSystem towerSys = turret.GetTowerSystem();
                if (towerSys != null)
                {
                    LootDataInstance ldi = turret.GetLootBindSystem().GetMechDataInstance();
                    Sprite sp = ldi.GetStaticData().GetIcon();
                    m_Turrets[i].SetIcon(sp);
                    if (cur == turret)
                    {
                        m_Turrets[i].SetHighlight(true);
                    }
                    else
                    {
                        m_Turrets[i].SetHighlight(false);
                    }
                }
            }
            else
            {
                m_Turrets[i].SetIcon(m_EmptyIcon);
            }
        }

        UnitCore mech = LevelUnitManager.Instance.GetWanderMech();
        if(cur == mech)
        {
            m_Mech.SetHighlight(true);
        }
        else
        {
            m_Mech.SetHighlight(false);
        }

       
    }
}
