using UnityEngine;
//----------------------------------------------------------------------
// ProjectileExplod
// 可选刚体重力（Trap 行为）；可配置“布防延迟”
//----------------------------------------------------------------------
public class ProjectileExplode : ProjectileBase
{
    //生成立即触发
    public override void Initialize(ProjectileInitParam param)
    {
        base.Initialize(param);
        if ((m_BulletWorkType & BulletTriggerMode.OnSpawn) != 0)
            TryExplode();
    }

    //寿命结束触发,延迟榴弹
    protected override void OnLifeTimer()
    {
        if ((m_BulletWorkType & BulletTriggerMode.OnLifetimeEnd) != 0)
            TryExplode();
    }

    //陷阱触发
    protected override void OnTrapTimer()
    {
        if ((m_BulletWorkType & BulletTriggerMode.OnProximityEnter) != 0)
            TryExplode();
    }
    //被其他弹体命中后进入触发态
    public override void BeHitBehavior()
    {
        TryExplode();
    }
    //
    private void TryExplode()
    {
        if (m_Params != null && m_Params.m_DamageRadius > 0f)
            ExplodeHit(); // 基类里完成溅射取最大伤害/遮挡/反馈/回收
    }
}
