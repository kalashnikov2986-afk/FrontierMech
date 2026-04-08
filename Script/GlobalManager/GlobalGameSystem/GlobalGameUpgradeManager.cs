using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// GlobalGameManager
//-----------------------------------
public class GlobalGameUpgradeManager
{
    private readonly List<UpgradableSystemModule> m_AllModules = new List<UpgradableSystemModule>();

    public void PostLoadProfile()
    {
        m_AllModules.Clear();
    }
    public void Register(UpgradableSystemModule module)
    {
        if (module == null) { return; }
        if (!m_AllModules.Contains(module))
            m_AllModules.Add(module);
    }
    public List<UpgradableSystemModule> GetAllModules()
    {
        return m_AllModules;
    }
    //-----------------------------------
    // GetModuleByType
    // - 按 UpgradableSystemType 获取升级模块
    // - 找不到返回 null
    //-----------------------------------
    public UpgradableSystemModule GetModuleByType(UpgradableSystemType systemType)
    {
        if (systemType == UpgradableSystemType.None)
            return null;

        for (int i = 0; i < m_AllModules.Count; i++)
        {
            UpgradableSystemModule module = m_AllModules[i];
            if (module != null && module.m_SystemType == systemType)
                return module;
        }
        return null;
    }
}
