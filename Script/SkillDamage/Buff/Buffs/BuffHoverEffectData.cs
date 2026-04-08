using UnityEngine;

//-----------------------------------
// BuffHoverEffectData (简化版 / Bob 强制存在)
// - Bob 不再用 bool 开关
// - 通过 m_BobAmplitude 控制：0 = 等效关闭
//-----------------------------------
[CreateAssetMenu(fileName = "BuffHoverEffectData", menuName = "ScriptableObjects/Buff/BuffData/HoverEffectData", order = 1)]
public class BuffHoverEffectData : BuffEffectData
{
    [Header("Hover")]
    [Tooltip("悬浮高度（米）。相对 Buff 启动时的根节点高度")]
    public float m_HoverHeight = 1.5f;

    [Header("Enter/Exit (seconds)")]
    [Tooltip("上升到目标高度所需时间（秒），建议 0.12~0.35")]
    public float m_EnterDuration = 0.20f;

    [Tooltip("下降回到原始高度所需时间（秒），建议 0.25~0.60")]
    public float m_ExitDuration = 0.35f;

    [Header("Bob (always computed, amplitude controls on/off)")]
    [Tooltip("Bob 频率（越大抖动越快）。常用 1.5~3.5")]
    public float m_BobFrequency = 2.0f;

    [Tooltip("Bob 幅度（米）。0 = 不起伏；0.05 = ±5cm；0.12 = ±12cm")]
    public float m_BobAmplitude = 0.05f;

    [Header("Control")]
    [Tooltip("是否禁止移动（建议 true：浮空但不移动）")]
    public bool m_BlockMove = true;

    [Header("BUFF开始时持续的Feedback")]
    public FeedbackPlayerCreater m_BuffFeedbackCreater;

    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
    {
        return new BuffRuntimeHover(dealer, target, buffData);
    }
}
