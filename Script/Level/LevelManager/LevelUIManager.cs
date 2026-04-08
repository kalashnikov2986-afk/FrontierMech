using System;
using System.Collections.Generic;
using UnityEngine;
public class LevelUIManager : MonoBehaviour
{
    public GameCombatUI m_CombatUI;
    //public GameTacticalUI m_TacticalUI;
    public GameCommonUI m_CommonUI;

    public List<GameObject> m_InitialActives = new List<GameObject>();
    public static LevelUIManager Instance { get; private set; }
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }
    protected void Initialize()
    {
        for (int i = 0; i < m_InitialActives.Count; i++)
        {
            m_InitialActives[i].SetActive(true);
        }
    }
}
