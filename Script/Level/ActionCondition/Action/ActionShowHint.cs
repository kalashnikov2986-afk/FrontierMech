using System.Collections.Generic;
using UnityEngine;
using static ToastPanel;

public class ActionShowHint : ActionBase
{
    public enum HintStrongness
    {
        Strong,
        WeakSide,
        WeakTop,
    }

    public int m_ID;
    public HintStrongness m_HintStrongness;
    public string m_Title;
    public string m_Content;
    //public ToastPanel.HintType m_HintType;
    public bool m_bPause;
    public float m_Time = 4.0f;

    private bool m_bClose;

    public override void StartExecute(ConditionBase condition)
    {
        m_bClose = false;
        if (m_HintStrongness == HintStrongness.WeakSide)
            LevelUIManager.Instance.m_CommonUI.m_SideToastPanel.Show(m_Title, m_Content, HintType.Warning, m_Time);
        else if(m_HintStrongness == HintStrongness.WeakTop)
            LevelUIManager.Instance.m_CommonUI.m_TopToastPanel.Show(m_Title, m_Content, HintType.Warning, m_Time);
        else
            LevelUIManager.Instance.m_CommonUI.m_ModalPromptPanel.ShowHint(m_Content, m_bPause, OnCloseHint);
    }

    private void OnCloseHint()
    {
        m_bClose = true;
    }

    public override bool IsComplete()
    {
        if(m_HintStrongness == HintStrongness.WeakSide)
            return true;
        else
            return m_bClose;
    }
    public override void UpdateExecute()
    {

    }
    public override void EndExecute()
    {

    }
}