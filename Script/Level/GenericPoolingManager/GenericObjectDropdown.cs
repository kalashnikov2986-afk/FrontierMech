using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// GenericObjectDropdown
// - 用在 string 字段上
// - 根据枚举类型去对应的 SO 里列出名字
//-----------------------------------
public class GenericObjectDropdown : PropertyAttribute
{
    public GenericPoolingManager.GenericType m_Type;

    public GenericObjectDropdown(GenericPoolingManager.GenericType type)
    {
        m_Type = type;
    }
}