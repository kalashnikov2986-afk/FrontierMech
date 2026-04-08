using System;
using System.Collections.Generic;
using UnityEngine;

//----------------------------------------
// LevelCameraManager
// - 统一管理关卡摄像机的视角模式（FPS/TPS/TACTIC/子弹跟随）与挂载、同步、FOV 动画
// - 负责TPS防穿透、准星射线中心点、子弹跟随时的时停与复位
//----------------------------------------
public class LevelCameraManager : MonoBehaviour
{
    public enum ViewMode
    {
        FPS,
        TPS,
        CAM_FOLLOW
    }

    //-----------------------------------
    // 本地 Ease（替代 DOTween.Ease）
    //-----------------------------------
    private enum AnimEase
    {
        Linear = 0,
        InQuad = 1,
        OutQuad = 2,
        InOutQuad = 3,
    }

    //-----------------------------------
    // 子弹跟随
    //-----------------------------------
    private bool m_IsBulletCamActive = false;
    private GameObject m_CurrentBullet;

    public ViewMode m_ViewMode = ViewMode.FPS;
    public Transform m_CameraYawNode;
    public Transform m_CameraPitchNode;
    public Transform m_CameraCenterNode;

    [SerializeField] private Transform m_TPSCameraNodeIntend;
    [SerializeField] private Transform m_TPSCameraNode;
    [SerializeField] private Vector3 m_TPSCameraNonAimLocalOffset;
    [SerializeField] private Vector3 m_TPSCameraAimLocalOffset;

    public Camera m_Camera;
    public RadarDetector m_RadarDetector;

    private float m_CameraCenterDistance;
    private bool m_ValidCenterPos;
    private float m_TargetFOV;

    [SerializeField] protected TransformSync m_CameraSync;
    [SerializeField] protected Transform m_CameraHolder;

    [SerializeField] protected LayerMask m_CollisionMask;
    private GameObject m_CameraCenterObj;
    private Vector3 m_CameraCenterPos;
    private Vector3 m_TrajectoryPos;
    private bool m_bAim;

    //-----------------------------------
    // Sprint/Burst FOV
    //-----------------------------------
    private float m_BurstFovAdd = 12.0f;
    private float m_BurstFovIn = 0.24f;
    private float m_BurstFovOut = 0.48f;
    private float m_BurstFovPrev;

    public static LevelCameraManager Instance { get; private set; }

    //-----------------------------------
    // 手写动画：FOV
    //-----------------------------------
    private bool m_AimFovAnimActive = false;
    private float m_AimFovAnimElapsed = 0.0f;
    private float m_AimFovAnimDuration = 0.0f;
    private float m_AimFovAnimFrom = 0.0f;
    private float m_AimFovAnimTo = 0.0f;
    private AnimEase m_AimFovAnimEase = AnimEase.InOutQuad;

    //-----------------------------------
    // 手写动画：TPS 相机目标点 localPosition
    //-----------------------------------
    private bool m_TPSPosAnimActive = false;
    private float m_TPSPosAnimElapsed = 0.0f;
    private float m_TPSPosAnimDuration = 0.0f;
    private Vector3 m_TPSPosAnimFrom = Vector3.zero;
    private Vector3 m_TPSPosAnimTo = Vector3.zero;
    private AnimEase m_TPSPosAnimEase = AnimEase.InOutQuad;

    //-----------------------------------
    // 手写动画：CameraHolder local move / local rotate
    //-----------------------------------
    private bool m_HolderLocalMoveAnimActive = false;
    private float m_HolderLocalMoveAnimElapsed = 0.0f;
    private float m_HolderLocalMoveAnimDuration = 0.0f;
    private Vector3 m_HolderLocalMoveAnimFrom = Vector3.zero;
    private Vector3 m_HolderLocalMoveAnimTo = Vector3.zero;
    private AnimEase m_HolderLocalMoveAnimEase = AnimEase.InOutQuad;

    private bool m_HolderLocalRotAnimActive = false;
    private float m_HolderLocalRotAnimElapsed = 0.0f;
    private float m_HolderLocalRotAnimDuration = 0.0f;
    private Quaternion m_HolderLocalRotAnimFrom = Quaternion.identity;
    private Quaternion m_HolderLocalRotAnimTo = Quaternion.identity;
    private AnimEase m_HolderLocalRotAnimEase = AnimEase.InOutQuad;

    //-----------------------------------
    // 手写动画：Burst FOV Sequence（In / Hold / Out）
    //-----------------------------------
    private bool m_BurstFovAnimActive = false;
    private float m_BurstFovAnimElapsed = 0.0f;
    private float m_BurstFovAnimIn = 0.0f;
    private float m_BurstFovAnimHold = 0.0f;
    private float m_BurstFovAnimOut = 0.0f;
    private float m_BurstFovAnimStart = 0.0f;
    private float m_BurstFovAnimPeak = 0.0f;
    private float m_BurstFovAnimEnd = 0.0f;

    //-----------------------------------
    // Awake
    //-----------------------------------
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }

    //-----------------------------------
    // OnDestroy
    //-----------------------------------
    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    //-----------------------------------
    // Initialize
    //-----------------------------------
    protected void Initialize()
    {
    }

    //-----------------------------------
    // SetUnitCore
    //-----------------------------------
    public void SetUnitCore(UnitCore uc)
    {
        if (uc == null || uc.GetAttachment() == null)
            return;

        m_CameraCenterNode = uc.GetAttachment().m_CameraCenterNode;
        if (m_TPSCameraNodeIntend != null)
        {
            m_TPSCameraNodeIntend.localPosition = uc.GetAttachment().m_TPSCameraOffset;
            m_TPSCameraNonAimLocalOffset = uc.GetAttachment().m_TPSCameraOffset;
            m_TPSCameraAimLocalOffset = uc.GetAttachment().m_TPSAimCameraOffset;
        }
        SetCameraView(ViewMode.TPS, true);
    }

    //-----------------------------------
    // GetViewMode
    //-----------------------------------
    public ViewMode GetViewMode()
    {
        return m_ViewMode;
    }

    //-----------------------------------
    // SetCameraView
    //-----------------------------------
    public void SetCameraView(ViewMode vm, bool bForce = false)
    {
        if ((m_ViewMode == vm && !bForce) || m_CameraHolder == null || m_Camera == null)
            return;

        Camera cam = m_Camera;

        if (vm == ViewMode.FPS)
        {
            if (m_CameraSync != null)
            {
                m_CameraSync.SetSyncSource(null);
                m_CameraSync.enabled = false;
            }

            if (m_CameraPitchNode != null)
            {
                m_CameraHolder.SetParent(m_CameraPitchNode, false);

                StartHolderLocalMoveAnim(
                    Vector3.zero,
                    0.35f,
                    AnimEase.InOutQuad);

                StartHolderLocalRotAnim(
                    Quaternion.identity,
                    0.35f,
                    AnimEase.InOutQuad);
            }

            StopAimFovAnim(false);
            StopBurstFovAnim(false);
            cam.fieldOfView = GameConstants.m_GameplayFOV;
        }
        else if (vm == ViewMode.TPS)
        {
            StopHolderLocalMoveAnim(false);
            StopHolderLocalRotAnim(false);

            if (m_CameraSync != null)
            {
                m_CameraSync.SetSyncSource(m_CameraCenterNode);
                m_CameraSync.enabled = true;
            }

            if (m_TPSCameraNode != null)
            {
                m_CameraHolder.SetParent(m_TPSCameraNode, false);
                m_CameraHolder.localPosition = Vector3.zero;
                m_CameraHolder.localRotation = Quaternion.identity;
                if (m_CameraSync != null)
                    m_CameraSync.SyncImmediately();
            }

            StopAimFovAnim(false);
            StopBurstFovAnim(false);
            cam.fieldOfView = GameConstants.m_GameplayFOV;
        }
        else if (vm == ViewMode.CAM_FOLLOW)
        {
            StopHolderLocalMoveAnim(false);
            StopHolderLocalRotAnim(false);

            if (m_CameraSync != null)
            {
                m_CameraSync.SetSyncSource(null);
                m_CameraSync.enabled = false;
            }

            m_CameraHolder.SetParent(null, true);
        }

        m_ViewMode = vm;
    }

    //-----------------------------------
    // Update
    //-----------------------------------
    private void Update()
    {
        if (GameMain.Instance != null && GameMain.Instance.IsPauseGame())
            return;

        UpdateAimFovAnim();
        UpdateTPSPosAnim();
        UpdateHolderLocalMoveAnim();
        UpdateHolderLocalRotAnim();
        UpdateBurstFovAnim();

        if (m_ViewMode == ViewMode.TPS)
        {
            if (m_TPSCameraNodeIntend != null && m_CameraPitchNode != null && m_TPSCameraNode != null)
            {
                Vector3 intendedPosition = m_TPSCameraNodeIntend.position;

                if (Physics.Linecast(m_CameraPitchNode.position, intendedPosition, out RaycastHit hit, m_CollisionMask))
                {
                    if (!hit.collider.isTrigger)
                    {
                        Vector3 dir = (m_CameraPitchNode.position - intendedPosition).normalized;
                        intendedPosition = hit.point + dir * 1.0f;
                    }
                }

                m_TPSCameraNode.position = intendedPosition;
            }
        }

        CrossHairCast();

        if (m_ViewMode == ViewMode.CAM_FOLLOW && m_CurrentBullet != null && m_CameraHolder != null)
        {
            Vector3 followPos = m_CurrentBullet.transform.position - m_CurrentBullet.transform.forward * 2.0f;
            m_CameraHolder.position = Vector3.Lerp(
                m_CameraHolder.position,
                followPos,
                Time.unscaledDeltaTime * 5.0f);

            m_CameraHolder.rotation = Quaternion.LookRotation(m_CurrentBullet.transform.forward, Vector3.up);
        }
    }

    //-----------------------------------
    // CrossHairCast
    //-----------------------------------
    private void CrossHairCast()
    {
        if (m_Camera == null)
            return;

        Vector2 screenPos;

        if (LevelUIManager.Instance != null &&
            LevelUIManager.Instance.m_CombatUI != null &&
            LevelUIManager.Instance.m_CombatUI.m_CrosshairPanel != null &&
            LevelUIManager.Instance.m_CombatUI.m_CrosshairPanel.m_CrossHairRoot != null)
        {
            screenPos = RectTransformUtility.WorldToScreenPoint(
                null,
                LevelUIManager.Instance.m_CombatUI.m_CrosshairPanel.m_CrossHairRoot.position);
        }
        else
        {
            screenPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        Ray ray = m_Camera.ScreenPointToRay(screenPos);

        if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                Mathf.Infinity,
                GameConstants.ProjectileSideACollideLayerMask |
                GameConstants.DamageTargetBLayerMask |
                GameConstants.DamageTargetCLayerMask |
                GameConstants.DamageTargetLayerMask |
                GameConstants.ObstacleLayerMask |
                GameConstants.GroundLayerMask,
                QueryTriggerInteraction.Ignore))
        {
            m_CameraCenterPos = hit.point;
            m_CameraCenterObj = hit.transform.gameObject;
            m_CameraCenterDistance = Mathf.Max(5.0f, hit.distance);
            m_ValidCenterPos = true;
        }
        else
        {
            m_CameraCenterDistance = 1000.0f;
            m_CameraCenterPos = m_Camera.transform.position + m_Camera.transform.forward * m_CameraCenterDistance;
            m_CameraCenterObj = null;
            m_ValidCenterPos = false;
        }
    }

    //-----------------------------------
    // GetCameraCenterObjWithPlayerDistance
    //-----------------------------------
    public GameObject GetCameraCenterObjWithPlayerDistance(float dist)
    {
        if (m_CameraCenterObj == null)
            return null;

        Transform cur = LevelUnitManager.Instance != null
            ? LevelUnitManager.Instance.GetCurrentControl() != null
                ? LevelUnitManager.Instance.GetCurrentControl().transform
                : null
            : null;

        if (cur == null)
            return null;

        return Vector3.Distance(cur.position, m_CameraCenterObj.transform.position) < dist
            ? m_CameraCenterObj
            : null;
    }

    //-----------------------------------
    // GetCameraCenterDistance / GetCameraCenterPt / 轨迹点存取
    //-----------------------------------
    public float GetCameraCenterDistance()
    {
        return m_CameraCenterDistance;
    }

    public Vector3 GetCameraCenterPt(out bool bValid)
    {
        bValid = m_ValidCenterPos;
        return m_CameraCenterPos;
    }

    public Vector3 GetTrajectoryPt()
    {
        return m_TrajectoryPos;
    }

    public void SetTrajectoryPt(Vector3 trajectroyPt)
    {
        m_TrajectoryPos = trajectroyPt;
    }

    //-----------------------------------
    // GetCamera / GetCameraHolder
    //-----------------------------------
    public Camera GetCamera()
    {
        return m_Camera;
    }

    public Transform GetCameraHolder()
    {
        return m_CameraHolder;
    }

    //-----------------------------------
    // IsAim / Aim
    //-----------------------------------
    public bool IsAim()
    {
        return m_bAim;
    }

    public void Aim(bool bAim, float AimFOV)
    {
        StopBurstFovAnim(false);

        if (LevelCombatLevelManager.Instance != null &&
            LevelCombatLevelManager.Instance.m_LevelCombatEffect != null)
        {
            LevelCombatLevelManager.Instance.m_LevelCombatEffect.SetShowTargetOutline(bAim);
        }

        m_bAim = bAim;

        if (m_Camera == null)
            return;

        //-----------------------------------
        // ① FOV 插值
        //-----------------------------------
        float targetFOV = bAim ? AimFOV : GameConstants.m_GameplayFOV;
        if (!Mathf.Approximately(m_Camera.fieldOfView, targetFOV))
        {
            m_TargetFOV = targetFOV;
            StartAimFovAnim(
                m_TargetFOV,
                GameConstants.m_AimSpeed,
                AnimEase.InOutQuad);
        }

        //-----------------------------------
        // ② TPS 相机位置插值
        //-----------------------------------
        if (m_TPSCameraNodeIntend != null)
        {
            Vector3 targetLocalPos = bAim
                ? m_TPSCameraAimLocalOffset
                : m_TPSCameraNonAimLocalOffset;

            StartTPSPosAnim(
                targetLocalPos,
                GameConstants.m_AimSpeed,
                AnimEase.InOutQuad);
        }
    }

    //-----------------------------------
    // GetCameraForwardOffset
    //-----------------------------------
    public Vector3 GetCameraForwardOffset()
    {
        if (m_Camera == null)
            return Vector3.zero;

        if (m_ViewMode == ViewMode.FPS)
            return m_Camera.transform.forward * 4.0f;

        if (m_ViewMode == ViewMode.TPS)
            return m_Camera.transform.forward * 12.0f;

        return Vector3.zero;
    }

    //-----------------------------------
    // EnableBulletCam / DisableBulletCam / IsBulletCamActive
    //-----------------------------------
    public void EnableBulletCam(GameObject bullet)
    {
        if (bullet == null || m_CameraHolder == null)
            return;

        m_CurrentBullet = bullet;
        m_IsBulletCamActive = true;
        SetCameraView(ViewMode.CAM_FOLLOW);

        Time.timeScale = GameConstants.m_BulletTimeSlow;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;
    }

    public void DisableBulletCam()
    {
        if (m_ViewMode != ViewMode.CAM_FOLLOW)
            return;

        m_CurrentBullet = null;
        m_IsBulletCamActive = false;

        Time.timeScale = 1.0f;
        Time.fixedDeltaTime = 0.02f;

        SetCameraView(ViewMode.TPS);
        if (m_TPSCameraNode != null && m_CameraHolder != null)
        {
            m_CameraHolder.SetParent(m_TPSCameraNode, false);

            StartHolderLocalMoveAnim(
                Vector3.zero,
                0.5f,
                AnimEase.OutQuad);

            StartHolderLocalRotAnim(
                Quaternion.identity,
                0.5f,
                AnimEase.OutQuad);
        }
    }

    public bool IsBulletCamActive()
    {
        return m_IsBulletCamActive;
    }

    //-----------------------------------
    // RotateCamera / SetCameraDir
    //-----------------------------------
    public void RotateCamera(float cameraYaw, float cameraPitch)
    {
        if (m_ViewMode == ViewMode.FPS || m_ViewMode == ViewMode.TPS)
        {
            if (m_CameraYawNode != null)
                m_CameraYawNode.localEulerAngles = new Vector3(0.0f, cameraYaw, 0.0f);

            if (m_CameraPitchNode != null)
                m_CameraPitchNode.localEulerAngles = new Vector3(cameraPitch, 0.0f, 0.0f);
        }
    }

    public void SetCameraDir(Vector3 forward)
    {
        if (m_CameraYawNode == null)
            return;

        forward.y = 0.0f;
        if (forward.sqrMagnitude < 1e-6f)
            return;

        forward.Normalize();
        m_CameraYawNode.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    //-----------------------------------
    // TriggerBurstFov
    //-----------------------------------
    public void TriggerBurstFov(float totalDuration)
    {
        if (m_Camera == null)
            return;

        if (m_IsBulletCamActive)
            return;

        float duration = Mathf.Max(0.0f, totalDuration);

        m_BurstFovPrev = m_Camera.fieldOfView;

        StopBurstFovAnim(false);
        StopAimFovAnim(false);

        float inT = Mathf.Max(0.01f, m_BurstFovIn);
        float outT = Mathf.Max(0.01f, m_BurstFovOut);
        float holdT = Mathf.Max(0.0f, duration - inT - outT);
        float peak = m_BurstFovPrev + m_BurstFovAdd;

        m_BurstFovAnimActive = true;
        m_BurstFovAnimElapsed = 0.0f;
        m_BurstFovAnimIn = inT;
        m_BurstFovAnimHold = holdT;
        m_BurstFovAnimOut = outT;
        m_BurstFovAnimStart = m_BurstFovPrev;
        m_BurstFovAnimPeak = peak;
        m_BurstFovAnimEnd = m_BurstFovPrev;
    }

    //-----------------------------------
    // GetRadarDetector
    //-----------------------------------
    public RadarDetector GetRadarDetector()
    {
        return m_RadarDetector;
    }

    public TransformSync GetTransformSync()
    {
        return m_CameraSync;
    }

    //-----------------------------------
    // 动画辅助：Aim FOV
    //-----------------------------------
    private void StartAimFovAnim(float target, float duration, AnimEase ease)
    {
        if (m_Camera == null)
            return;

        if (duration <= 0.0f)
        {
            m_Camera.fieldOfView = target;
            m_AimFovAnimActive = false;
            return;
        }

        m_AimFovAnimFrom = m_Camera.fieldOfView;
        m_AimFovAnimTo = target;
        m_AimFovAnimDuration = duration;
        m_AimFovAnimElapsed = 0.0f;
        m_AimFovAnimEase = ease;
        m_AimFovAnimActive = true;
    }

    private void UpdateAimFovAnim()
    {
        if (!m_AimFovAnimActive || m_Camera == null)
            return;

        m_AimFovAnimElapsed += Time.deltaTime;

        float t = Mathf.Clamp01(m_AimFovAnimElapsed / Mathf.Max(0.0001f, m_AimFovAnimDuration));
        float easedT = EvaluateEase(t, m_AimFovAnimEase);

        m_Camera.fieldOfView = Mathf.LerpUnclamped(m_AimFovAnimFrom, m_AimFovAnimTo, easedT);

        if (t >= 1.0f)
        {
            m_Camera.fieldOfView = m_AimFovAnimTo;
            m_AimFovAnimActive = false;
        }
    }

    private void StopAimFovAnim(bool complete)
    {
        if (!m_AimFovAnimActive)
            return;

        if (complete && m_Camera != null)
            m_Camera.fieldOfView = m_AimFovAnimTo;

        m_AimFovAnimActive = false;
    }

    //-----------------------------------
    // 动画辅助：TPS Pos
    //-----------------------------------
    private void StartTPSPosAnim(Vector3 target, float duration, AnimEase ease)
    {
        if (m_TPSCameraNodeIntend == null)
            return;

        if (duration <= 0.0f)
        {
            m_TPSCameraNodeIntend.localPosition = target;
            m_TPSPosAnimActive = false;
            return;
        }

        m_TPSPosAnimFrom = m_TPSCameraNodeIntend.localPosition;
        m_TPSPosAnimTo = target;
        m_TPSPosAnimDuration = duration;
        m_TPSPosAnimElapsed = 0.0f;
        m_TPSPosAnimEase = ease;
        m_TPSPosAnimActive = true;
    }

    private void UpdateTPSPosAnim()
    {
        if (!m_TPSPosAnimActive || m_TPSCameraNodeIntend == null)
            return;

        m_TPSPosAnimElapsed += Time.deltaTime;

        float t = Mathf.Clamp01(m_TPSPosAnimElapsed / Mathf.Max(0.0001f, m_TPSPosAnimDuration));
        float easedT = EvaluateEase(t, m_TPSPosAnimEase);

        m_TPSCameraNodeIntend.localPosition = Vector3.LerpUnclamped(m_TPSPosAnimFrom, m_TPSPosAnimTo, easedT);

        if (t >= 1.0f)
        {
            m_TPSCameraNodeIntend.localPosition = m_TPSPosAnimTo;
            m_TPSPosAnimActive = false;
        }
    }

    //-----------------------------------
    // 动画辅助：Holder Local Move
    //-----------------------------------
    private void StartHolderLocalMoveAnim(Vector3 target, float duration, AnimEase ease)
    {
        if (m_CameraHolder == null)
            return;

        if (duration <= 0.0f)
        {
            m_CameraHolder.localPosition = target;
            m_HolderLocalMoveAnimActive = false;
            return;
        }

        m_HolderLocalMoveAnimFrom = m_CameraHolder.localPosition;
        m_HolderLocalMoveAnimTo = target;
        m_HolderLocalMoveAnimDuration = duration;
        m_HolderLocalMoveAnimElapsed = 0.0f;
        m_HolderLocalMoveAnimEase = ease;
        m_HolderLocalMoveAnimActive = true;
    }

    private void UpdateHolderLocalMoveAnim()
    {
        if (!m_HolderLocalMoveAnimActive || m_CameraHolder == null)
            return;

        m_HolderLocalMoveAnimElapsed += Time.deltaTime;

        float t = Mathf.Clamp01(m_HolderLocalMoveAnimElapsed / Mathf.Max(0.0001f, m_HolderLocalMoveAnimDuration));
        float easedT = EvaluateEase(t, m_HolderLocalMoveAnimEase);

        m_CameraHolder.localPosition = Vector3.LerpUnclamped(
            m_HolderLocalMoveAnimFrom,
            m_HolderLocalMoveAnimTo,
            easedT);

        if (t >= 1.0f)
        {
            m_CameraHolder.localPosition = m_HolderLocalMoveAnimTo;
            m_HolderLocalMoveAnimActive = false;
        }
    }

    private void StopHolderLocalMoveAnim(bool complete)
    {
        if (!m_HolderLocalMoveAnimActive)
            return;

        if (complete && m_CameraHolder != null)
            m_CameraHolder.localPosition = m_HolderLocalMoveAnimTo;

        m_HolderLocalMoveAnimActive = false;
    }

    //-----------------------------------
    // 动画辅助：Holder Local Rotate
    //-----------------------------------
    private void StartHolderLocalRotAnim(Quaternion target, float duration, AnimEase ease)
    {
        if (m_CameraHolder == null)
            return;

        if (duration <= 0.0f)
        {
            m_CameraHolder.localRotation = target;
            m_HolderLocalRotAnimActive = false;
            return;
        }

        m_HolderLocalRotAnimFrom = m_CameraHolder.localRotation;
        m_HolderLocalRotAnimTo = target;
        m_HolderLocalRotAnimDuration = duration;
        m_HolderLocalRotAnimElapsed = 0.0f;
        m_HolderLocalRotAnimEase = ease;
        m_HolderLocalRotAnimActive = true;
    }

    private void UpdateHolderLocalRotAnim()
    {
        if (!m_HolderLocalRotAnimActive || m_CameraHolder == null)
            return;

        m_HolderLocalRotAnimElapsed += Time.deltaTime;

        float t = Mathf.Clamp01(m_HolderLocalRotAnimElapsed / Mathf.Max(0.0001f, m_HolderLocalRotAnimDuration));
        float easedT = EvaluateEase(t, m_HolderLocalRotAnimEase);

        float rotT = Mathf.Clamp01(easedT);
        m_CameraHolder.localRotation = Quaternion.Slerp(
            m_HolderLocalRotAnimFrom,
            m_HolderLocalRotAnimTo,
            rotT);

        if (t >= 1.0f)
        {
            m_CameraHolder.localRotation = m_HolderLocalRotAnimTo;
            m_HolderLocalRotAnimActive = false;
        }
    }

    private void StopHolderLocalRotAnim(bool complete)
    {
        if (!m_HolderLocalRotAnimActive)
            return;

        if (complete && m_CameraHolder != null)
            m_CameraHolder.localRotation = m_HolderLocalRotAnimTo;

        m_HolderLocalRotAnimActive = false;
    }

    //-----------------------------------
    // 动画辅助：Burst FOV
    //-----------------------------------
    private void UpdateBurstFovAnim()
    {
        if (!m_BurstFovAnimActive || m_Camera == null)
            return;

        m_BurstFovAnimElapsed += Time.deltaTime;

        float inEnd = m_BurstFovAnimIn;
        float holdEnd = inEnd + m_BurstFovAnimHold;
        float outEnd = holdEnd + m_BurstFovAnimOut;

        if (m_BurstFovAnimElapsed <= inEnd)
        {
            float tIn = Mathf.Clamp01(m_BurstFovAnimElapsed / Mathf.Max(0.0001f, m_BurstFovAnimIn));
            float easedIn = EvaluateEase(tIn, AnimEase.OutQuad);

            m_Camera.fieldOfView = Mathf.LerpUnclamped(
                m_BurstFovAnimStart,
                m_BurstFovAnimPeak,
                easedIn);
        }
        else if (m_BurstFovAnimElapsed <= holdEnd)
        {
            m_Camera.fieldOfView = m_BurstFovAnimPeak;
        }
        else if (m_BurstFovAnimElapsed <= outEnd)
        {
            float outElapsed = m_BurstFovAnimElapsed - holdEnd;
            float tOut = Mathf.Clamp01(outElapsed / Mathf.Max(0.0001f, m_BurstFovAnimOut));
            float easedOut = EvaluateEase(tOut, AnimEase.InQuad);

            m_Camera.fieldOfView = Mathf.LerpUnclamped(
                m_BurstFovAnimPeak,
                m_BurstFovAnimEnd,
                easedOut);
        }
        else
        {
            m_Camera.fieldOfView = m_BurstFovAnimEnd;
            m_BurstFovAnimActive = false;
        }
    }

    private void StopBurstFovAnim(bool complete)
    {
        if (!m_BurstFovAnimActive)
            return;

        if (complete && m_Camera != null)
            m_Camera.fieldOfView = m_BurstFovAnimEnd;

        m_BurstFovAnimActive = false;
    }

    //-----------------------------------
    // Ease
    //-----------------------------------
    private float EvaluateEase(float t, AnimEase ease)
    {
        t = Mathf.Clamp01(t);

        if (ease == AnimEase.Linear)
            return t;

        if (ease == AnimEase.InQuad)
            return t * t;

        if (ease == AnimEase.OutQuad)
            return 1.0f - (1.0f - t) * (1.0f - t);

        if (ease == AnimEase.InOutQuad)
        {
            if (t < 0.5f)
                return 2.0f * t * t;

            return 1.0f - Mathf.Pow(-2.0f * t + 2.0f, 2.0f) * 0.5f;
        }

        return t;
    }
}