using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MarkerUIItem : MonoBehaviour
{
    //-----------------------------------
    // MarkerUIItem - Runtime Cache
    //-----------------------------------
    private float m_LastHp = -9999f;
    private float m_LastHpMax = -9999f;
    private float m_LastShield = -9999f;
    private float m_LastShieldMax = -9999f;

    // 只调这一个：投影缩放常数（k / z）
    [SerializeField] private float m_ProjScaleK = 12.0f;

    public enum MarkerUIItemType
    {
        None,
        Unit,
        Lock,
        Entity,
    }

    public MarkerUIItemType m_CombatUIGenericType = MarkerUIItemType.None;

    [SerializeField]
    private RectTransform m_Rect;

    //UI Properties
    public RectTransform m_OnScreenUI;
    public RectTransform m_OffScreenUI;

    //OnScreen
    //Unit
    public RectTransform m_OnScreenUnit;
    public TextMeshProUGUI m_OnScreen_UnitName;
    public GenericProgressUI m_OnScreen_UnitShield;
    public GenericProgressUI m_OnScreen_UnitHP;
    public Image m_OnScreen_UnitFrame;
    public Image m_OnScreen_UnitIcon;
    public Image m_OnScreenFlashImage;

    //Item
    public RectTransform m_OnScreenEntity;
    public TextMeshProUGUI m_OnScreen_EntityName;
    public TextMeshProUGUI m_OnScreen_EntityDistance;
    public Image m_OnScreen_EntityIcon;
    public PulsingDot[] m_OnScreen_EntityDot;
    public GameObject m_OnScreenDot;
    

    //Lock
    public RectTransform m_OnScreenLock;
    public Image m_OnScreen_LockImg;

    //OffScreen
    //Unit
    public RectTransform m_OffScreenUnit;
    public Image m_OffScreen_UnitIcon;
    //Item
    public RectTransform m_OffScreenEntity;
    public Image m_OffScreen_EntityIcon;
    public Image m_OffScreenFlashImage;
    private EntityBase m_EntityBase;
    //Unit
    private UnitCore m_UnitCore;
    private float m_LastTargetFocusTime = float.NegativeInfinity;

    public const float TargetOffScreenBuffer = 0.15f;
    public bool m_bCanRecycle = false;
    private const float m_Padding = 24f;

    [SerializeField] private float m_MaxScale = 2f; // Initial large scale
    [SerializeField] private float m_MinScale = 1f; // Final small scale
    [SerializeField] private float m_MaxRotation = 90f; // Initial rotation angle


    [Header("FX Root（不要直接用 m_Rect 做出生缩放，避免和投影缩放冲突）")]
    [SerializeField] private RectTransform m_EffectRoot;
    [SerializeField] private CanvasGroup m_EffectCanvasGroup;

    [Header("FX Time")]
    [SerializeField] private bool m_UseUnscaledFxTime = true;

    [Header("Spawn Intro FX")]
    [SerializeField] private float m_ScaleStartScale = 1.35f;
    [SerializeField] private float m_ScaleEndScale = 1.0f;
    [SerializeField] private float m_ScaleStartAlpha = 0.0f;
    [SerializeField] private float m_ScaleEndAlpha = 1.0f;
    [SerializeField] private float m_ScaleDuration = 0.18f;

    [Header("Flash FX")]
    [SerializeField] private Color m_FlashColor = Color.white;
    [SerializeField][Range(0.0f, 1.0f)] private float m_FlashPeakAlpha = 0.75f;
    [SerializeField][Range(0.0f, 1.0f)] private float m_FlashEndAlpha = 0.0f;
    [SerializeField] private float m_FlashFadeInTime = 0.04f;
    [SerializeField] private float m_FlashFadeOutTime = 0.12f;

    //-----------------------------------
    // FX Runtime
    //-----------------------------------
    private enum ScaleFxMode
    {
        None,
        ScaleIn,
        ScaleOut
    }

    private enum FlashFxMode
    {
        None,
        FadeIn,
        FadeOut
    }

    private ScaleFxMode m_ScaleFxMode = ScaleFxMode.None;
    private FlashFxMode m_FlashFxMode = FlashFxMode.None;

    private float m_ScaleFxElapsed = 0.0f;
    private float m_ScaleFxDurationRuntime = 0.0f;
    private float m_ScaleFxFromScale = 1.0f;
    private float m_ScaleFxToScale = 1.0f;
    private float m_ScaleFxFromAlpha = 1.0f;
    private float m_ScaleFxToAlpha = 1.0f;

    private float m_FlashFxElapsed = 0.0f;
    private float m_FlashFxDurationRuntime = 0.0f;
    private float m_FlashFxFromAlpha = 0.0f;
    private float m_FlashFxToAlpha = 0.0f;

    public void Initialize()
    {
        RecycleFromUse();
    }

    public void RecycleFromUse()
    {
        ResetVisualFxImmediate();

        m_CombatUIGenericType = MarkerUIItemType.None;
        m_Rect.localPosition = Vector3.zero;
        m_Rect.localScale = Vector3.one;

        // 重置缓存，避免对象池复用导致 SetValue 不触发/闪旧值
        m_LastHp = -9999f;
        m_LastHpMax = -9999f;
        m_LastShield = -9999f;
        m_LastShieldMax = -9999f;

        gameObject.SetActive(false);
        m_OnScreenUI.gameObject.SetActive(false);
        m_OffScreenUI.gameObject.SetActive(false);
        ResetUnit();
        ResetItem();
        ResetLock();
    }

    private void ResetLock()
    {
        m_OnScreenLock.gameObject.SetActive(false);
        m_OnScreen_LockImg.gameObject.SetActive(false);
    }

    private void ResetItem()
    {
        m_OnScreenEntity.gameObject.SetActive(false);
        m_OnScreen_EntityName.gameObject.SetActive(false);
        m_OnScreen_EntityDistance.gameObject.SetActive(false);
        m_OnScreen_EntityIcon.gameObject.SetActive(false);
        m_OnScreenDot.gameObject.SetActive(false);

        m_OnScreen_EntityIcon.color = Color.white;
        m_OffScreen_EntityIcon.color = Color.white;

        for (int i = 0; i < m_OnScreen_EntityDot.Length; i++)
            m_OnScreen_EntityDot[i].gameObject.SetActive(false);

        m_OffScreenEntity.gameObject.SetActive(false);
        m_OffScreen_EntityIcon.gameObject.SetActive(false);
    }

    private void ResetUnit()
    {
        m_OnScreenUnit.gameObject.SetActive(false);
        m_OnScreen_UnitName.gameObject.SetActive(false);
        m_OnScreen_UnitShield.gameObject.SetActive(false);
        m_OnScreen_UnitHP.gameObject.SetActive(false);
        m_OnScreen_UnitFrame.gameObject.SetActive(false);
        m_OnScreen_UnitIcon.gameObject.SetActive(false);

        m_OffScreenUnit.gameObject.SetActive(false);
        m_OffScreen_UnitIcon.gameObject.SetActive(false);
    }

    public void InitializeForUnit(UnitCore uc)
    {
        m_bCanRecycle = false;
        m_LastTargetFocusTime = float.NegativeInfinity;
        m_UnitCore = uc;
        m_CombatUIGenericType = MarkerUIItemType.Unit;
        gameObject.SetActive(true);

        m_OnScreenUnit.gameObject.SetActive(true);
        m_OffScreenUnit.gameObject.SetActive(true);

        if (uc.GetUnitData().IsVisualMarker(GameConstants.UnitVisualMarkerMask.Name))
            m_OnScreen_UnitName.gameObject.SetActive(true);

        if (uc.GetUnitData().IsVisualMarker(GameConstants.UnitVisualMarkerMask.HPShieldBar))
        {
            m_OnScreen_UnitShield.gameObject.SetActive(true);
            m_OnScreen_UnitHP.gameObject.SetActive(true);
        }

        if (uc.GetUnitData().IsVisualMarker(GameConstants.UnitVisualMarkerMask.Frame))
            m_OnScreen_UnitFrame.gameObject.SetActive(true);

        if (uc.GetUnitData().IsVisualMarker(GameConstants.UnitVisualMarkerMask.Icon))
        {
            m_OnScreen_UnitIcon.sprite = PrefabManager.Instance.GetValidIcon((int)uc.GetUnitData().GetIconIndex());
            m_OnScreen_UnitIcon.gameObject.SetActive(true);
        }

        // 初次立刻对齐一次，避免对象池复用的旧值影响
        RefreshUnitBars(true);
    }

    public void InitializeForEntity(EntityBase entity)
    {
        m_bCanRecycle = false;

        gameObject.SetActive(true);
        m_CombatUIGenericType = MarkerUIItemType.Entity;

        m_OnScreenEntity.gameObject.SetActive(true);
        m_OffScreenEntity.gameObject.SetActive(true);

        if (entity.IsVisualMarker(GameConstants.EntityVisualMarkerMask.Name))
            m_OnScreen_EntityName.gameObject.SetActive(true);

        if (entity.IsVisualMarker(GameConstants.EntityVisualMarkerMask.Dot))
        {
            m_OnScreenDot.gameObject.SetActive(true);
            int index = entity.GetMarkerDotType();
            if (m_OnScreen_EntityDot.Length > index)
                m_OnScreen_EntityDot[index].gameObject.SetActive(true);
        }

        if (entity.IsVisualMarker(GameConstants.EntityVisualMarkerMask.Icon))
        {
            m_OnScreen_EntityIcon.sprite = PrefabManager.Instance.GetValidIcon((int)entity.GetIconIndex());
            m_OnScreen_EntityIcon.color = entity.GetIconColor();
            m_OnScreen_EntityIcon.gameObject.SetActive(true);

            m_OffScreen_EntityIcon.sprite = m_OnScreen_EntityIcon.sprite;
            m_OffScreen_EntityIcon.color = entity.GetIconColor();
            m_OffScreen_EntityIcon.gameObject.SetActive(true);
        }
        m_EntityBase = entity;
        entity.SetMarker(this);
    }

    public void InitializeForLock(UnitCore unitCore)
    {
        gameObject.SetActive(true);
        m_CombatUIGenericType = MarkerUIItemType.Lock;
        m_OnScreenLock.gameObject.SetActive(true);
        m_OnScreen_LockImg.gameObject.SetActive(true);
    }

    public void PlayLocked()
    {
        if (m_OnScreen_LockImg != null)
        {
            m_OnScreen_LockImg.color = GameConstants.Instance.m_LockedColor;
            m_OnScreen_LockImg.transform.localScale = new Vector3(m_MinScale, m_MinScale, 1f);
            m_OnScreen_LockImg.transform.localRotation = Quaternion.Euler(0, 0, 0);
        }
    }

    public void PlayLocking()
    {
        m_OnScreen_LockImg.transform.localScale = Vector3.one * m_MaxScale;
        m_OnScreen_LockImg.transform.localRotation = Quaternion.Euler(0, 0, m_MaxRotation);

        if (m_OnScreen_LockImg != null)
            m_OnScreen_LockImg.color = GameConstants.Instance.m_DefaultColor;
    }

    public void SetLockValue(float normalizedValue)
    {
        float scaleValue = Mathf.Lerp(m_MaxScale, m_MinScale, normalizedValue);
        float rotationValue = Mathf.Lerp(m_MaxRotation, 0f, normalizedValue);

        m_OnScreen_LockImg.transform.localScale = new Vector3(scaleValue, scaleValue, 1f);
        m_OnScreen_LockImg.transform.localRotation = Quaternion.Euler(0, 0, rotationValue);
    }

    public void UpdateLockUI(RadarDetector.LockInfo target)
    {
        Vector3 targetPosition = target.m_DamageTarget.transform.position;
        Camera cam = LevelCameraManager.Instance.m_Camera;
        if (cam == null) return;

        Vector3 wp = target.m_DamageTarget.transform.position;
        Vector3 screenPos = cam.WorldToScreenPoint(wp);
        bool isOnScreen = screenPos.z > 0 && screenPos.x > 0 && screenPos.x < Screen.width && screenPos.y > 0 && screenPos.y < Screen.height;

        if (isOnScreen)
        {
            ApplyProjectionScale(cam, wp);
            m_OnScreenUI.gameObject.SetActive(true);
            m_OnScreenUI.position = screenPos;
        }
        else
        {
            m_OnScreenUI.gameObject.SetActive(false);
        }
    }

    public void UpdateUnitUI(bool bCurrentFocus)
    {
        if (m_UnitCore == null || m_UnitCore.GetBasicSystem().IsDead())
        {
            m_bCanRecycle = true;
            return;
        }

        if (bCurrentFocus)
            m_LastTargetFocusTime = Time.time;

        m_LastTargetFocusTime = Mathf.Max(m_LastTargetFocusTime, m_UnitCore.GetCombatSystem().GetLastTimeAttackedByPlayer());

        Camera cam = LevelCameraManager.Instance.m_Camera;
        if (cam == null) return;

        Vector3 targetPosition = m_UnitCore.GetCenter();
        Vector3 screenPos = cam.WorldToScreenPoint(targetPosition);

        bool isCurrentOnScreen =
            screenPos.z > 0f &&
            screenPos.x > 0f && screenPos.x < Screen.width &&
            screenPos.y > 0f && screenPos.y < Screen.height;

        bool bShow = false;
        if (m_LastTargetFocusTime + GameConstants.m_FocusLastTime > Time.time)
            bShow = true;
        if (m_UnitCore.GetUnitData().IsVisualMarker(GameConstants.UnitVisualMarkerMask.AlwaysShow))
            bShow = true;

        if (isCurrentOnScreen)
        {
            m_OffScreenUI.gameObject.SetActive(false);

            if (bShow)
            {
                // 只在要显示时缩放，避免 offscreen/背面导致 scale 乱跳
                ApplyProjectionScale(cam, targetPosition);

                RefreshUnitBars(false);

                if (m_UnitCore.GetUnitData().IsVisualMarker(GameConstants.UnitVisualMarkerMask.OnHud))
                {
                    m_OnScreenUI.gameObject.SetActive(true);
                    SetUiToScreenPoint(m_OnScreenUI, new Vector2(screenPos.x, screenPos.y), cam);
                }

                if (m_UnitCore.GetUnitData().IsVisualMarker(GameConstants.UnitVisualMarkerMask.Highlight))
                    m_UnitCore.GetUnitVisualSystem().OnFocusVisual(true);
            }
            else
            {
                m_OnScreenUI.gameObject.SetActive(false);

                if (m_UnitCore.GetUnitData().IsVisualMarker(GameConstants.UnitVisualMarkerMask.Highlight))
                    m_UnitCore.GetUnitVisualSystem().OnFocusVisual(false);
            }
        }
        else
        {
            m_OnScreenUI.gameObject.SetActive(false);

            if (m_UnitCore.GetUnitData().IsVisualMarker(GameConstants.UnitVisualMarkerMask.OffHud))
            {
                // offscreen 也缩放一下（按世界位置），看起来更统一
                ApplyProjectionScale(cam, targetPosition);

                m_OffScreenUI.gameObject.SetActive(true);
                Vector2 edgeScreen;
                float angleDeg;
                ComputeEdgeScreenPoint(cam, targetPosition, m_Padding, out edgeScreen, out angleDeg);
                SetUiToScreenPoint(m_OffScreenUI, edgeScreen, cam);
            }
        }
    }

    public void UpdateEntityUI(EntityBase entity)
    {
        Camera cam = LevelCameraManager.Instance.m_Camera;
        if (cam == null) return;

        Vector3 worldPos = entity.transform.position + entity.GetMarkerOffset();
        Vector3 screenPos = cam.WorldToScreenPoint(worldPos);

        bool isCurrentOnScreen =
            screenPos.z > 0f &&
            screenPos.x > 0f && screenPos.x < Screen.width &&
            screenPos.y > 0f && screenPos.y < Screen.height;

        if (isCurrentOnScreen)
        {
            m_OffScreenUI.gameObject.SetActive(false);
            int index = entity.GetMarkerDotType();

            if (entity.IsVisualMarker(GameConstants.EntityVisualMarkerMask.OnHud))
            {
                ApplyMarkerScale(cam, worldPos, entity.GetOnHUDMin(), entity.GetOnHUDMax());

                if (entity.IsVisualMarker(GameConstants.EntityVisualMarkerMask.Dot))
                {
                    UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
                    if (player != null)
                    {
                        float dist = Vector3.Distance(entity.transform.position, player.GetPosition());

                        float far = GameConstants.ItemIndicatorDistance;
                        float near = GameConstants.ShowDotDistanceNear;

                        float t = (dist <= near) ? 1f : Mathf.InverseLerp(far, near, dist);

                        for (int i = 0; i < m_OnScreen_EntityDot.Length; i++)
                        {
                            m_OnScreen_EntityDot[i].SetT(t);
                            m_OnScreen_EntityDot[i].gameObject.SetActive(index == i);
                        }
                    }
                }

                m_OnScreenUI.gameObject.SetActive(true);
                SetUiToScreenPoint(m_OnScreenUI, new Vector2(screenPos.x, screenPos.y), cam);
            }
            else
            {
                m_OnScreenUI.gameObject.SetActive(false);
            }
        }
        else
        {
            m_OnScreenUI.gameObject.SetActive(false);

            if (entity.IsVisualMarker(GameConstants.EntityVisualMarkerMask.OffHud))
            {
                ApplyMarkerScale(cam, worldPos, entity.GetOnHUDMin(), entity.GetOnHUDMax());

                m_OffScreenUI.gameObject.SetActive(true);
                Vector2 edgeScreen;
                float angleDeg;
                ComputeEdgeScreenPoint(cam, worldPos, m_Padding, out edgeScreen, out angleDeg);
                SetUiToScreenPoint(m_OffScreenUI, edgeScreen, cam);
            }
            else
            {
                m_OffScreenUI.gameObject.SetActive(false);
            }
        }
    }
    /*
    private void ApplyOnHUDScale(Camera cam, Vector3 worldPos, float minScale, float maxScale)
    {
        if (cam == null) return;

        Vector3 sp = cam.WorldToScreenPoint(worldPos);
        if (sp.z <= 0.01f) return;

        float fovRad = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float fovFactor = Mathf.Tan(fovRad);

        float refFovRad = 60f * 0.5f * Mathf.Deg2Rad;
        float refFovFactor = Mathf.Tan(refFovRad);

        float k = m_ProjScaleK * (refFovFactor / Mathf.Max(0.0001f, fovFactor));
        float projectedScale = k / sp.z;

        // 0 / 0：保持旧行为，不做限位
        if (minScale <= 0f && maxScale <= 0f)
        {
            m_Rect.localScale = new Vector3(projectedScale, projectedScale, 1f);
            return;
        }

        float realMin = Mathf.Min(minScale, maxScale);
        float realMax = Mathf.Max(minScale, maxScale);

        realMin = Mathf.Max(0.0001f, realMin);
        realMax = Mathf.Max(realMin, realMax);

        // 相等：固定大小
        if (Mathf.Approximately(realMin, realMax))
        {
            m_Rect.localScale = new Vector3(realMin, realMin, 1f);
            return;
        }

        float finalScale = Mathf.Clamp(projectedScale, realMin, realMax);
        m_Rect.localScale = new Vector3(finalScale, finalScale, 1f);
    }
    */
    //-----------------------------------
    // 把屏幕点设到 UI（相对父Rect，Z=0）
    //-----------------------------------
    private static void SetUiToScreenPoint(RectTransform ui, Vector3 screenPoint, Camera worldCam)
    {
        if (ui == null) return;

        RectTransform parentRect = ui.parent as RectTransform;
        if (parentRect == null) return;

        Canvas canvas = ui.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        Camera uiCam = null;
        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCam = (canvas.worldCamera != null) ? canvas.worldCamera : worldCam;
        }

        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect,
            screenPoint,
            uiCam,
            out localPoint
        );

        ui.anchoredPosition = localPoint;
        Vector3 lp = ui.localPosition;
        ui.localPosition = new Vector3(lp.x, lp.y, 0f);
    }

    //-----------------------------------
    // 屏外：把“方向”投到屏幕边缘（像素空间），带 padding
    //-----------------------------------
    private static void ComputeEdgeScreenPoint(
        Camera cam,
        Vector3 worldPos,
        float padding,
        out Vector2 edgeScreen,
        out float angleDeg)
    {
        Vector3 vp = cam.WorldToViewportPoint(worldPos);
        bool inFront = vp.z > 0f;

        if (!inFront)
        {
            vp.x = 1f - vp.x;
            vp.y = 1f - vp.y;
        }

        Vector2 dir = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
        if (dir.sqrMagnitude < 1e-6f)
            dir = new Vector2(0f, 1f);

        dir.Normalize();

        float halfW = (float)Screen.width * 0.5f - padding;
        float halfH = (float)Screen.height * 0.5f - padding;

        float tx = (Mathf.Abs(dir.x) > 1e-6f) ? (halfW / Mathf.Abs(dir.x)) : float.MaxValue;
        float ty = (Mathf.Abs(dir.y) > 1e-6f) ? (halfH / Mathf.Abs(dir.y)) : float.MaxValue;
        float t = Mathf.Min(tx, ty);

        Vector2 center = new Vector2((float)Screen.width * 0.5f, (float)Screen.height * 0.5f);
        edgeScreen = center + dir * t;

        angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
    }

    private void RefreshUnitBars(bool instant)
    {
        if (m_UnitCore == null) return;

        BasicSystem basic = m_UnitCore.GetBasicSystem();
        if (basic == null) return;

        UnitDynamicData dd = basic.GetDynamicData();
        if (dd == null) return;

        float hp = dd.m_CurHealth.Cur;
        float hpMax = dd.m_CurHealth.Max;

        float shield = dd.m_CurShield.Cur;
        float shieldMax = dd.m_CurShield.Max;

        bool hpChanged = !Mathf.Approximately(hp, m_LastHp) || !Mathf.Approximately(hpMax, m_LastHpMax);
        bool shieldChanged = !Mathf.Approximately(shield, m_LastShield) || !Mathf.Approximately(shieldMax, m_LastShieldMax);

        if (hpChanged && m_OnScreen_UnitHP != null)
        {
            if (instant) m_OnScreen_UnitHP.ApplyInstant(hp, hpMax);
            else m_OnScreen_UnitHP.SetValue(hp, hpMax, false, false);

            m_LastHp = hp;
            m_LastHpMax = hpMax;
        }

        if (shieldChanged && m_OnScreen_UnitShield != null)
        {
            if (instant) m_OnScreen_UnitShield.ApplyInstant(shield, shieldMax);
            else m_OnScreen_UnitShield.SetValue(shield, shieldMax, false, false);

            m_LastShield = shield;
            m_LastShieldMax = shieldMax;
        }
    }

    //-----------------------------------
    // 投影缩放：s = k / z
    //-----------------------------------
    private void ApplyProjectionScale(Camera cam, Vector3 worldPos)
    {
        if (cam == null) return;

        // 透视下用 z 最稳
        Vector3 sp = cam.WorldToScreenPoint(worldPos);
        if (sp.z <= 0.01f) return;

        // -----------------------------
        // 方案 B：FOV 补偿
        // 目标：不同 FOV 下 “同一距离的视觉大小” 更一致
        // -----------------------------
        float fovRad = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float fovFactor = Mathf.Tan(fovRad);

        // 参考 FOV（写死，不作为参数）
        float refFovRad = 60f * 0.5f * Mathf.Deg2Rad;
        float refFovFactor = Mathf.Tan(refFovRad);

        // 当 FOV 变小（比如 ADS），fovFactor 变小，ref/fov 变大 -> 抵消镜头放大导致的 UI 变大
        float k = m_ProjScaleK * (refFovFactor / Mathf.Max(0.0001f, fovFactor));

        float s = k / sp.z;

        // 不 clamp（你已验证 clamp 会夹死变化）
        m_Rect.localScale = new Vector3(s, s, 1f);
    }
    private void ApplyMarkerScale(Camera cam, Vector3 worldPos, float minScale, float maxScale)
    {
        if (cam == null)
            return;

        // 用相机空间深度，比直接吃 WorldToScreenPoint.z 更稳
        Vector3 camLocalPos = cam.transform.InverseTransformPoint(worldPos);
        float depth = Mathf.Abs(camLocalPos.z);

        if (depth <= 0.01f)
            return;

        float fovRad = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float fovFactor = Mathf.Tan(fovRad);

        float refFovRad = 60f * 0.5f * Mathf.Deg2Rad;
        float refFovFactor = Mathf.Tan(refFovRad);

        float k = m_ProjScaleK * (refFovFactor / Mathf.Max(0.0001f, fovFactor));
        float scale = k / depth;

        bool hasMin = minScale > 0f;
        bool hasMax = maxScale > 0f;

        // 0 = 不限制，按单边独立处理
        if (hasMin && hasMax)
        {
            float realMin = Mathf.Min(minScale, maxScale);
            float realMax = Mathf.Max(minScale, maxScale);
            scale = Mathf.Clamp(scale, realMin, realMax);
        }
        else if (hasMin)
        {
            scale = Mathf.Max(scale, minScale);
        }
        else if (hasMax)
        {
            scale = Mathf.Min(scale, maxScale);
        }

        m_Rect.localScale = new Vector3(scale, scale, 1f);
    }

    //-----------------------------------
    // Public FX API
    //-----------------------------------
    public void PlayScaleFx()
    {
        if (m_EffectRoot == null)
            return;

        KillScaleFx();

        m_ScaleFxDurationRuntime = Mathf.Max(0.0001f, m_ScaleDuration);
        m_ScaleFxElapsed = 0.0f;
        m_ScaleFxMode = ScaleFxMode.ScaleIn;

        m_ScaleFxFromScale = m_ScaleStartScale;
        m_ScaleFxToScale = m_ScaleEndScale;
        m_ScaleFxFromAlpha = m_ScaleStartAlpha;
        m_ScaleFxToAlpha = m_ScaleEndAlpha;

        m_EffectRoot.localScale = Vector3.one * m_ScaleFxFromScale;

        if (m_EffectCanvasGroup != null)
            m_EffectCanvasGroup.alpha = m_ScaleFxFromAlpha;
    }
    public void PlayScaleOutFadeFx()
    {
        if (m_EffectRoot == null)
            return;

        KillScaleFx();

        m_ScaleFxDurationRuntime = Mathf.Max(0.0001f, m_ScaleDuration);
        m_ScaleFxElapsed = 0.0f;
        m_ScaleFxMode = ScaleFxMode.ScaleOut;

        m_ScaleFxFromScale = m_ScaleEndScale;
        m_ScaleFxToScale = m_ScaleStartScale;
        m_ScaleFxFromAlpha = m_ScaleEndAlpha;
        m_ScaleFxToAlpha = m_ScaleStartAlpha;

        m_EffectRoot.localScale = Vector3.one * m_ScaleFxFromScale;

        if (m_EffectCanvasGroup != null)
            m_EffectCanvasGroup.alpha = m_ScaleFxFromAlpha;
    }
    public void PlayFlashFx()
    {
        KillFlashFx();

        SetFlashImageActive(true);
        SetFlashAlpha(0.0f);

        m_FlashFxElapsed = 0.0f;
        m_FlashFxDurationRuntime = Mathf.Max(0.0001f, m_FlashFadeInTime);
        m_FlashFxFromAlpha = 0.0f;
        m_FlashFxToAlpha = m_FlashPeakAlpha;
        m_FlashFxMode = FlashFxMode.FadeIn;
    }

  
    private void ResetVisualFxImmediate()
    {
        KillScaleFx();
        KillFlashFx();

        if (m_EffectRoot != null)
            m_EffectRoot.localScale = Vector3.one * m_ScaleEndScale;

        if (m_EffectCanvasGroup != null)
            m_EffectCanvasGroup.alpha = m_ScaleEndAlpha;

        SetFlashAlpha(0.0f);
        SetFlashImageActive(false);
    }


    private void KillScaleFx()
    {
        if (m_ScaleFxMode != ScaleFxMode.None)
        {
            m_ScaleFxMode = ScaleFxMode.None;
            m_ScaleFxElapsed = 0.0f;
            OnScaleFxKilled();
        }
    }

    private void KillFlashFx()
    {
        if (m_FlashFxMode != FlashFxMode.None)
        {
            m_FlashFxMode = FlashFxMode.None;
            m_FlashFxElapsed = 0.0f;
            OnFlashFxKilled();
        }
    }

    private void SetFlashImageActive(bool active)
    {
        if (m_OnScreenFlashImage != null)
            m_OnScreenFlashImage.gameObject.SetActive(active);

        if (m_OffScreenFlashImage != null)
            m_OffScreenFlashImage.gameObject.SetActive(active);
    }

    private void SetFlashAlpha(float alpha)
    {
        Color flashColor = m_FlashColor;
        flashColor.a = alpha;

        if (m_OnScreenFlashImage != null)
            m_OnScreenFlashImage.color = flashColor;

        if (m_OffScreenFlashImage != null)
            m_OffScreenFlashImage.color = flashColor;
    }

    private void OnScaleFxKilled()
    {
    }

    private void OnFlashFxKilled()
    {
    }

    private void OnFlashFxCompleted()
    {
        SetFlashAlpha(m_FlashEndAlpha);

        if (m_FlashEndAlpha <= 0.001f)
            SetFlashImageActive(false);
    }

    private void Update()
    {
        float deltaTime = GetFxDeltaTime();

        UpdateScaleFx(deltaTime);
        UpdateFlashFx(deltaTime);
    }

    //-----------------------------------
    // FX Update
    //-----------------------------------
    private float GetFxDeltaTime()
    {
        if (m_UseUnscaledFxTime)
            return Time.unscaledDeltaTime;

        return Time.deltaTime;
    }

    private void UpdateScaleFx(float deltaTime)
    {
        if (m_ScaleFxMode == ScaleFxMode.None)
            return;

        m_ScaleFxElapsed += deltaTime;

        float t = Mathf.Clamp01(m_ScaleFxElapsed / m_ScaleFxDurationRuntime);
        float easedT = EaseOutCubic(t);

        float scaleValue = Mathf.LerpUnclamped(m_ScaleFxFromScale, m_ScaleFxToScale, easedT);
        float alphaValue = Mathf.LerpUnclamped(m_ScaleFxFromAlpha, m_ScaleFxToAlpha, easedT);

        if (m_EffectRoot != null)
            m_EffectRoot.localScale = Vector3.one * scaleValue;

        if (m_EffectCanvasGroup != null)
            m_EffectCanvasGroup.alpha = alphaValue;

        if (t >= 1.0f)
        {
            if (m_EffectRoot != null)
                m_EffectRoot.localScale = Vector3.one * m_ScaleFxToScale;

            if (m_EffectCanvasGroup != null)
                m_EffectCanvasGroup.alpha = m_ScaleFxToAlpha;

            m_ScaleFxMode = ScaleFxMode.None;
            m_ScaleFxElapsed = 0.0f;
            OnScaleFxKilled();
        }
    }

    private void UpdateFlashFx(float deltaTime)
    {
        if (m_FlashFxMode == FlashFxMode.None)
            return;

        m_FlashFxElapsed += deltaTime;

        float t = Mathf.Clamp01(m_FlashFxElapsed / m_FlashFxDurationRuntime);
        float easedT = EaseOutQuad(t);
        float alphaValue = Mathf.LerpUnclamped(m_FlashFxFromAlpha, m_FlashFxToAlpha, easedT);

        SetFlashAlpha(alphaValue);

        if (t < 1.0f)
            return;

        if (m_FlashFxMode == FlashFxMode.FadeIn)
        {
            SetFlashAlpha(m_FlashPeakAlpha);

            m_FlashFxMode = FlashFxMode.FadeOut;
            m_FlashFxElapsed = 0.0f;
            m_FlashFxDurationRuntime = Mathf.Max(0.0001f, m_FlashFadeOutTime);
            m_FlashFxFromAlpha = m_FlashPeakAlpha;
            m_FlashFxToAlpha = m_FlashEndAlpha;
            return;
        }

        if (m_FlashFxMode == FlashFxMode.FadeOut)
        {
            SetFlashAlpha(m_FlashEndAlpha);

            m_FlashFxMode = FlashFxMode.None;
            m_FlashFxElapsed = 0.0f;

            OnFlashFxCompleted();
            OnFlashFxKilled();
        }
    }

    private float EaseOutCubic(float t)
    {
        float inv = 1.0f - t;
        return 1.0f - inv * inv * inv;
    }

    private float EaseOutQuad(float t)
    {
        float inv = 1.0f - t;
        return 1.0f - inv * inv;
    }
}