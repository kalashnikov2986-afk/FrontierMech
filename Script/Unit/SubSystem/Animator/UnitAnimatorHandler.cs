using System;
using System.Collections.Generic;
using UnityEngine;

public class UnitAnimatorHandler : MonoBehaviour
{
    private List<AnimatorSystemBase> m_AniamtionSys = new List<AnimatorSystemBase>();
    public void Init(AnimatorSystemBase anim)
    {
        m_AniamtionSys.Add(anim);
    }

    public void Add(AnimatorSystemBase anim)
    {
        m_AniamtionSys.Add(anim);
    }

    void OnAnimatorMove()
    {
        for (int i = 0; i < m_AniamtionSys.Count; i++)
        {
            if (m_AniamtionSys[i].IsEnableSubSystem())
                m_AniamtionSys[i].OnAnimatorMove();
        }
        
    }
    void OnAnimatorIK(int layerIndex)
    {
        for (int i = 0; i < m_AniamtionSys.Count; i++)
        {
            if (m_AniamtionSys[i].IsEnableSubSystem())
                m_AniamtionSys[i].OnAnimatorIK(layerIndex);
        }
    }
}