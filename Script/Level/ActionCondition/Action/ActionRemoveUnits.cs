using UnityEngine;

//-----------------------------------
// ActionRemoveUnits
// 根据名称查找并移除一组 UnitCore
//-----------------------------------
public class ActionRemoveUnits : ActionBase
{
    public string[] ObjectsUniqueName;
    public bool m_bPlayFeedback;

    public override void StartExecute(ConditionBase condition)
    {
        for (int i = 0; i < ObjectsUniqueName.Length; i++)
        {
            UnitCore uc = null;
            Transform node = LevelUnitManager.Instance.GetRootNode().Find(ObjectsUniqueName[i]);
            if (node) uc = node.GetComponent<UnitCore>();
            if (uc) uc.GetBasicSystem().Dead(m_bPlayFeedback, true);
        }
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
