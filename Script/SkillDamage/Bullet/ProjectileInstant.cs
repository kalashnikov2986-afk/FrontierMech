using UnityEngine;
//----------------------------------------------------------------------
// ProjectileExploder
// 可选刚体重力（Trap 行为）；可配置“布防延迟”
//----------------------------------------------------------------------
public class ProjectileInstant : ProjectileBase
{
    //生成立即触发
    public override void Initialize(ProjectileInitParam param)
    {
        base.Initialize(param);
        InstantHit(m_Params.m_TargetUnits);
    }
}
