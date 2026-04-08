using System;
using UnityEngine;

//-----------------------------------
// 技能预警参数类（仅创建特效，不维护实例）
// - WarningType：
//   * Src   : 在攻击者/枪口处播放（例如喷口预热）
//   * Dest  : 在目标地面处播放（例如榴弹落点圈）
//   * Aiming: 直线瞄准光束（如狙击激光，LineRendererTracker）
// - 生命周期：由 FXPoolingManager 控制；本类不做任何实例缓存/回收
//-----------------------------------
[Serializable]
public class SkillWarningCreater
{
    public enum SkillWarningType
    {
        None,
        Src,
        Dest,
        Aiming,
    }

    public SkillWarningType m_WarningType = SkillWarningType.Src;
     
    [FXPoolingDropdown]
    public string m_FXName = "None";

    public float m_DelayTime = 0f;      // 延迟多少秒播放
    public float m_Scale = 1.0f;        // 实例缩放
    public float m_Duration = 1.0f;     // -1 表示跟随特效（交由特效端控制销毁）
    private float m_ScaleSrc = 1.0f;
    private float m_ScaleDest = 0.01f;

    // 对外入口：根据类型创建预警
    public void CreateWarning(UnitCore uc, UnitCore target, Vector3 dest, float duration, Transform parentNode)
    {
        if (m_DelayTime > 0f)
        {
            // 统一延迟分发
            GameMain.Instance.StartDelayedTimeCall_P5(
                m_DelayTime,
                CreateWarningInner,
                uc,
                target,
                dest,
                duration,
                parentNode
            );
        }
        else
        {
            CreateWarningInner(uc, target, dest, duration, parentNode);
        }
    }

    //-----------------------------------
    // 内部分发
    //-----------------------------------
    private void CreateWarningInner(UnitCore uc, UnitCore target, Vector3 dest, float duration, Transform parentNode)
    {
        if (uc != null && !uc.GetBasicSystem().CanAttack())
            return;
        if (string.IsNullOrEmpty(m_FXName) || m_FXName == "None")
            return;
        // ③ 统一计算本次有效时长
        float effDuration = (duration >= 0f) ? duration : m_Duration;   // 若传入指定则用之，否则用配置
        // effDuration 允许为 -1（跟随特效），无需再改

        if (m_WarningType == SkillWarningType.Src)
        {
            CreateSrcWarning(uc, effDuration, parentNode);
        }
        else if (m_WarningType == SkillWarningType.Dest)
        {
            CreateDestWarning(target, dest, effDuration, parentNode);
        }
        else if (m_WarningType == SkillWarningType.Aiming)
        {
            CreateAimingWarning(uc, target, dest, effDuration, parentNode);
        }
    }

    //-----------------------------------
    // Src 预警：在攻击者/枪口处播放
    //-----------------------------------
    private void CreateSrcWarning(UnitCore uc, float duration, Transform parentNode)
    {
        // 源点：优先用 parentNode，其次用 uc 的中心点
        Vector3 srcPos = Vector3.zero;
        Transform srcTrans = parentNode;

        if (srcTrans != null)
        {
            srcPos = srcTrans.position;
        }
        else if (uc != null && uc.GetCenterTransform() != null)
        {
            srcTrans = uc.GetCenterTransform();
            srcPos = srcTrans.position;
        }
        else if (uc != null)
        {
            srcTrans = uc.transform;
            srcPos = srcTrans.position;
        }

        // 朝向：以源点 forward 为准；若无 Transform 则用世界 forward
        Quaternion rot = (srcTrans != null) ? srcTrans.rotation : Quaternion.identity;

        FXPoolingManager.Instance.PlayEffect(
            m_FXName,
            srcPos,
            rot,
            duration,
            srcTrans,               // 绑定到源点（常见做法：喷口预热跟随枪口移动）
            m_Scale
        );
    }

    //-----------------------------------
    // Dest 预警：在目标地面播放（落点圈）
    // - 规则：
    //   * target != null 时：优先挂在 parentNode；若其为空，则挂在 target 上
    //   * target == null 时：使用 targetPos 贴地，且不挂父（null）
    //-----------------------------------
    private void CreateDestWarning(UnitCore target, Vector3 targetPos, float duration, Transform parentNode)
    {
        // ① 计算落点（优先 target，缺省用 targetPos），并贴地
        Vector3 basePos;
        Transform targetTrans = null;

        if (target != null)
        {
            targetTrans = (target.GetCenterTransform() != null) ? target.GetCenterTransform() : target.transform;
            basePos = (targetTrans != null) ? targetTrans.position : targetPos;
        }
        else
        {
            basePos = targetPos;
        }

        Vector3 groundPos = Utility.GetGroundPosRaycast(basePos, basePos);

        // ② 选择父节点：target 存在则优先 parentNode，否则退化为 target；target 为空则不挂父
        Transform fxParent = null;
        if (target != null)
        {
            fxParent = (parentNode != null) ? parentNode : targetTrans;
        }
        else
        {
            fxParent = null;
        }

        // ③ 播放特效（地面圈通常无需旋转）
        FXPoolingManager.Instance.PlayEffect(
            m_FXName,
            groundPos,
            Quaternion.identity,
            duration,
            fxParent,
            m_Scale
        );
    }

    //-----------------------------------
    // Aiming 预警：直线瞄准（例如狙击激光）
    // - 要求目标可为空（例如提前指向一个区域的“视线”）
    // - 优先使用 parentNode 作为射线源；否则回退到 uc 的中心
    //-----------------------------------
    private void CreateAimingWarning(UnitCore uc, UnitCore target, Vector3 targetPos, float duration, Transform parentNode)
    {
        //-----------------------------------
        // 1) 源变换：优先 parentNode，其次 uc.Center → uc.transform
        //-----------------------------------
        Transform srcTrans = parentNode;
        if (srcTrans == null && uc != null)
        {
            srcTrans = (uc.GetCenterTransform() != null) ? uc.GetCenterTransform() : uc.transform;
        }
        if (srcTrans == null)
        {
            return;
        }

        //-----------------------------------
        // 2) 目标变换（若 target 为空，改用固定点）
        //-----------------------------------
        Transform destTrans = null;
        if (target != null)
        {
            destTrans = (target.GetCenterTransform() != null) ? target.GetCenterTransform() : target.transform;
        }

        //-----------------------------------
        // 3) 播放瞄准光束（挂在源上，随源移动/旋转）
        //-----------------------------------
        GameObject beam = FXPoolingManager.Instance.PlayEffect(
            m_FXName,
            srcTrans.position,
            srcTrans.rotation,
            duration,
            srcTrans,
            m_Scale
        );
        if (beam == null)
        {
            return;
        }

        //-----------------------------------
        // 4) 绑定 LineRendererTracker 端点
        //-----------------------------------
        LineRendererTracker tracker = beam.GetComponent<LineRendererTracker>();
        if (tracker == null)
        {
            return;
        }

        tracker.m_Src = srcTrans;
        tracker.m_UseLocalSpace = false; // 世界空间

        if (destTrans != null)
        {
            // 目标为单位
            tracker.m_bUseFixDestPos = false;
            tracker.m_Dest = destTrans;
        }
        else
        {
            // 目标为空：使用固定世界坐标
            tracker.m_Dest = null;
            tracker.m_bUseFixDestPos = true;
            tracker.m_FixedDestWorldPos = targetPos; // 直接世界坐标
        }


        WarningCountdownScale countdown = beam.GetComponentInChildren<WarningCountdownScale>();
        if (countdown != null)
        {
            countdown.SetWarning(duration + 0.1f, m_ScaleSrc, m_ScaleDest);
        }
    }

}
