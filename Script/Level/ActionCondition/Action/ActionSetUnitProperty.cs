using UnityEngine;
using System.Collections.Generic;

//-----------------------------------
// ActionSetUnitProperty
// 批量设置单位HP/护盾倍率与是否无敌
//-----------------------------------
public class ActionSetUnitProperty : ActionBase
{
    public List<UnitCore> m_Units;
    public string[] ObjectsUniqueName;
    public float m_HPRate = 1.0f;
    public float m_ShieldRate = 1.0f;
    public bool m_bInmortal = false;

    public override void StartExecute(ConditionBase condition)
    {
        GameMain.Instance.StartDelayedCall(1, () =>
        {
            for (int i = 0; i < m_Units.Count; i++)
            {
                //m_Units[i].GetBasicSystem().SetHPRate(m_HPRate);
                //m_Units[i].GetBasicSystem().SetShieldRate(m_ShieldRate);
                //m_Units[i].GetBasicSystem().SetInmortal(m_bInmortal);
            }

            for (int i = 0; i < ObjectsUniqueName.Length; i++)
            {
                Transform node = LevelUnitManager.Instance.GetRootNode().Find(ObjectsUniqueName[i]);
                if (node != null)
                {
                    UnitCore uc = node.GetComponent<UnitCore>();
                    if (uc != null)
                    {
                        //uc.GetBasicSystem().SetHPRate(m_HPRate);
                        //uc.GetBasicSystem().SetShieldRate(m_ShieldRate);
                        //uc.GetBasicSystem().SetInmortal(m_bInmortal);
                    }
                }
            }
        });
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
