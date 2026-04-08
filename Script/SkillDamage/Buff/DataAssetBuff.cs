using System.Collections.Generic;
using UnityEngine;

//-----------------------------------------------
//  Buff 数据静态类
//  定义 Buff 的类型、效果持续时间和相关数据
//-----------------------------------------------
[CreateAssetMenu(fileName = "DataAssetBuff_", menuName = "ScriptableObjects/Buff/DataAssetBuff", order = 1)]
public class DataAssetBuff : GuidAssetBase
{
    public GameConstants.BuffType m_BuffType;        // 依然保留类型，兼容旧逻辑
    public float m_Duration = 5.0f;    // 总时长
    public float m_Interval = 0.0f;    // 触发间隔（0 = 仅OnStart/OnEnd）
    public BuffEffectData m_Effect;  // 效果
    [Header("BUFF开始时动态创建的Feedback")]
    public FeedbackPlayerCreater m_BuffStartFeedbackCreater;
    [Header("BUFF子弹对象动态创建的Feedback")]
    public FeedbackPlayerCreater m_BuffApplyFeedbackCreater;
    [Header("BUFF结束对象动态创建的Feedback")]
    public FeedbackPlayerCreater m_BuffEndFeedbackCreater;
    [Header("BUFF调用UnitCore的Feedback序号")]
    public string m_UnitStartFeedbackName;
    public string m_UnitApplyFeedbackName;
    public string m_UnitEndFeedbackName;
    [Header("BUFF 属性加成")]
    public List<StatModifier> m_Attributes = new List<StatModifier>();
    public GameConstants.BodyPartIndex m_AttachedNode; // Buff 挂载的节点（用于指定 Buff 的绑定位置）
    //public string m_AttachNodeName; // Buff 挂载的节点名称（用于指定 Buff 的绑定位置）
    public BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target)
    {
        if(m_Effect == null)
        {
            Debug.Log("CreateRuntime");
        }
        return m_Effect.CreateRuntime(dealer, target, this);
    }
    public List<StatModifier> GetStatModifiers()
    {
        return m_Attributes;
    }
}
//-----------------------------------------------
// 抽象：效果数据（仅存“静态字段”）
//-----------------------------------------------
public abstract class BuffEffectData : ScriptableObject
{
    // 生成运行时执行器
    public abstract BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData);
}
