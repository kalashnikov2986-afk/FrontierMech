
/*
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//-------------------------------
// 战术阶段实现（改：接入新的 EntityBase/LevelEntityManager 选择体系）
// - 由 LevelEntityManager 统一处理鼠标点选/手柄方向轮换；本类只消费“当前选中”与“点击事件”
//-------------------------------
public class CombatLevelTacticalPhase : CombatLevelPhase
{
    public enum DelployState
    {
        WaitSelectSlot,
        WaitSelectTactical,
        Deselect,
    }

    [Header("Camera Pan Settings")]
    [SerializeField] private float m_PanSpeed = 20f;          // 平移速度
    [SerializeField] private float m_BorderThickness = 10f;   // 屏幕边界厚度

    [Header("Boundary (Right/Forward)")]
    public Vector2 m_Boundary;

    [Header("Auto Start Countdown")]
    public float m_WaitTime;
    private float m_CurWaitTime;

    [Tooltip("俯仰角（度）。向下俯视用负角度，例如 -55")]
    public float m_TiltPitchDeg = 55.0f;

    private Vector3 m_CamOriCenterPos;
    private Quaternion m_CamOriCenterRot;

    private Camera m_Camera;           // 主摄像机
    private Transform m_CamHolder;     // 相机挂点

    private DelployState m_WorkingState = DelployState.WaitSelectSlot;
    private Vector2 m_Movement = new Vector2(0, 0);

    //—— 旧：选择相关（保留引用；实际选择由 LevelEntityManager 维护） ——
    private TacticalSlot m_CurSelectSlot = null;
    private TacticalSlot m_LastAvaiableSelectedSlot = null;

    // 订阅缓存，退出阶段时统一解绑
    private readonly List<TacticalSlot> m_SubscribedSlots = new List<TacticalSlot>();

    public CombatLevelTacticalPhase() : base() { }

    private void SetWorkingState(DelployState state)
    {
        m_WorkingState = state;
    }

    //-------------------------------------------
    // 进入战术阶段
    //-------------------------------------------
    public override void EnterPhase(float blackTime, float fadeTime)
    {
        LevelUIManager.Instance.m_CommonUI.m_ScreenFaderPanel.FadeIn(blackTime, fadeTime);
        m_CurWaitTime = m_WaitTime;

        // 设置战术视角
        LevelCameraManager.Instance.SetCameraView(LevelCameraManager.ViewMode.TACTIC);
        m_CamHolder = LevelCameraManager.Instance.GetCameraHolder();
        m_Camera = m_CamHolder != null ? m_CamHolder.GetComponentInChildren<Camera>() : Camera.main;

        // 以列车中心作为战术相机基准
        Transform targetTrans = GetTacticalCenter();
        ComputeTacticalCamPose(targetTrans, GameConstants.m_TacticalCameraDistance, m_TiltPitchDeg, out m_CamOriCenterPos, out m_CamOriCenterRot);

        // 等待一帧后进入可选择状态
        GameMain.Instance.StartDelayedCall(1, () => { SetWorkingState(DelployState.WaitSelectSlot); });

        // UI/输入状态
        //LevelUIManager.Instance.m_TacticalUI.Show(true);
        LevelUIManager.Instance.m_CombatUI.gameObject.SetActive(false);
        GameMain.Instance.RequestLockCursor(false, GameMain.LockLevel.GamePhase);

        // 显示所有战术槽
        for (int i = 0; i < LevelCombatLevelManager.Instance.m_TacticalSlots.Count; i++)
        {
            LevelCombatLevelManager.Instance.m_TacticalSlots[i].gameObject.SetActive(true);
        }

        // 单位创建（保持原逻辑）
        for (int i = 0; i < LevelCombatLevelManager.Instance.m_TacticalSlots.Count; i++)
        {
            if (LevelCombatLevelManager.Instance.m_TacticalSlots[i].m_AcceptSlotType == TacticalSlot.SlotType.MechSlot)
            {
                UnitCore uc = LevelCombatLevelManager.Instance.m_TacticalSlots[i].GetUnitCore();
                if (uc == null)
                {
                    LootDataInstance mechLootDataInstance = GlobalProfileManager.Instance.ActiveProfile.m_Mech.GetItemAt(0);
                    uc = LevelCombatLevelManager.Instance.m_LevelCombatBuild.SelectDeployMechItem(
                        mechLootDataInstance,
                        LevelCombatLevelManager.Instance.m_TacticalSlots[i],
                        LevelCombatLevelManager.Instance.m_TacticalSlots[i].m_SpawnParent);
                    LevelUnitManager.Instance.SetWanderMech(uc);

                }
            }
        }

        // 单位回复（原逻辑保留）
        TacticalPhaseRevive data = new TacticalPhaseRevive();
        for (int i = 0; i < LevelCombatLevelManager.Instance.m_TacticalSlots.Count; i++)
        {
            if (LevelCombatLevelManager.Instance.m_TacticalSlots[i].m_AcceptSlotType == TacticalSlot.SlotType.AttackTowerSlot)
            {
                UnitCore uc = LevelCombatLevelManager.Instance.m_TacticalSlots[i].GetUnitCore();
                if (uc != null)
                {
                    // uc.Revive(1.0f, 1.0f);
                    // uc.Dispatch("TRevive", data);
                }
            }
        }

        // 订阅：把“战术槽”的点击事件统一接入（由 LevelEntityManager 在提交/鼠标左键时触发 ConfirmClick）
        SubscribeAllTacticalSlots();
    }

    //-------------------------------------------
    // 每帧更新
    //-------------------------------------------
    public override void UpdatePhase()
    {
        // 设置摄像机基准（基于列车中心）
        Transform targetTrans = GetTacticalCenter();
        ComputeTacticalCamPose(targetTrans, GameConstants.m_TacticalCameraDistance, m_TiltPitchDeg, out m_CamOriCenterPos, out m_CamOriCenterRot);

        // 与统一选择系统同步“当前选中”的 TacticalSlot（用于相机对准/业务流）
        SyncCurrentFromManager();

        if (m_WorkingState == DelployState.WaitSelectSlot)
        {
            // 若当前选中不在视野内，平滑居中（保留原策略）
            if (m_CurSelectSlot != null)
            {
                Vector3 viewportPos = m_Camera.WorldToViewportPoint(m_CurSelectSlot.transform.position);
                bool isVisible = viewportPos.z > 0 && viewportPos.x > 0 && viewportPos.x < 1 && viewportPos.y > 0 && viewportPos.y < 1;
                if (!isVisible)
                {
                    HandleCameraLookAtSlot(1.2f);
                }
            }
            HandleCameraMovement();
        }
        else if (m_WorkingState == DelployState.WaitSelectTactical)
        {
            // 战术摄像机对准插槽位置
            HandleCameraLookAtSlot(2.0f);
            HandleCameraMovement();
            OnClickCancel();
        }

        // 倒计时自动进入战斗
        if (m_WaitTime > 0)
        {
            m_CurWaitTime -= Time.unscaledDeltaTime;
            if (m_CurWaitTime <= 0)
            {
                LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestGamePlayPhase(0.2f, 0.2f);
            }
        }

        // Start键直接进入战斗
        if (GlobalInputManager.Instance.m_StartKeyDown)
        {
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestGamePlayPhase(0.2f, 0.2f);
        }
    }

    //-------------------------------------------
    // 退出战术阶段
    //-------------------------------------------
    public override void ExitPhase()
    {
        // 解绑点击事件
        UnsubscribeAllTacticalSlots();

        // 清理选中
        if (m_CurSelectSlot != null)
        {
            m_CurSelectSlot.OnSelected(false);
            m_CurSelectSlot = null;
        }
    }

    //-------------------------------------------
    // 获取阶段类型
    //-------------------------------------------
    public override Phase GetPhase()
    {
        return Phase.TacticalPhase;
    }

    //-----------------------------------
    // 相机对准当前槽位（平移补偿到前方射线）
    //-----------------------------------
    private void HandleCameraLookAtSlot(float speed)
    {
        if (m_CurSelectSlot == null || m_CamHolder == null) return;

        Vector3 fwdPlanar = Vector3.ProjectOnPlane(m_CamOriCenterRot * Vector3.forward, Vector3.up).normalized;
        if (fwdPlanar.sqrMagnitude < 1e-6f) fwdPlanar = Vector3.forward;
        Vector3 rgt = Vector3.Cross(Vector3.up, fwdPlanar).normalized;

        Vector3 fwd3D = m_CamOriCenterRot * Vector3.forward;

        Vector3 slotPos = m_CurSelectSlot.transform.position;
        float keepY = m_CamOriCenterPos.y;

        const float eps = 1e-5f;
        Vector3 targetPos;
        if (Mathf.Abs(fwd3D.y) >= eps)
        {
            float lambda = (slotPos.y - keepY) / fwd3D.y;
            targetPos = slotPos - fwd3D * lambda;
            targetPos.y = keepY;
        }
        else
        {
            Vector3 toSlotXZ = new Vector3(slotPos.x - m_CamOriCenterPos.x, 0f, slotPos.z - m_CamOriCenterPos.z);
            float lambdaXZ = Vector3.Dot(toSlotXZ, fwdPlanar);
            targetPos = new Vector3(
                slotPos.x - fwdPlanar.x * lambdaXZ,
                keepY,
                slotPos.z - fwdPlanar.z * lambdaXZ
            );
        }

        Vector3 delta = targetPos - m_CamOriCenterPos;
        Vector2 desiredMove = new Vector2(
            Vector3.Dot(delta, rgt),
            Vector3.Dot(delta, fwdPlanar)
        );

        float t = Time.deltaTime * Mathf.Max(0f, speed);
        m_Movement = Vector2.Lerp(m_Movement, desiredMove, t);

        m_Movement.x = Mathf.Clamp(m_Movement.x, -m_Boundary.x, m_Boundary.x);
        m_Movement.y = Mathf.Clamp(m_Movement.y, -m_Boundary.y, m_Boundary.y);
    }

    //-----------------------------------
    // 由“原始相机姿态 + 平面位移”驱动相机位置
    //-----------------------------------
    private void HandleCameraMovement()
    {
        if (m_CamHolder == null) return;

        Vector3 fwd = Vector3.ProjectOnPlane(m_CamOriCenterRot * Vector3.forward, Vector3.up).normalized;
        if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.forward;
        Vector3 rgt = Vector3.Cross(Vector3.up, fwd).normalized;

        Vector2 move2D = Vector2.zero;

        // 鼠标边缘平移
        if (GlobalInputManager.Instance.m_MousePos.y >= Screen.height - m_BorderThickness) move2D.y += 1f;
        if (GlobalInputManager.Instance.m_MousePos.y <= m_BorderThickness) move2D.y -= 1f;
        if (GlobalInputManager.Instance.m_MousePos.x <= m_BorderThickness) move2D.x -= 1f;
        if (GlobalInputManager.Instance.m_MousePos.x >= Screen.width - m_BorderThickness) move2D.x += 1f;

        // 摇杆/键盘平移
        Vector2 joy = GlobalInputManager.Instance.m_JoystickDelta;
        if (joy.sqrMagnitude > 0.01f) move2D += joy;
        if (move2D.sqrMagnitude > 1f) move2D.Normalize();

        m_Movement += move2D * m_PanSpeed * Time.deltaTime;

        m_Movement.x = Mathf.Clamp(m_Movement.x, -m_Boundary.x, m_Boundary.x);
        m_Movement.y = Mathf.Clamp(m_Movement.y, -m_Boundary.y, m_Boundary.y);

        Vector3 targetPos = m_CamOriCenterPos + rgt * m_Movement.x + fwd * m_Movement.y;
        m_CamHolder.position = targetPos;
        m_CamHolder.rotation = m_CamOriCenterRot;
    }

    //-----------------------------------
    // Cancel（按键）
    //-----------------------------------
    public void OnClickCancel()
    {
        if (GlobalInputManager.Instance.m_CancelKeyDown)
            LevelUIManager.Instance.m_TacticalUI.m_TowerActionPanel.Hide();
    }
   
    public TacticalSlot GetCurSelectSlot()
    {
        return m_CurSelectSlot;
    }

    //-----------------------------------
    // 订阅/解绑 TacticalSlot 的点击事件（由统一选择系统触发）
    //-----------------------------------
    private void SubscribeAllTacticalSlots()
    {
        m_SubscribedSlots.Clear();

        for (int i = 0; i < LevelCombatLevelManager.Instance.m_TacticalSlots.Count; i++)
        {
            TacticalSlot slot = LevelCombatLevelManager.Instance.m_TacticalSlots[i];
            if (slot == null) continue;

            // 只有具备 Selectable 能力的槽才订阅
            if (!slot.IsSelectable()) continue;

            slot.m_OnSelectEvent += OnSelectableClicked;
            slot.m_OnDeselectEvent += OnSelectableUnClicked;
            m_SubscribedSlots.Add(slot);
        }
    }

    private void UnsubscribeAllTacticalSlots()
    {
        for (int i = 0; i < m_SubscribedSlots.Count; i++)
        {
            TacticalSlot slot = m_SubscribedSlots[i];
            if (slot != null)
            {
                slot.m_OnSelectEvent -= OnSelectableClicked;
                slot.m_OnDeselectEvent -= OnSelectableUnClicked;
            }
        }
        m_SubscribedSlots.Clear();
    }

    //-----------------------------------
    // 统一点击事件回调 → 进入槽位操作 UI
    //-----------------------------------
    private void OnSelectableClicked(EntityBase clicked)
    {
        TacticalSlot slot = clicked as TacticalSlot;
        if (slot == null) return;

        SetWorkingState(DelployState.WaitSelectTactical);
        LevelUIManager.Instance.m_TacticalUI.ShowItemList(slot);
    }

    private void OnSelectableUnClicked(EntityBase clicked)
    {
        TacticalSlot slot = clicked as TacticalSlot;
        if (slot == null) return;
        SetWorkingState(DelployState.Deselect);
        LevelUIManager.Instance.m_TacticalUI.m_TowerActionPanel.Hide();
    }

    //-----------------------------------
    // 与统一选择系统同步当前选中（用于相机/状态）
    //-----------------------------------
    private void SyncCurrentFromManager()
    {
        if (LevelEntityManager.Instance == null) return;

        EntityBase current = LevelEntityManager.Instance.GetCurrentSelectable();
        TacticalSlot curSlot = current as TacticalSlot;

        if (curSlot != m_CurSelectSlot)
        {
            // 仅同步引用；高亮由管理器已处理
            m_CurSelectSlot = curSlot;
            if (m_CurSelectSlot != null)
                m_LastAvaiableSelectedSlot = m_CurSelectSlot;
        }
    }

    //-----------------------------------
    // 由中心 + 距离 + (Pitch,Yaw) 计算摄像机位姿（保留原实现）
    //-----------------------------------
    private void ComputeTacticalCamPose(Transform center,
                                        float distance,
                                        float tiltPitchDeg,
                                        out Vector3 outPos,
                                        out Quaternion outRot)
    {
        if (center == null)
        {
            Quaternion baseRotFallback = Quaternion.LookRotation(Vector3.left, Vector3.up);
            outRot = baseRotFallback * Quaternion.Euler(tiltPitchDeg, 0f, 0f);
            Vector3 camFwd = outRot * Vector3.forward;
            outPos = -camFwd * distance;
            return;
        }

        Vector3 baseForward = -center.right;
        Vector3 baseUp = center.up;

        if (baseForward.sqrMagnitude < 1e-6f) baseForward = Vector3.forward;
        if (baseUp.sqrMagnitude < 1e-6f) baseUp = Vector3.up;

        Quaternion baseRot = Quaternion.LookRotation(baseForward, baseUp);
        outRot = baseRot * Quaternion.Euler(tiltPitchDeg, 0f, 0f);

        Vector3 camForward = outRot * Vector3.forward;
        outPos = center.position - camForward * distance;
    }

    //-----------------------------------
    // 实时获取战术中心（优先列车中心，其次 GameMain）
    //-----------------------------------
    private Transform GetTacticalCenter()
    {
        UnitCore train = null;
        if (LevelUnitManager.Instance != null)
        {
            train = LevelUnitManager.Instance.GetHoverTrain();
        }
        if (train != null && train.GetCenter() != null)
        {
            return train.GetCenterTransform();
        }
        return GameMain.Instance != null ? GameMain.Instance.transform : null;
    }
}
*/