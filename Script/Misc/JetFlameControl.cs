//-----------------------------------
// JetFlameControl
// - 控制一组喷焰对象：Play 开启/播放，Stop 停止/清空
//-----------------------------------
using System.Collections.Generic;
using UnityEngine;

public class JetFlameControl : MonoBehaviour
{
    [SerializeField] private List<GameObject> m_Enables;        // 需要同时启用/禁用的节点
    [SerializeField] private List<ParticleSystem> m_FlameConstants; // 常驻喷焰（循环）
    [SerializeField] private List<ParticleSystem> m_FlameStarts;    // 起始喷焰（一次性）

    //-----------------------------------
    // Play：播放所有粒子并启用节点
    //-----------------------------------
    public void Play()
    {
        // 常量喷焰
        for (int i = 0; i < m_FlameConstants.Count; i++)
            if (m_FlameConstants[i]) m_FlameConstants[i].Play();

        // 起始喷焰
        for (int i = 0; i < m_FlameStarts.Count; i++)
            if (m_FlameStarts[i]) m_FlameStarts[i].Play();

        // 使能节点
        for (int i = 0; i < m_Enables.Count; i++)
            if (m_Enables[i]) m_Enables[i].SetActive(true);
    }

    //-----------------------------------
    // Stop：停止并清空所有粒子，禁用节点
    //-----------------------------------
    public void Stop()
    {
        for (int i = 0; i < m_FlameConstants.Count; i++)
        {
            if (!m_FlameConstants[i]) continue;
            m_FlameConstants[i].Stop(true);
            m_FlameConstants[i].Clear(true);
        }

        for (int i = 0; i < m_FlameStarts.Count; i++)
        {
            if (!m_FlameStarts[i]) continue;
            m_FlameStarts[i].Stop(true);
            m_FlameStarts[i].Clear(true);
        }

        for (int i = 0; i < m_Enables.Count; i++)
            if (m_Enables[i]) m_Enables[i].SetActive(false);
    }
}
