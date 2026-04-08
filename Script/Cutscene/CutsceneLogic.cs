using DG.Tweening;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CutsceneLogic : MonoBehaviour
{
    private bool m_bSkiped = false;
    public void SkipToLoadout()
    {
        if(!m_bSkiped)
        {
            m_bSkiped = true;


            SwitchSceneContext context = GameMain.Instance.GetSwitchSceneContext();
            //if (!GlobalStaticDataManager.Instance.m_ChapterStaticDatabase.GetByGuid(context.m_Chapter.ToString()).m_Levels[context.m_Level].m_pSkipLoadout)
            //{
            //    GameMain.Instance.LoadSceneWithLoadingScene("LoadoutScene");
            //}
            //else
            //{
                GameMain.Instance.LoadSceneWithLoadingScene(context.m_SceneName);
           // }

        }
        
    }

    private void Start()
    {
        GameMain.Instance.RequestLockCursor(false, GameMain.LockLevel.MainMenu);
    }

    private void OnDestroy()
    {
        GameMain.Instance.RequestLockCursor(true, GameMain.LockLevel.MainMenu);
    }
}
