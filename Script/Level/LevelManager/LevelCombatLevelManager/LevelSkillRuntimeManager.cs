using System;
using System.Collections.Generic;
using UnityEditor.Localization.Plugins.XLIFF.V20;
using UnityEngine;

//-----------------------------------
// LevelSkillRuntimeManager
// - 仅用于“玩家通过道具触发的临时技能”
// - 执行期：借用玩家 SkillSystem.UseSkill() 来更新 UpdateExecuting()
// - 非执行期：由本类 Tick() 调用 SkillRuntime.Update() 以更新冷却
//-----------------------------------
public class LevelSkillRuntimeManager
{
    private readonly LevelCombatLevelManager m_Manager;
    public enum PrepareState
    {
        None = 0,
        SelectingPosition = 1,
        SelectingTarget = 2,
    }
    private PrepareState m_State = PrepareState.None;
    private SkillRequestData m_Request;

    // 用 SkillData.name 做 key（你也可以换成 Guid）
    private readonly Dictionary<string, SkillRuntime> m_RuntimeCache = new Dictionary<string, SkillRuntime>();
    private VisualLineArc m_VisualLineArc;

    private Transform m_ArcInitParent;
    private Vector3 m_ArcInitLocalPos;
    private Quaternion m_ArcInitLocalRot;
    private Vector3 m_ArcInitLocalScale;
    //-----------------------------------
    // Prepare 输入（你自己的输入系统喂进来）
    // - pressedThisFrame：这一帧按下即可（用完会自动清掉）
    //-----------------------------------
    //private bool m_ConfirmPressedThisFrame = false; // 鼠标左键：确认
    //private bool m_CancelPressedThisFrame = false;  // 鼠标右键：取消
    private LayerMask m_GroundMask = ~0;          // 默认全部层，你可以外部 Set
    private float m_AimRayMaxDistance = 500.0f;   // 相机中心射线最大距离
    private bool m_RequireGroundHitToConfirm = true; // 是否必须命中地面才能确认
    public PrepareState GetState() { return m_State; }
    public LevelSkillRuntimeManager(LevelCombatLevelManager manager)
    {
        m_Manager = manager;
        SetVisualLineArc(m_Manager.GetVisualLineArc());
        
    }
    public void SetVisualLineArc(VisualLineArc vla)
    {
        m_VisualLineArc = vla;

        if (m_VisualLineArc != null)
        {
            Transform tr = m_VisualLineArc.transform;
            m_ArcInitParent = tr.parent;
            m_ArcInitLocalPos = tr.localPosition;
            m_ArcInitLocalRot = tr.localRotation;
            m_ArcInitLocalScale = tr.localScale;

            tr.gameObject.SetActive(false);
        }
    }
    private void AttachArcTo(Transform parent)
    {
        if (m_VisualLineArc == null || parent == null)
            return;

        Transform tr = m_VisualLineArc.transform;
        tr.SetParent(parent, false);
        tr.localPosition = Vector3.zero;
        tr.localRotation = Quaternion.identity;
        tr.localScale = Vector3.one;

        //m_VisualLineArc.SetOrigin(parent);
        tr.gameObject.SetActive(true);
    }

    private void DetachArcToInit()
    {
        if (m_VisualLineArc == null)
            return;

        Transform tr = m_VisualLineArc.transform;
        tr.gameObject.SetActive(false);

        tr.SetParent(m_ArcInitParent, false);
        tr.localPosition = m_ArcInitLocalPos;
        tr.localRotation = m_ArcInitLocalRot;
        tr.localScale = m_ArcInitLocalScale;
    }
    // 可选：由外部设置“地面层”
    public void SetGroundMask(LayerMask mask)
    {
        m_GroundMask = mask;
    }

    // 可选：由外部设置射线距离
    public void SetAimRayMaxDistance(float d)
    {
        m_AimRayMaxDistance = Mathf.Max(1.0f, d);
    }

    // 可选：是否必须命中地面才允许确认
    public void SetRequireGroundHitToConfirm(bool v)
    {
        m_RequireGroundHitToConfirm = v;
    }
    //-----------------------------------
    // 输入接口：外部每帧调用
    //-----------------------------------
   // public void SetPrepareConfirmPressed(bool pressedThisFrame)
    //{
    //    if (pressedThisFrame)
    //        m_ConfirmPressedThisFrame = true;
    //}

    //public void SetPrepareCancelPressed(bool pressedThisFrame)
    //{
    //    if (pressedThisFrame)
    //        m_CancelPressedThisFrame = true;
    //}
    //-----------------------------------
    // BeginPrepare
    //-----------------------------------
    public void BeginPrepare(SkillRequestResult result, SkillRequestData req)
    {
        m_Request = req;

        if (result == SkillRequestResult.NeedSelectPosition)
        {
            m_State = PrepareState.SelectingPosition;
            m_Manager.m_LevelCombatPlayerControl.SetCurrentControlMode(LevelCombatPlayerControl.ControlMode.UseSkill);

            if (m_VisualLineArc != null)
            {
                Transform sync = m_Request.m_LineArcSync != null ? m_Request.m_LineArcSync : (m_Request.m_User != null ? m_Request.m_User.transform : null);
                if (sync != null)
                {
                    AttachArcTo(sync); // 这一步会 SetOrigin + active

                    m_VisualLineArc.SetParabolaParams(m_Request.m_Speed, m_Request.m_GravityY, m_Request.m_MaxTime, m_Request.m_Offset);
                }
            }

            return;
        }

        if (result == SkillRequestResult.NeedSelectTarget)
        {
            m_State = PrepareState.SelectingTarget;
            m_Manager.m_LevelCombatPlayerControl.SetCurrentControlMode(LevelCombatPlayerControl.ControlMode.UseSkill);
            return;
        }

        m_State = PrepareState.None;
        m_Request.Clear();
    }

    //-----------------------------------
    // Cancel
    //-----------------------------------
    public void Cancel()
    {
        DetachArcToInit(); // 内部会 disable + clear

        m_State = PrepareState.None;
        GameMain.Instance.StartDelayedCall(1, () => {
            m_Manager.m_LevelCombatPlayerControl.SetCurrentControlMode(LevelCombatPlayerControl.ControlMode.UnitNormal);
        });
        m_Request.Clear();

        //m_ConfirmPressedThisFrame = false;
        //m_CancelPressedThisFrame = false;
    }

    //-----------------------------------
    // Tick
    // - 你在 LevelCombatLevelManager.Update() 里调用
    // - 目前空实现：之后接入输入、预览更新、合法性判定
    //-----------------------------------
    public void Tick()
    {
        foreach (KeyValuePair<string, SkillRuntime> kv in m_RuntimeCache)
        {
            SkillRuntime rt = kv.Value;
            if (rt == null)
                continue;

            // SkillRuntime.Update() 内部会自己判断 m_bExecuting（执行期直接 return）
            rt.Update();
        }

        if (m_State == PrepareState.None)
        {
            // 消费输入（防止外部忘了清）
            //m_ConfirmPressedThisFrame = false;
            //m_CancelPressedThisFrame = false;
            return;
        }

        if (m_State == PrepareState.SelectingPosition)
        {
            TickSelectingPosition();
            return;
        }

        if (m_State == PrepareState.SelectingTarget)
        {
            // TODO：你后续补目标选择即可
            // 右键取消先支持
            if (GlobalInputManager.Instance.m_RightMouseButtonDown)
            {
                Cancel();
                return;
            }

            // 消费输入
            //m_ConfirmPressedThisFrame = false;
            //m_CancelPressedThisFrame = false;
            return;
        }
    }
    //-----------------------------------
    // TickSelectingPosition
    // - 相机中心射线命中地面得到目标点
    // - 更新 VisualLineArc
    // - 左键确认 / 右键取消
    //-----------------------------------
    private void TickSelectingPosition()
    {
        // 右键取消
        if (GlobalInputManager.Instance.m_RightMouseButtonDown)
        {
            Cancel();
            return;
        }

        if (m_Request.m_User == null)
        {
            Cancel();
            return;
        }

        // 计算相机中心 Ray
        Camera cam = LevelCameraManager.Instance != null ? LevelCameraManager.Instance.GetCamera() : null;
        Ray ray;
        if (cam != null)
        {
            ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0.0f));
        }
        else
        {
            ray = new Ray(m_Request.m_User.transform.position, m_Request.m_User.transform.forward);
        }

        // Raycast 地面
        RaycastHit hit;
        bool hasGroundHit = Physics.Raycast(ray, out hit, m_AimRayMaxDistance, m_GroundMask, QueryTriggerInteraction.Ignore);

        Vector3 aimPos;
        if (hasGroundHit)
        {
            aimPos = hit.point;
        }
        else
        {
            // 没命中地面：fallback 到默认前方点（用你已有逻辑）
            aimPos = ResolveDefaultForwardPosForItem(m_Request.m_User, m_Request.m_SkillData);
        }
        // 左键确认
        if (GlobalInputManager.Instance.m_LeftMouseButtonDown)
        {
            if (m_RequireGroundHitToConfirm && !hasGroundHit)
            {
                // 必须命中地面才能确认：这一帧忽略确认
                //m_ConfirmPressedThisFrame = false;
                //m_CancelPressedThisFrame = false;
                return;
            }

            // 最终确认位置：优先用 VisualLineArc 的实际落点（若它内部会被障碍截断）
            Vector3 finalPos = aimPos;
            if (m_VisualLineArc != null && m_VisualLineArc.HasHit())
            {
                finalPos = m_VisualLineArc.GetHitPoint();
            }

            ConfirmPosition(finalPos);
            return;
        }

        // 消费输入
        //m_ConfirmPressedThisFrame = false;
        //m_CancelPressedThisFrame = false;
    }

    //-----------------------------------
    // ConfirmPosition
    //-----------------------------------
    public bool ConfirmPosition(Vector3 pos)
    {
        if (m_State != PrepareState.SelectingPosition)
            return false;

        if (m_Request.m_User == null)
            return false;

        SkillSystem sys = m_Request.m_User.GetSkillSystem();
        if (sys == null)
            return false;

        bool ok = sys.CommitPreparedPosition(m_Request, pos);

        // 成功/失败都先退出准备态（避免卡死）
        Cancel();
        return ok;
    }

    //-----------------------------------
    // ConfirmTarget
    //-----------------------------------
    public bool ConfirmTarget(UnitCore target, DamageTarget dt)
    {
        if (m_State != PrepareState.SelectingTarget)
            return false;

        if (m_Request.m_User == null)
            return false;

        SkillSystem sys = m_Request.m_User.GetSkillSystem();
        if (sys == null)
            return false;

        bool ok = sys.CommitPreparedTarget(m_Request, target, dt);

        Cancel();
        return ok;
    }
    //-----------------------------------
    // 对目标使用（锁定目标技能）
    //-----------------------------------
    public bool TryUseItemSkill(SkillData skillData, UnitCore user, UnitCore target, DamageTarget dt, Action onSkillEnd)
    {
        if (skillData == null || user == null)
            return false;

        SkillSystem skillSys = user.GetSkillSystem();
        if (skillSys == null)
            return false;

        // SkillSystem 只有一个 m_CurSkill 通道：默认“不打断当前技能”
        if (skillSys.GetCurSkill() != null)
            return false;

        SkillRuntime rt = GetOrCreateRuntime(skillSys, skillData, user);
        if (rt == null)
            return false;

        // 每次使用前刷新 muzzle（避免切武器/换挂点造成旧引用）
        RefreshWeaponMuzzle(rt, user);

        // 道具投掷 muzzle（目前：优先用技能 slot 的 muzzle，没有就用 user.transform）
        Transform tossMuzzle = ResolveItemTossMuzzle(user, skillData);
        rt.SetWeaponMuzzle(tossMuzzle);
        rt.EnsureWeaponMuzzle(user.transform);

        bool ok = skillSys.UseSkill(rt, onSkillEnd, target, dt);
        return ok;
    }

    //-----------------------------------
    // 对位置使用（投掷/落点技能）
    //-----------------------------------
    public bool TryUseItemSkill(SkillData skillData, UnitCore user, Vector3 pos, Action onSkillEnd)
    {
        if (skillData == null || user == null)
            return false;

        SkillSystem skillSys = user.GetSkillSystem();
        if (skillSys == null)
            return false;

        // 默认“不打断当前技能”
        if (skillSys.GetCurSkill() != null)
            return false;

        SkillRuntime rt = GetOrCreateRuntime(skillSys, skillData, user);
        if (rt == null)
            return false;

        RefreshWeaponMuzzle(rt, user);

        Transform tossMuzzle = ResolveItemTossMuzzle(user, skillData);
        rt.SetWeaponMuzzle(tossMuzzle);
        rt.EnsureWeaponMuzzle(user.transform);

        // 位置技能：UseSkill(skill, finishCB, updateFunc, pos)
        bool ok = skillSys.UseSkill(rt, onSkillEnd, null, pos);
        return ok;
    }

    //-----------------------------------
    // GetOrCreateRuntime
    // - 创建 SkillRuntime + 绑定 SkillWeapon
    // - 只做一次，后续复用（保留其 CD/随机 firing 逻辑）
    //-----------------------------------
    private SkillRuntime GetOrCreateRuntime(SkillSystem skillSys, SkillData skillData, UnitCore user)
    {
        string key = skillData.name;
        if (string.IsNullOrEmpty(key))
            return null;

        SkillRuntime rt;
        if (!m_RuntimeCache.TryGetValue(key, out rt) || rt == null)
        {
            rt = SkillRuntime.CreateSkillRuntime(skillSys, skillData);

            WeaponSlotEntryTrans slot = ResolveWeaponSlot(user, skillData);
            SkillWeaponBase weapon = CreateWeaponForRuntime(skillSys, rt, slot, user);
            if (weapon == null)
                return null;

            rt.SetWeapon(weapon);

            // 关键：保证 muzzle 不为空（否则 SkillWarning / Feedback 会用到 m_Weapon.m_MuzzleMain 直接 NRE）
            rt.EnsureWeaponMuzzle(user.transform);

            m_RuntimeCache[key] = rt;
        }

        return rt;
    }

    //-----------------------------------
    // CreateWeaponForRuntime
    // - 复用你已有的 SkillWeaponXXX
    //-----------------------------------
    private SkillWeaponBase CreateWeaponForRuntime(SkillSystem skillSys, SkillRuntime rt, WeaponSlotEntryTrans slot, UnitCore user)
    {
        SkillData sd = rt.GetSkillData();
        if (sd == null)
            return null;

        SkillWeaponBase weapon = null;
        SkillWeaponType wt = sd.m_WeaponType;

        switch (wt)
        {
            case SkillWeaponType.WeaponStraight:
                weapon = new SkillWeaponStraight(skillSys, rt, slot);
                break;
            case SkillWeaponType.WeaponArtillery:
                weapon = new SkillWeaponArtillery(skillSys, rt, slot);
                break;
            case SkillWeaponType.WeaponMissile:
                weapon = new SkillWeaponMissile(skillSys, rt, slot);
                break;
            case SkillWeaponType.WeaponTrigger:
                weapon = new SkillWeaponTrigger(skillSys, rt, slot);
                break;
            case SkillWeaponType.WeaponRay:
                weapon = new SkillWeaponRay(skillSys, rt, slot);
                break;
            case SkillWeaponType.WeaponRayContinuous:
                weapon = new SkillWeaponRayContinuous(skillSys, rt, slot);
                break;
            case SkillWeaponType.WeaponExplode:
                weapon = new SkillWeaponExplode(skillSys, rt, slot);
                break;
            case SkillWeaponType.WeaponInstant:
                weapon = new SkillWeaponInstant(skillSys, rt, slot);
                break;
            case SkillWeaponType.WeaponMultipleMissile:
                weapon = new SkillWeaponMultipleMissile(skillSys, rt, slot);
                break;
            case SkillWeaponType.WeaponVerticalStrike:
                weapon = new SkillWeaponVerticalStrike(skillSys, rt, slot);
                break;
            case SkillWeaponType.WeaponTargetSpawn:
                weapon = new SkillWeaponTargetSpawn(skillSys, rt, slot);
                break;
            default:
                return null;
        }

        // slot 为空或 slot.m_MuzzleTransform 为空时兜底
        //if (weapon != null && weapon.m_MuzzleMain == null && user != null)
        //    weapon.m_MuzzleMain = user.transform;

        return weapon;
    }

    //-----------------------------------
    // ResolveWeaponSlot
    //-----------------------------------
    private WeaponSlotEntryTrans ResolveWeaponSlot(UnitCore user, SkillData sd)
    {
        WeaponSlotEntryTrans slotEntry = user.GetSlotWeaponSystem().GetSlotEntryTrans(GameConstants.BodyPartIndex.AbilitySlot);
        return slotEntry;
    }

    //-----------------------------------
    // ResolveItemTossMuzzle
    // - 当前实现：优先用技能对应 SlotPart 的 muzzle
    // - 找不到就退化到 user.transform（保证不为空）
    //-----------------------------------
    private Transform ResolveItemTossMuzzle(UnitCore user, SkillData skillData)
    {
        if (user == null)
            return null;

        WeaponSlotEntryTrans slot = ResolveWeaponSlot(user, skillData);
        if (slot != null && slot.m_MuzzleTransform != null)
            return slot.m_MuzzleTransform;

        return user.transform;
    }

    //-----------------------------------
    // RefreshWeaponMuzzle
    // - 处理运行时“挂点变化/武器切换”的情况
    //-----------------------------------
    private void RefreshWeaponMuzzle(SkillRuntime rt, UnitCore user)
    {
        if (rt == null || user == null)
            return;

        SkillWeaponBase weapon = rt.GetWeapon();
        if (weapon == null)
            return;

        SkillData sd = rt.GetSkillData();
        if (sd == null)
            return;

        WeaponSlotEntryTrans slot = ResolveWeaponSlot(user, sd);
        //if (slot != null && slot.m_MuzzleTransform != null)
        //{
        //    weapon.m_MuzzleMain = slot.m_MuzzleTransform;
        //}
        //else if (weapon.m_MuzzleMain == null)
        //{
        //    weapon.m_MuzzleMain = user.transform;
        //}
    }

    public SkillRequestResult TryRequestUseItemSkill(SkillData skillData, UnitCore user, Action onFinish, out SkillRequestData req)
    {
        req = new SkillRequestData();
        req.m_Skill = null;
        req.m_SkillData = skillData;   // 你 struct 里已经有了
        req.m_User = user;
        req.m_OnFinish = onFinish;

        if (skillData == null || user == null)
            return SkillRequestResult.Failed;

        // 预览挂点：直接用投掷 muzzle / AbilitySlot muzzle
        req.m_LineArcSync = ResolveItemTossMuzzle(user, skillData);

        // 从 SkillData 取弹道参数（给默认值兜底，避免 0）
        req.m_Speed = (skillData.m_Speed > 0.01f) ? skillData.m_Speed : 25.0f;

        // 你 SkillData 里 m_Gravity 默认 -9.8
        req.m_GravityY = (Mathf.Abs(skillData.m_Gravity) > 0.01f) ? skillData.m_Gravity : -9.81f;

        // maxTime：最简单兜底写死 5 秒，或者用子弹生命周期
        float maxT = 5.0f;
        if (skillData.m_MaxLifeTime > 0.01f)
            maxT = skillData.m_MaxLifeTime;
        req.m_MaxTime = Mathf.Clamp(maxT, 0.5f, 10.0f);

        SkillCastPrepareType prepare = skillData.m_CastPrepareType;

        if (prepare == SkillCastPrepareType.Instant)
        {
            Vector3 pos = ResolveDefaultForwardPosForItem(user, skillData);
            bool ok = TryUseItemSkill(skillData, user, pos, onFinish);
            if (!ok)
                return SkillRequestResult.Failed;

            req.Clear();
            return SkillRequestResult.Started;
        }

        if (prepare == SkillCastPrepareType.SelectPosition)
            return SkillRequestResult.NeedSelectPosition;

        if (prepare == SkillCastPrepareType.SelectTarget)
            return SkillRequestResult.NeedSelectTarget;

        return SkillRequestResult.Failed;
    }
    private Vector3 ResolveDefaultForwardPosForItem(UnitCore user, SkillData sd)
    {
        Camera cam = LevelCameraManager.Instance != null ? LevelCameraManager.Instance.GetCamera() : null;
        Vector3 forward = cam != null ? cam.transform.forward : user.transform.forward;

        Vector3 dir = Vector3.ProjectOnPlane(forward, Vector3.up);
        if (dir.sqrMagnitude < 1e-6f)
            dir = Vector3.ProjectOnPlane(user.transform.forward, Vector3.up);

        if (dir.sqrMagnitude < 1e-6f)
            dir = Vector3.forward;

        dir.Normalize();

        float d = 20.0f;
        if (sd != null)
        {
            float minD = Mathf.Max(0.0f, sd.m_SelectRangeMin);
            float maxD = Mathf.Max(minD, sd.m_SelectRangeMax);
            if (maxD > 0.01f)
                d = (minD + maxD) * 0.5f;
        }

        return user.GetPosition() + dir * d;
    }
}
