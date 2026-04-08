using System;
using System.Collections.Generic;

/*
[System.Serializable]
public class UltimateSkillInstance
{
    public UltimateSkillId m_SkillID;

    public int m_Level;
    //public float m_CooldownReduction; // 技能CD缩减
    //public float m_PowerBonus;        // 技能威力加成
    //public float m_CostReduction;     // 资源消耗减少

    public UltimateSkillInstance(UltimateSkillId id)
    {
        m_SkillID = id;
        m_Level = 1;
        //m_CooldownReduction = 0f;
        //m_PowerBonus = 0f;
        //m_CostReduction = 0f;
    }
}
*/
[Serializable]
public class TrainBuildConfig
{
    public int m_TrainLevel;                     // 当前等级
    public int m_MaxWeight;                      // 总负重（由等级静态数据得出）

    // 三类负载分配（玩家调整）
    public int m_WeaponLoad;                     // 炮塔负载
    public int m_AmmoLoad;                       // 弹药负载
    public int m_CargoLoad;                      // 货物负载

    public bool m_AmmoAutoStopEnabled = true;    // 低弹药是否禁用 AI 开火

    // 芯片配置
    public List<int> m_SlotConfigs;              // 插入的芯片ID（PartInstance ID）
    // 当前装备的2个终极技能
    //public UltimateSkillId m_EquippedSkillA;
    //public UltimateSkillId m_EquippedSkillB;

    //public List<UltimateSkillInstance> m_ActiveSkillInstances; // 所有已获得/成长过的技能
    //获取总分配负载
    public int GetTotalAllocatedLoad()
    {
        return m_WeaponLoad + m_AmmoLoad + m_CargoLoad;
    }

    //负载是否合法
    public bool IsValidLoadDistribution()
    {
        return GetTotalAllocatedLoad() <= m_MaxWeight;
    }
    //public UltimateSkillInstance GetSkillInstance(UltimateSkillId id)
    //{
    //    return m_ActiveSkillInstances.Find(s => s.m_SkillID == id);
    //}

    //数据复制
    public void CopyTo(TrainBuildConfig target)
    {
        target.m_TrainLevel = m_TrainLevel;
        target.m_MaxWeight = m_MaxWeight;

        target.m_WeaponLoad = m_WeaponLoad;
        target.m_AmmoLoad = m_AmmoLoad;
        target.m_CargoLoad = m_CargoLoad;

        target.m_AmmoAutoStopEnabled = m_AmmoAutoStopEnabled;

        target.m_SlotConfigs = new List<int>(m_SlotConfigs);
        //target.m_EquippedSkillA = m_EquippedSkillA;
        //target.m_EquippedSkillA = m_EquippedSkillA;
        //target.m_ActiveSkillInstances = new List<UltimateSkillInstance>();
        /*
        foreach (UltimateSkillInstance skill in m_ActiveSkillInstances)
        {
            target.m_ActiveSkillInstances.Add(new UltimateSkillInstance(skill.m_SkillID));
            //{
            //    m_SkillID = skill.m_SkillID,
            //    //m_Level = skill.m_Level,
            //    //m_CooldownReduction = skill.m_CooldownReduction，

            //});
        }
        */
    }
}
