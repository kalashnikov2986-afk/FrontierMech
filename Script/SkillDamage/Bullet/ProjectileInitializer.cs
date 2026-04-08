using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//-----------------------------------
//  ProjectileInitializer
//  初始化设置参数组件工具类
//-----------------------------------
public class ProjectileInitializer : MonoBehaviour
{
    [SerializeField]
    private ProjectileBase m_Projectile;

    public void Start()
    {
        if(m_Projectile)
        {
            m_Projectile.Initialize(m_Projectile.m_Params);
        }
    }
}
