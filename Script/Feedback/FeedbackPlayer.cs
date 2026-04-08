using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FeedbackParam
{
    public Vector3 m_Point;
    public bool m_bHasPoint = false;
    public Vector3 m_ShooterToTargetDirection;
    public bool m_bDirection = false;
    public float m_Intensity = 1.0f;
    public bool m_bIntensity = false;
    public int m_ValueInt;
    public bool m_bValueInt = false;
    public GameConstants.DamageType m_DamageType = GameConstants.DamageType.Normal;
    public bool m_bIsPlayerControl = false;
    public bool m_bIsHitByPlayer = false;
    public bool m_bBind = false;
    public bool m_bDuration = false;
    public float m_Duration = 0;
}
[Serializable]
public class FeedbackEntry
{
    public string m_Key;
    public FeedbackPlayer m_Player;
}
public class FeedbackPlayer : MonoBehaviour
{
    private float m_Timer;
    public List<FeedbackBase> m_Feedbacks;
    [SerializeField] 
    private bool m_bCoroutineStart = false;
    public Action m_PlayEndCallback;
    bool m_bPlaying = false;
    [SerializeField]
    bool m_bLoop = false;
    private FeedbackParam m_Param;
    [SerializeField]
    private bool m_bOnlyPlayerControlPlay = false;
    [SerializeField]
    private bool m_bOnlyPlayerNotControlPlay = false;
    [SerializeField]
    private float m_Duration = 0;
    private float m_CurDuration = 0;
    private float GetDuration()
    {
        m_CurDuration = m_Duration;
        if(!m_Param.m_bDuration)
        {
            for (int i = 0; i < m_Feedbacks.Count; ++i)
            {
                if (m_Feedbacks[i] != null)
                {
                    m_CurDuration = Mathf.Max(m_CurDuration, m_Feedbacks[i].GetDuration() + m_Feedbacks[i].GetStartDelay());
                }
            }
        }
        else
        {
            m_CurDuration = m_Param.m_Duration;
        }
        return m_CurDuration;
    }
    public void PlayFeedback(FeedbackParam param, Action playEndCallback = null)
    {
        m_Param = param;
        GetDuration();
        if (m_bOnlyPlayerControlPlay && !param.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && param.m_bIsPlayerControl)
            return;
        m_Timer = 0;
        m_PlayEndCallback = playEndCallback;
        if (m_bCoroutineStart)
            StartCoroutine(PlayWithParamsCoroutine(param));
        else
        {
            for (int i = 0; i < m_Feedbacks.Count; ++i)
            {
                if(m_Feedbacks[i] != null)
                {
                    m_Feedbacks[i].SetParams(param, this);
                    m_Feedbacks[i].StartFeedback();
                }
            }
        }
        m_bPlaying = true;
    }
    public IEnumerator PlayWithParamsCoroutine(FeedbackParam param)
    {
        for (int i = 0; i < m_Feedbacks.Count; ++i)
        {
            if (m_Feedbacks[i] != null)
            {
                m_Feedbacks[i].SetParams(param, this);
                m_Feedbacks[i].StartFeedback();
            }
            yield return null;
        }
    }

    public IEnumerator StartFeedback()
    {
        for (int i = 0; i < m_Feedbacks.Count; ++i)
        {
            if (m_Feedbacks[i] != null)
            {
                m_Feedbacks[i].StartFeedback();
            }
            yield return null;
        }
    }

    public void Stop()
    {
        for (int i = 0; i < m_Feedbacks.Count; ++i)
        {
            if(m_Feedbacks[i] == null)
            {
                Debug.LogError("m_Feedback null" + transform.parent.name + " / " + i);
            }
            if(m_Feedbacks[i] != null)
                m_Feedbacks[i].StopFeedback();
        }
        m_bPlaying = false;
        if (m_PlayEndCallback != null)
        {
            m_PlayEndCallback.Invoke();
            m_PlayEndCallback = null;
        }
    }
    public bool IsPlaying()
    {
        return m_bPlaying;
    }
    protected void Update()
    {
        if(m_bPlaying)
        {
            bool bAllFinish = true;
            m_Timer += Time.deltaTime;
            for (int i = 0; i < m_Feedbacks.Count; ++i)
            {

                if(m_Feedbacks[i] != null)
                {
                    m_Feedbacks[i].UpdateFeedback(Time.deltaTime);
                    if (m_Timer < m_CurDuration)
                        bAllFinish = false;
                }
                
            }
            if(bAllFinish && !m_bLoop)
            {
                //Stop();
                ///*
                m_bPlaying = false;
                if(m_PlayEndCallback != null)
                {
                    m_PlayEndCallback.Invoke();
                    m_PlayEndCallback = null;
                }
                //*/
            }
            else if(bAllFinish && m_bLoop)
            {
                m_Timer = 0;
                for (int i = 0; i < m_Feedbacks.Count; ++i)
                {
                    if (m_Feedbacks[i] != null)
                    {
                        m_Feedbacks[i].SetParams(m_Param, this);
                        m_Feedbacks[i].StartFeedback();
                    }
                }
            }
        }
    }
}

[Serializable]
public class FeedbackDictionary
{
    [Header("通用索引化反馈列表")]
    [SerializeField] private List<FeedbackEntry> m_GenericFeedbackEntries = new List<FeedbackEntry>();
    private Dictionary<string, FeedbackPlayer> m_GenericFeedbackMap;
    public void RebuildGenericFeedbackMapDictionary()
    {
        if (m_GenericFeedbackMap == null)
        {
            m_GenericFeedbackMap = new Dictionary<string, FeedbackPlayer>();
        }
        else
        {
            m_GenericFeedbackMap.Clear();
        }

        if (m_GenericFeedbackMap == null)
        {
            return;
        }

        for (int i = 0; i < m_GenericFeedbackEntries.Count; i++)
        {
            FeedbackEntry entry = m_GenericFeedbackEntries[i];
            if (entry == null)
            {
                continue;
            }

            string key = entry.m_Key;
            FeedbackPlayer player = entry.m_Player;

            if (string.IsNullOrEmpty(key))
            {
                Debug.LogWarning($"发现空 Key（索引 {i}）。已忽略。");
                continue;
            }

            if (player == null)
            {
                Debug.LogWarning($"发现 Key='{key}' 的 FeedbackPlayer 为空。已忽略。");
                continue;
            }

            if (m_GenericFeedbackMap.ContainsKey(key))
            {
                Debug.LogWarning($"检测到重复 Key='{key}'（后者已忽略）。");
                continue;
            }

            m_GenericFeedbackMap.Add(key, player);
        }
    }
    public FeedbackPlayer GetGenericFeedbackPlayer(string key)
    {
        FeedbackPlayer player;
        if (m_GenericFeedbackMap.TryGetValue(key, out player))
        {
            return player;
        }
        Debug.LogWarning($"未找到 Key='{key}' 的 FeedbackPlayer。");
        return null;
    }
}