using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ActionPlayFeedback
// 播放一组反馈（特效/音效等）
//-----------------------------------
public class ActionPlayFeedback : ActionBase
{
    public List<FeedbackPlayer> m_Feedbacks;

    public override void StartExecute(ConditionBase condition)
    {
        for (int i = 0; i < m_Feedbacks.Count; ++i)
            m_Feedbacks[i].PlayFeedback(new FeedbackParam());
    }

    public override void UpdateExecute() { }
    public override bool IsComplete() { return true; }
    public override void EndExecute() { }
}
