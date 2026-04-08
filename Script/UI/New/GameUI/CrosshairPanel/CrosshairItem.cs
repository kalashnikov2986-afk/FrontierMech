using UnityEngine;
public class CrosshairItem : MonoBehaviour
{
    public enum CrosshairStyle
    {
        None,
        Cross,   // Cross style with 4 lines
        Round,   // Round style with 4 arcs
        Charged  // Charged style (for energy-based weapons)
    }
    public enum ReloadStyle
    {
        NoReload,   // Cross style with 4 lines
        ReloadCircle,   // Round style with 4 arcs
    }
    [Header("Crosshair RectTransforms (Cross Style)")]
    public RectTransform m_TopLine;
    public RectTransform m_BottomLine;
    public RectTransform m_LeftLine;
    public RectTransform m_RightLine;

    [Header("Crosshair RectTransforms (Round Style - Arcs)")]
    public RectTransform m_TopLeftArc;
    public RectTransform m_TopRightArc;
    public RectTransform m_BottomLeftArc;
    public RectTransform m_BottomRightArc;

    public RectTransform m_AutoAim;
    [Header("ReloadProgress")]
    public GenericProgressUI m_ReloadProgress;

    [Header("Crosshair Settings")]
    public CrosshairStyle m_CurrentStyle = CrosshairStyle.Cross;
    public ReloadStyle m_CurrentReloadStyle = ReloadStyle.NoReload;

    private Vector2 m_TopLineInitialPos, m_BottomLineInitialPos, m_LeftLineInitialPos, m_RightLineInitialPos;
    private Vector2 m_TopLeftArcInitialPos, m_TopRightArcInitialPos, m_BottomLeftArcInitialPos, m_BottomRightArcInitialPos;

    private WeaponBodyPartBase m_WeaponLinked;
    [SerializeField]
    private Animator m_Animator;


    void Start()
    {
        SetStyle(m_CurrentStyle, m_CurrentReloadStyle);

        // Store initial positions of crosshair elements
        m_TopLineInitialPos = m_TopLine.anchoredPosition;
        m_BottomLineInitialPos = m_BottomLine.anchoredPosition;
        m_LeftLineInitialPos = m_LeftLine.anchoredPosition;
        m_RightLineInitialPos = m_RightLine.anchoredPosition;

        m_TopLeftArcInitialPos = m_TopLeftArc.anchoredPosition;
        m_TopRightArcInitialPos = m_TopRightArc.anchoredPosition;
        m_BottomLeftArcInitialPos = m_BottomLeftArc.anchoredPosition;
        m_BottomRightArcInitialPos = m_BottomRightArc.anchoredPosition;
    }

    void Update()
    {
        if (m_WeaponLinked != null)
        {
            WeaponRecoilCalculator wrc = m_WeaponLinked.GetRecoil();
            SetCrosshairPosition(wrc != null ? wrc.GetCurrentRecoilOffset() : 0);
        }
        else
        {
            SetCrosshairPosition(0);
        }

        if (m_CurrentStyle == CrosshairStyle.Charged)
        {
            HandleCharging();
        }
        HandleFireIntervalUI();
    }
    private void HandleFireIntervalUI()
    {
        if (m_ReloadProgress == null)
            return;

        if (m_WeaponLinked == null)
        {
            m_ReloadProgress.gameObject.SetActive(false);
            return;
        }

        WeaponCommon wc = m_WeaponLinked.GetWeaponCommon();
        //if (wc == null || !wc.ShouldShowFireIntervalUI())
        //{
        //    m_ReloadProgress.gameObject.SetActive(false);
        //    return;
        //}

        float minInterval = 0.0f;
        float interval = wc.GetFiringInterval(out minInterval);
        //if (interval <= 0.0001f)
        //{
            //m_ReloadProgress.gameObject.SetActive(false);
        //    return;
        //}

        // 进度：从 0(刚开火) -> 1(准备好下一发)
        float cur = Mathf.Clamp(wc.GetBurstTimer(), 0.0f, interval);
        float max = interval;

        //m_ReloadProgress.gameObject.SetActive(true);
        m_ReloadProgress.ApplyInstant(cur, max);
    }
    private void HandleCharging()
    {
        float curCharge = m_WeaponLinked.GetWeaponCommon().m_ChargeTime;
        float maxCharge = m_WeaponLinked.GetWeaponCommon().m_MaxChargeTime;
        AnimatorSystemBase.PlayAnimFloat(m_Animator, AnimatorNameID.ParamName.SpeedX, curCharge / maxCharge);
    }

    private void SetCrosshairPosition(float offset)
    {
        switch (m_CurrentStyle)
        {
            case CrosshairStyle.Cross:
                m_TopLine.anchoredPosition = m_TopLineInitialPos + new Vector2(0, offset);
                m_BottomLine.anchoredPosition = m_BottomLineInitialPos + new Vector2(0, -offset);
                m_LeftLine.anchoredPosition = m_LeftLineInitialPos + new Vector2(-offset, 0);
                m_RightLine.anchoredPosition = m_RightLineInitialPos + new Vector2(offset, 0);
                break;

            case CrosshairStyle.Round:
                m_TopLeftArc.anchoredPosition = m_TopLeftArcInitialPos + new Vector2(-offset, offset);
                m_TopRightArc.anchoredPosition = m_TopRightArcInitialPos + new Vector2(offset, offset);
                m_BottomLeftArc.anchoredPosition = m_BottomLeftArcInitialPos + new Vector2(-offset, -offset);
                m_BottomRightArc.anchoredPosition = m_BottomRightArcInitialPos + new Vector2(offset, -offset);
                break;

            case CrosshairStyle.Charged:
                m_TopLine.anchoredPosition = m_TopLineInitialPos + new Vector2(0, offset);
                m_BottomLine.anchoredPosition = m_BottomLineInitialPos + new Vector2(0, -offset);
                m_LeftLine.anchoredPosition = m_LeftLineInitialPos + new Vector2(-offset, 0);
                m_RightLine.anchoredPosition = m_RightLineInitialPos + new Vector2(offset, 0);
                break;
        }
    }

    public void SetWeaponLinked(WeaponBodyPartBase weapon)
    {
        m_WeaponLinked = weapon;
        if(weapon == null)
        {
            SetStyle(CrosshairStyle.None, ReloadStyle.NoReload);
            return;
        }
        SetStyle(weapon.m_CrosshairStyle, weapon.m_ReloadStyle);
    }
    public void SetStyle(CrosshairStyle style, ReloadStyle reloadStyle)
    {
        m_CurrentStyle = style;
        m_CurrentReloadStyle = reloadStyle;
        bool isCross = style == CrosshairStyle.Cross;
        bool isRound = style == CrosshairStyle.Round;
        bool isCharged = style == CrosshairStyle.Charged;

        // Enable/disable elements based on style
        EnableCrossLines(isCross || isCharged);
        EnableRoundArcs(isRound);
        if(m_CurrentReloadStyle == ReloadStyle.ReloadCircle)
        {
            m_ReloadProgress.gameObject.SetActive(true);
        }
        else
        {
            m_ReloadProgress.gameObject.SetActive(false);
        }
    }

    private void EnableCrossLines(bool enable)
    {
        m_TopLine.gameObject.SetActive(enable);
        m_BottomLine.gameObject.SetActive(enable);
        m_LeftLine.gameObject.SetActive(enable);
        m_RightLine.gameObject.SetActive(enable);
    }

    private void EnableRoundArcs(bool enable)
    {
        m_TopLeftArc.gameObject.SetActive(enable);
        m_TopRightArc.gameObject.SetActive(enable);
        m_BottomLeftArc.gameObject.SetActive(enable);
        m_BottomRightArc.gameObject.SetActive(enable);
    }

    public void ShowAutoAim(bool show)
    {
        m_AutoAim.gameObject.SetActive(show);
    }


}
