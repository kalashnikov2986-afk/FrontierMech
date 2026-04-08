/*
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GameTacticalUI : MonoBehaviour
{
    [Header("UI引用 - 左侧单位列表")]
    public TowerActionPanelUI m_TowerActionPanel;
    //public Transform m_ConfigListRoot;
    //public List<ConfigListItem> m_ConfigListItems;
    //private int m_CurrentIndexInData = 0;
    //private TacticalSlot m_CurSlot;
    [SerializeField]
    public TextMeshProUGUI m_TotalWeightText;
    [SerializeField]
    public TextMeshProUGUI m_CurWeightText;


    [SerializeField]
    private CombatTopStatusTacticalTimerUI m_TacticalTimerUI;
    private void Awake()
    {
        GameMain.Instance.StartDelayedCall(1, () =>
        {
            m_TowerActionPanel.Hide();
        });
        
        //ShowItems(false);
        m_TacticalTimerUI.Show(false);
    }

    //private void Update()
    //{
    //    RefreshWeightDisplay();
    //}

    public void RefreshWeightDisplay()
    {
        UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
        HoverTrainSubSystem trainSys = train.GetHoverTrainSubSystem();
        if (train == null)
            return;
        int curLoad = trainSys.GetCurrentTowerLoad();
        int maxLoad = trainSys.GetMaxTowerLoad();
        //int curAmmo = m_TrainSubSystem.m_CurrentAmmo;
        //int maxAmmo = GlobalPlayerProfileManager.Instance.GetCurrentProfile().GetTrainBuildConfig().m_AmmoLoad;

        m_CurWeightText.text = curLoad.ToString();
        m_TotalWeightText.text = maxLoad.ToString();
    }

    public CombatTopStatusTacticalTimerUI GetTacticalTimerUI()
    {
        return m_TacticalTimerUI;
    }
 
    public void Show(bool v)
    {
        gameObject.SetActive(v);

        if(v)
        {
            RefreshWeightDisplay();
        }
    }

    public void ShowItemList(TacticalSlot tacticalSlot)
    {
        m_TowerActionPanel.ShowForSlot(tacticalSlot, true);
       
    }

    public void OnStartBtn()
    {
        LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestGamePlayPhase(0.2f, 0.2f);
    }
}
*/