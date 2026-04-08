using UnityEngine;

//-----------------------------------
// SkillSpawnable
// - 生成物如果需要知道“是谁生成的/阵营/技能”等，就挂这个
//-----------------------------------
public class SkillSpawnable : MonoBehaviour
{
    public UnitCore m_Dealer;
    public GameConstants.Side m_Side;
    public SkillData m_SkillData;
    public UnitCore m_TargetUnit;
    public Vector3 m_TargetPos;
    public bool m_bUsePos;

    public virtual void InitializeSpawn(
        UnitCore dealer,
        GameConstants.Side side,
        SkillData skillData,
        UnitCore targetUnit,
        Vector3 targetPos,
        bool bUsePos)
    {
        m_Dealer = dealer;
        m_Side = side;
        m_SkillData = skillData;
        m_TargetUnit = targetUnit;
        m_TargetPos = targetPos;
        m_bUsePos = bUsePos;
    }
}