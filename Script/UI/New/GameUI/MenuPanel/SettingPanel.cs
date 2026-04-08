using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SettingPanel : GenericPanelBase
{
    protected override void Awake()
    {
        base.Awake();
    }
    public void Show(bool bShow)
    {
        if (bShow)
            ShowFade(0.3f);
        else
            HideFade(0.3f);
    }
}
