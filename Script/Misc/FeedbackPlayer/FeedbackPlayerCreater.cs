using System;
using UnityEngine;

//--------------------------------
//反馈播放组件参数
//--------------------------------
[Serializable]
public class FeedbackPlayerCreater
{
    public enum FeedbackPlayerCreaterType
    {
        None,
        Open,
    }
    public FeedbackPlayerCreaterType m_CreaterType = FeedbackPlayerCreaterType.None;
    [GenericObjectDropdown(GenericPoolingManager.GenericType.Feedback)] 
    public string m_ResName;
    public float m_DelayTime = 0;
    public float m_Scale = 1.0f;
    public bool m_bBind = false;
    public float m_Duration = 1.0f;//-1表示跟随特效

    public void PlayFeedbackPlayer(UnitCore uc, Transform parentNode, Vector3 localPos, Action<GenericObjectHandle> createCB = null, Action<GenericObjectHandle> endCB = null)
    {
        if(m_DelayTime > 0)
        {
            GameMain.Instance.StartDelayedTimeCall_P5(m_DelayTime, PlayFeedbackPlayerInner, uc, parentNode, localPos, createCB, endCB);
        }
        else
        {
            PlayFeedbackPlayerInner(uc, parentNode, localPos, createCB, endCB);
        }
    }

    private void PlayFeedbackPlayerInner(UnitCore uc, Transform parentNode, Vector3 localPos, Action<GenericObjectHandle> createCB, Action<GenericObjectHandle> endCB)
    {
        //if (uc && !uc.GetBasicSystem().CanAttack())
        //    return;
        if (string.IsNullOrEmpty(m_ResName) || m_ResName == "None")
            return;
        GenericObjectHandle feedbackObj = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Feedback, m_ResName);
        if (feedbackObj == null)
            return;
        feedbackObj.SetActive(true);
        FeedbackPlayer fbPlayer = feedbackObj.GetComponent<FeedbackPlayer>();
        fbPlayer.transform.parent = parentNode;
        fbPlayer.transform.localPosition = localPos;
        fbPlayer.transform.localRotation = Quaternion.identity;

        bool controlledByPlayer = false;
        if (uc != null)
        {
            controlledByPlayer = uc.GetBasicSystem().IsControlledByPlayer();
            uc.GetFeedbackSystem().AddFeedbackPlayer(fbPlayer);
        }
        if(parentNode)
        {
            fbPlayer.PlayFeedback(new FeedbackParam()
            {
                m_Point = parentNode.position,
                m_bHasPoint = true,
                m_ShooterToTargetDirection = parentNode.forward,
                m_bDirection = true,
                m_bIsPlayerControl = controlledByPlayer,
                m_bIntensity = true,
                m_Intensity = m_Scale,
                m_bBind = m_bBind,
                m_bDuration = m_Duration <= 0 ? false : true,
                m_Duration = m_Duration,
                m_bIsHitByPlayer = true
            }, () =>
            {
                endCB?.Invoke(feedbackObj);
                if (uc != null)
                    uc.GetFeedbackSystem().RemoveFeedbackPlayer(fbPlayer);
                else
                    GenericPoolingManager.Instance.RecycleItem(feedbackObj);
            });
        }
        else
        {
            fbPlayer.PlayFeedback(new FeedbackParam()
            {
                m_Point = Vector3.zero,
                m_bHasPoint = false,
                m_ShooterToTargetDirection = Vector3.forward,
                m_bDirection = false,
                m_bIsPlayerControl = controlledByPlayer,
                m_bIntensity = true,
                m_Intensity = m_Scale,
                m_bBind = m_bBind,
                m_bDuration = m_Duration <= 0 ? false : true,
                m_Duration = m_Duration,
                m_bIsHitByPlayer = true
            }, () =>
            {
                endCB?.Invoke(feedbackObj);
                if (uc != null)
                    uc.GetFeedbackSystem().RemoveFeedbackPlayer(fbPlayer);
                else
                    GenericPoolingManager.Instance.RecycleItem(feedbackObj);
            });
        }
        createCB?.Invoke(feedbackObj);
    }
}
