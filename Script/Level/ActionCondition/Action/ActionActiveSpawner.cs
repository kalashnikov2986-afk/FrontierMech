using System.Collections.Generic;
using UnityEngine;

/*
//-----------------------------------
// ActionActiveSpawner
// 触发时让若干 TeamSpawner 执行 Spawn
//-----------------------------------
public class ActionActiveSpawner : ActionBase
{
    public TeamSpawner[] m_Spawners;

    // 开始：逐个调用 Spawn
    public override void StartExecute(ConditionBase condition)
    {
        for (int i = 0; i < m_Spawners.Length; i++)
        {
            m_Spawners[i].Spawn();
        }
    }

    // 该动作为一次性，立即完成
    public override bool IsComplete()
    {
        return true;
    }

    // 执行中：无
    public override void UpdateExecute() { }

    // 结束：无
    public override void EndExecute() { }
}
*/