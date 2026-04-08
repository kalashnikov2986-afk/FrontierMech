using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//-------------------------------
// SystemManager
//-------------------------------
public class SystemManager : MonoBehaviour
{
    public static SystemManager Instance { get; private set; } // 单例模式

    void Awake()
    {
        // 初始化单例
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
        GameMain.Instance.RequestLockCursor(false, GameMain.LockLevel.MainMenu);
    }
    private void Start()
    {
        SystemUIManager.Instance.ShowMain();
    }
    protected virtual void Update()
    {
  
    }

}
