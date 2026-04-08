using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
//任务运行时上下文：统一收拢关卡内所需的对象与回调，解耦具体系统
//-----------------------------------
public class MissionRuntimeContext
{
    //世界对象与关键点
    public GameObject m_Train;           // 列车对象（自带生命/移动等系统）
    public GameObject m_Mech;            // 机甲对象（采集/交互）
    public Transform m_Destination;     // 目标点（到达/撤离/护送终点）

    //时间/发奖/UI/统计 等通用回调
    //public Func<float> m_GetLevelTime;   // 关卡已用时间（秒）
    //public Action<MissionReward> m_GrantReward;    // 发放奖励
    public Action<string> m_PushUIHint;     // UI顶部提示/目标提示
    public Action<string> m_PlayVO;         // 播放旁白/语音
    public Action<string> m_TriggerCutscene;// 播放过场
    public Action<string> m_TrackStat;      // 统计/埋点

    //失败判定相关（供 MissionInstance.CheckFailCondition 使用）
    public Func<bool> m_IsTrainDestroyed;
    public Func<bool> m_IsEscortAlive;
    public Func<bool> m_HasTimerExpired;
    public Func<int> m_GetCivilianDeaths;


    public float m_DefaultTimeLimit;   // 默认限时（秒）
    public List<ObjectiveData> m_SeqenceObjectiveDatas;

    //-----------------------------------
    //可选的便捷初始化（非必需）。也可以在 MissionManager 中逐项赋值。
    //-----------------------------------

    public MissionRuntimeContext(
        //GameObject train = null,
        //GameObject mech = null,
        //Transform destination = null,
        Func<float> getLevelTime = null)
    {
        //m_Train = train;
        //m_Mech = mech;
        //m_Destination = destination;
        //m_GetLevelTime = getLevelTime;
        
        m_DefaultTimeLimit = 60f;
    }
}
