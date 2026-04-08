using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DataAssetTeam_", menuName = "ScriptableObjects/Team/DataAssetTeam", order = 1)]
public class DataAssetTeam : GuidAssetBase
{
    // 团队所属的阵营（例如：友军或敌军）
    public GameConstants.Side m_Side;

    // 团队黑板目标遗忘时间（以秒为单位）
    public float m_BlackboardTargetForgetTime = 15.0f;

    public float m_FormationDistance = 8.0f;

    // 团队成员列表，包含团队中所有AI成员的数据
    public List<AIData> m_Members = new List<AIData>();

    // 最低防守单位数量
    public int m_MinDefenderNum = 2;

    // 最低攻击单位数量
    public int m_MinEngagerNum = 1;

    // 最低攻击单位数量
    //public int m_MaxMemberOnOneTarget = 2;
    public IFormation.FormationType m_Formation;
    public int m_Spacing = 5;
    public int m_WidthCols = 5;
    public bool m_bNeedWarning = true;

    // 获取团队的最大成员数量
    public int GetMaxNumber()
    {
        // 返回团队成员列表的总数量
        return m_Members.Count;
    }
    public float BlackboardTargetForgetTime { get { return m_BlackboardTargetForgetTime; } }
}
