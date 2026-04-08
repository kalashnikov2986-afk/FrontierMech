using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ActionActiveObject
// 触发时激活/隐藏一组对象（直接引用或按名称查找）
//-----------------------------------
public class ActionActiveObject : ActionBase
{
    public GameObject[] Objects;
    public string[] ObjectsUniqueName;
    public bool bState;

    // 开始：批量 SetActive；支持按名称查找
    public override void StartExecute(ConditionBase condition)
    {
        for (int i = 0; i < Objects.Length; i++)
        {
            Objects[i].SetActive(bState);
        }
        for (int i = 0; i < ObjectsUniqueName.Length; i++)
        {
            GameObject obj = GameObject.Find(ObjectsUniqueName[i]);
            if (obj)
            {
                obj.SetActive(bState);
            }
        }
    }

    // 一次性动作，立即完成
    public override bool IsComplete()
    {
        return true;
    }

    // 执行中：无
    public override void UpdateExecute() { }

    // 结束：无
    public override void EndExecute() { }
}
