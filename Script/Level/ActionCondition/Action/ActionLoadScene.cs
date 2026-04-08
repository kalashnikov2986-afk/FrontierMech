using UnityEngine;

//-----------------------------------
// ActionLoadScene
// 加载指定场景
//-----------------------------------
public class ActionLoadScene : ActionBase
{
    public string m_SceneName;

    public override void StartExecute(ConditionBase condition)
    {
        if (!string.IsNullOrEmpty(m_SceneName))
            GameMain.Instance.LoadScene(m_SceneName);
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
