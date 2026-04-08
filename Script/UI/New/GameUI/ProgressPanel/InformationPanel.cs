//-----------------------------------
// InformationPanel
// 功能：
// - 控制 BossHPPanel 与 LevelProgressPanel 两个 UI 面板的互斥显示
// - 通过 GenericPanelBase 的 Show/Hide 接口执行动画显示或即时显示
// - 无业务逻辑，仅负责显示层管理
//-----------------------------------
using UnityEngine;

public class InformationPanel : GenericPanelBase
{
    //-----------------------------------
    // 枚举：子面板类型
    //-----------------------------------
    public enum SubView
    {
        BossHP,          // BOSS 血量面板
        LevelProgress    // 关卡进度面板
    }

    //-----------------------------------
    // 引用
    //-----------------------------------

    [SerializeField] private GenericPanelBase m_BossHPPanel;         // BossHP 的外层面板
    //[SerializeField] private GenericProgressUI m_BossHPProgressUI;   // BossHP 进度条


    [SerializeField] private GenericPanelBase m_LevelProgressPanel;  // LevelProgress 的外层面板
    //[SerializeField] private LevelProgressPanel m_LevelProgress;     // LevelProgressPanel（原 TrainProgressPanel）

    [Header("选项")]
    [SerializeField] private bool m_IgnoreRedundantSwitch = true;    // 已是目标视图时不重复播放动画

    [SerializeField] private GenericProgressUI m_TimerControl;  // 计时器控件

    //-----------------------------------
    // 状态
    //-----------------------------------
    private SubView m_Current = SubView.LevelProgress;               // 当前显示的面板类型

    //-----------------------------------
    // 初始化：无动画显示指定面板
    //-----------------------------------
    public void InitShow(SubView show)
    {
        m_Current = show;

        if (show == SubView.BossHP)
        {
            if (m_BossHPPanel != null) m_BossHPPanel.ShowInstant();
            if (m_LevelProgressPanel != null) m_LevelProgressPanel.HideInstant();
        }
        else // LevelProgress
        {
            if (m_LevelProgressPanel != null) m_LevelProgressPanel.ShowInstant();
            if (m_BossHPPanel != null) m_BossHPPanel.HideInstant();
        }
    }

    //-----------------------------------
    // 切换到 BOSS HP 面板
    //-----------------------------------
    public void ShowBossHP(bool animated = true)
    {
        if (m_IgnoreRedundantSwitch && m_Current == SubView.BossHP)
            return;

        m_Current = SubView.BossHP;

        if (animated)
        {
            if (m_BossHPPanel != null) m_BossHPPanel.ShowFade();
            if (m_LevelProgressPanel != null) m_LevelProgressPanel.HideFade();
        }
        else
        {
            if (m_BossHPPanel != null) m_BossHPPanel.ShowInstant();
            if (m_LevelProgressPanel != null) m_LevelProgressPanel.HideInstant();
        }
    }

    //-----------------------------------
    // 切换到关卡进度面板
    //-----------------------------------
    public void ShowLevelProgress(bool animated = true)
    {
        if (m_IgnoreRedundantSwitch && m_Current == SubView.LevelProgress)
            return;

        m_Current = SubView.LevelProgress;

        if (animated)
        {
            if (m_LevelProgressPanel != null) m_LevelProgressPanel.ShowFade();
            if (m_BossHPPanel != null) m_BossHPPanel.HideFade();
        }
        else
        {
            if (m_LevelProgressPanel != null) m_LevelProgressPanel.ShowInstant();
            if (m_BossHPPanel != null) m_BossHPPanel.HideInstant();
        }
    }

    //-----------------------------------
    // 根据枚举切换（统一入口）
    //-----------------------------------
    public void SwitchTo(SubView target, bool animated = true)
    {
        if (target == SubView.BossHP)
            ShowBossHP(animated);
        else
            ShowLevelProgress(animated);
    }

    //-----------------------------------
    // 当前显示状态查询
    //-----------------------------------
    public SubView GetCurrent()
    {
        return m_Current;
    }

    protected void Update()
    {
        m_TimerControl.SetValue(LevelCombatLevelManager.Instance.m_LevelCombatTimer.ElapsedSec, LevelCombatLevelManager.Instance.m_LevelCombatTimer.ElapsedSec);
    }
}
