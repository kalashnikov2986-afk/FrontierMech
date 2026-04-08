using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum CombatFeedType
{
    Hit,
    Kill,

    Coverage,
    HitShield,

    Credits,
    RareCredits,
    Item,
    Assist,
}

public struct CombatFeedPayload
{
    public UnitCore m_TargetUnit;
    public CombatFeedType m_Type;
    public int m_Amount;
    public string m_Prefix;
    public Sprite m_Icon;
    public bool m_PlayBurstIcon;
    public bool m_NoAmount;

    public CombatFeedPayload(
       UnitCore targetUnit,
       CombatFeedType type,
       int amount,
       string prefix,
       Sprite icon,
       bool playBurstIcon,
       bool noAmount)
    {
        m_TargetUnit = targetUnit;
        m_Type = type;
        m_Amount = amount;
        m_Prefix = prefix;
        m_Icon = icon;
        m_PlayBurstIcon = playBurstIcon;
        m_NoAmount = noAmount;
    }
}

//-----------------------------------
// CombatFeedPanel
//-----------------------------------
public class CombatFeedPanel : MonoBehaviour
{
    //-----------------------------------
    // Prefab / Roots
    //-----------------------------------

    [Header("Entries")]
    [SerializeField] private RectTransform m_EntriesRoot;
    [SerializeField] private CombatFeedItem m_EntryPrefab;

    [Header("Shared Current Visual")]
    [SerializeField] private RectTransform m_SharedVisualRoot;
    [SerializeField] private CanvasGroup m_SharedVisualCanvasGroup;
    [SerializeField] private TMP_Text m_SharedNumberText;
    [SerializeField] private Image m_SharedIcon;

    //-----------------------------------
    // Layout
    //-----------------------------------

    [Header("Layout")]
    [SerializeField] private Vector2 m_CurrentSlot = new Vector2(0.0f, 0.0f);
    [SerializeField] private float m_SlotSpacing = 46.0f;
    [SerializeField] private float m_SpawnYOffset = 28.0f;
    [SerializeField] private int m_MaxVisibleEntries = 3;

    [Header("Alpha Per Slot")]
    [SerializeField] private float m_CurrentAlpha = 1.0f;
    [SerializeField] private float m_HistoryAlpha1 = 0.65f;
    [SerializeField] private float m_HistoryAlpha2 = 0.38f;

    [Header("Icon Presets")]
    [SerializeField] private List<Sprite> m_IconPresets = new List<Sprite>();

    //-----------------------------------
    // Timing
    //-----------------------------------

    [Header("Timing")]
    [SerializeField] private float m_EnterDuration = 0.20f;
    [SerializeField] private float m_ShiftDuration = 0.16f;

    [Header("Lifetime")]
    [SerializeField] private float m_CurrentHold = 1.35f;
    [SerializeField] private float m_HistoryHold1 = 0.90f;
    [SerializeField] private float m_HistoryHold2 = 0.45f;

    [SerializeField] private float m_FadeDuration = 0.18f;
    [SerializeField] private float m_OverflowFadeDuration = 0.12f;
    [SerializeField] private bool m_IgnoreTimeScale = true;

    //-----------------------------------
    // Runtime
    //-----------------------------------

    private readonly List<CombatFeedItem> m_VisibleEntries = new List<CombatFeedItem>(3);

    private CombatFeedItem m_CurrentEntry;
    private int m_DisplayedSharedNumber;

    private enum SharedVisualAnimType
    {
        None,
        FreshShow,
        Punch,
        Hide,
    }

    private SharedVisualAnimType m_SharedVisualAnimType = SharedVisualAnimType.None;
    private float m_SharedVisualAnimElapsed = 0.0f;
    private float m_SharedVisualStartAlpha = 0.0f;
    private float m_SharedVisualTargetAlpha = 0.0f;
    private Vector3 m_SharedVisualStartScale = Vector3.one;
    private Vector3 m_SharedVisualTargetScale = Vector3.one;

    private bool m_IsNumberAnimating = false;
    private float m_NumberAnimElapsed = 0.0f;
    private float m_NumberAnimDuration = 0.22f;
    private int m_NumberAnimFrom = 0;
    private int m_NumberAnimTo = 0;

    private void Awake()
    {
        HideSharedImmediate();
    }

    private void Update()
    {
        float deltaTime = GetDeltaTime();

        UpdateSharedVisualAnimation(deltaTime);
        UpdateSharedNumberAnimation(deltaTime);
    }

    //-----------------------------------
    // Public API
    //-----------------------------------

    public void Push(CombatFeedPayload payload)
    {
        if (m_CurrentEntry != null && m_CurrentEntry.CanAggregate(payload))
        {
            AggregateCurrent(payload);
            return;
        }

        PushNewCurrent(payload);
    }

    public void PushHit(UnitCore targetUnit, int damage)
    {
        CombatFeedPayload payload = new CombatFeedPayload(
            targetUnit,
            CombatFeedType.Hit,
            damage,
            "命中",
            null,
            false,
            false);

        Push(payload);
    }

    public void PushKill(UnitCore targetUnit, int rewardOrScore)
    {
        CombatFeedPayload payload = new CombatFeedPayload(
            targetUnit,
            CombatFeedType.Kill,
            rewardOrScore,
            "击杀",
            GetPresetIcon(CombatFeedType.Kill),
            false,
            true);

        Push(payload);
    }

    public void PushRareCredits(int amount)
    {
        CombatFeedPayload payload = new CombatFeedPayload(
            null,
            CombatFeedType.RareCredits,
            amount,
            "稀有货币",
            GetPresetIcon(CombatFeedType.RareCredits),
            true,
            false);

        Push(payload);
    }

    public void PushCredits(int amount)
    {
        CombatFeedPayload payload = new CombatFeedPayload(
            null,
            CombatFeedType.Credits,
            amount,
            "货币",
            GetPresetIcon(CombatFeedType.Credits),
            true,
            false);

        Push(payload);
    }

    public void PushItem()
    {
        CombatFeedPayload payload = new CombatFeedPayload(
            null,
            CombatFeedType.Item,
            0,
            "获得物品",
            GetPresetIcon(CombatFeedType.Item),
            true,
            true);

        Push(payload);
    }

    public void PushCoverage(UnitCore targetUnit, int amount)
    {
        CombatFeedPayload payload = new CombatFeedPayload(
            null,
            CombatFeedType.Coverage,
            amount,
            "击中护甲",
            GetPresetIcon(CombatFeedType.Coverage),
            true,
            true);

        Push(payload);
    }

    public void PushHitShield(UnitCore targetUnit, int amount)
    {
        CombatFeedPayload payload = new CombatFeedPayload(
            null,
            CombatFeedType.HitShield,
            amount,
            "击中护盾",
            GetPresetIcon(CombatFeedType.HitShield),
            true,
            false);

        Push(payload);
    }

    //-----------------------------------
    // Core
    //-----------------------------------

    private void AggregateCurrent(CombatFeedPayload payload)
    {
        int fromValue = m_CurrentEntry.TotalAmount;

        m_CurrentEntry.AddAmount(payload.m_Amount);
        m_CurrentEntry.ArmLifetime(m_CurrentHold, m_FadeDuration, m_IgnoreTimeScale, HandleEntryExpired);

        RefreshSharedVisual(m_CurrentEntry, fromValue, m_CurrentEntry.TotalAmount, false);
    }

    private void PushNewCurrent(CombatFeedPayload payload)
    {
        CombatFeedItem newEntry = Instantiate(m_EntryPrefab, m_EntriesRoot);
        newEntry.Setup(payload);
        newEntry.IsCurrent = true;

        if (m_CurrentEntry != null)
        {
            m_CurrentEntry.IsCurrent = false;
        }

        m_VisibleEntries.Insert(0, newEntry);
        m_CurrentEntry = newEntry;

        TrimOverflow();
        LayoutEntriesAfterNewCurrent();
        RearmAllVisibleLifetimes();

        RefreshSharedVisual(newEntry, 0, newEntry.TotalAmount, true);
    }

    private void TrimOverflow()
    {
        while (m_VisibleEntries.Count > m_MaxVisibleEntries)
        {
            int lastIndex = m_VisibleEntries.Count - 1;
            CombatFeedItem overflowEntry = m_VisibleEntries[lastIndex];
            m_VisibleEntries.RemoveAt(lastIndex);

            overflowEntry.ForceFadeOut(
                m_OverflowFadeDuration,
                m_IgnoreTimeScale,
                DestroyRemovedEntry);
        }
    }

    private void LayoutEntriesAfterNewCurrent()
    {
        int count = m_VisibleEntries.Count;

        for (int i = 0; i < count; i++)
        {
            CombatFeedItem entry = m_VisibleEntries[i];

            if (i == 0)
            {
                Vector2 spawnPos = GetSlotPos(0) + new Vector2(0.0f, m_SpawnYOffset);
                Vector2 targetPos = GetSlotPos(0);
                entry.PlaySpawn(spawnPos, targetPos, m_EnterDuration, m_IgnoreTimeScale);
            }
            else
            {
                Vector2 targetPos = GetSlotPos(i);
                float targetAlpha = GetSlotAlpha(i);
                entry.PlayShift(targetPos, targetAlpha, m_ShiftDuration, m_IgnoreTimeScale);
            }
        }
    }

    private void RearmAllVisibleLifetimes()
    {
        int count = m_VisibleEntries.Count;

        for (int i = 0; i < count; i++)
        {
            CombatFeedItem entry = m_VisibleEntries[i];
            float hold = GetSlotHold(i);
            entry.ArmLifetime(hold, m_FadeDuration, m_IgnoreTimeScale, HandleEntryExpired);
        }
    }

    //-----------------------------------
    // Shared Number + Icon
    //-----------------------------------

    private void RefreshSharedVisual(CombatFeedItem entry, int fromValue, int toValue, bool fresh)
    {
        StopNumberAnimation();
        StopSharedVisualAnimation();

        bool hasIcon = entry.Icon != null;
        m_SharedIcon.gameObject.SetActive(hasIcon);

        if (hasIcon)
        {
            m_SharedIcon.sprite = entry.Icon;

            Color iconColor = m_SharedIcon.color;
            iconColor.a = 1.0f;
            m_SharedIcon.color = iconColor;

            m_SharedIcon.enabled = true;
        }

        bool showNumber = !entry.NoAmount && toValue != 0;
        m_SharedNumberText.gameObject.SetActive(showNumber);

        if (fresh)
        {
            m_SharedVisualCanvasGroup.alpha = 0.0f;
            m_SharedVisualRoot.localScale = Vector3.one * 1.14f;
            StartFreshShowAnimation();
        }
        else
        {
            m_SharedVisualCanvasGroup.alpha = 1.0f;
            m_SharedVisualRoot.localScale = Vector3.one;
            StartPunchAnimation();
        }

        if (!showNumber)
        {
            m_DisplayedSharedNumber = 0;
            m_SharedNumberText.text = "0";
            return;
        }

        StartNumberAnimation(fromValue, toValue);
    }

    private void HideSharedImmediate()
    {
        StopNumberAnimation();
        StopSharedVisualAnimation();

        m_SharedVisualCanvasGroup.alpha = 0.0f;
        m_SharedVisualRoot.localScale = Vector3.one;

        m_SharedIcon.gameObject.SetActive(false);
        m_SharedIcon.enabled = true;

        Color iconColor = m_SharedIcon.color;
        iconColor.a = 1.0f;
        m_SharedIcon.color = iconColor;

        m_SharedNumberText.gameObject.SetActive(false);
        m_SharedNumberText.text = "0";
    }

    private void HideSharedAnimated()
    {
        StopNumberAnimation();

        StartHideAnimation(
            m_SharedVisualCanvasGroup.alpha,
            m_SharedVisualRoot.localScale,
            0.0f,
            Vector3.one * 0.94f);
    }

    private void StartFreshShowAnimation()
    {
        m_SharedVisualAnimType = SharedVisualAnimType.FreshShow;
        m_SharedVisualAnimElapsed = 0.0f;

        m_SharedVisualStartAlpha = 0.0f;
        m_SharedVisualTargetAlpha = 1.0f;
        m_SharedVisualStartScale = Vector3.one * 1.14f;
        m_SharedVisualTargetScale = Vector3.one;
    }

    private void StartPunchAnimation()
    {
        m_SharedVisualAnimType = SharedVisualAnimType.Punch;
        m_SharedVisualAnimElapsed = 0.0f;
    }

    private void StartHideAnimation(float fromAlpha, Vector3 fromScale, float toAlpha, Vector3 toScale)
    {
        m_SharedVisualAnimType = SharedVisualAnimType.Hide;
        m_SharedVisualAnimElapsed = 0.0f;

        m_SharedVisualStartAlpha = fromAlpha;
        m_SharedVisualTargetAlpha = toAlpha;
        m_SharedVisualStartScale = fromScale;
        m_SharedVisualTargetScale = toScale;
    }

    private void StopSharedVisualAnimation()
    {
        m_SharedVisualAnimType = SharedVisualAnimType.None;
        m_SharedVisualAnimElapsed = 0.0f;
    }

    private void UpdateSharedVisualAnimation(float deltaTime)
    {
        switch (m_SharedVisualAnimType)
        {
            case SharedVisualAnimType.FreshShow:
                {
                    UpdateFreshShowAnimation(deltaTime);
                    break;
                }

            case SharedVisualAnimType.Punch:
                {
                    UpdatePunchAnimation(deltaTime);
                    break;
                }

            case SharedVisualAnimType.Hide:
                {
                    UpdateHideAnimation(deltaTime);
                    break;
                }

            case SharedVisualAnimType.None:
            default:
                break;
        }
    }

    private void UpdateFreshShowAnimation(float deltaTime)
    {
        m_SharedVisualAnimElapsed += deltaTime;

        float fadeT = Mathf.Clamp01(m_SharedVisualAnimElapsed / 0.10f);
        float scaleT = Mathf.Clamp01(m_SharedVisualAnimElapsed / 0.20f);

        m_SharedVisualCanvasGroup.alpha = Mathf.Lerp(m_SharedVisualStartAlpha, m_SharedVisualTargetAlpha, fadeT);
        m_SharedVisualRoot.localScale = Vector3.LerpUnclamped(
            m_SharedVisualStartScale,
            m_SharedVisualTargetScale,
            EaseOutBack(scaleT));

        if (fadeT >= 1.0f && scaleT >= 1.0f)
        {
            m_SharedVisualCanvasGroup.alpha = 1.0f;
            m_SharedVisualRoot.localScale = Vector3.one;
            StopSharedVisualAnimation();
        }
    }

    private void UpdatePunchAnimation(float deltaTime)
    {
        const float duration = 0.18f;
        const float amplitude = 0.10f;
        const float oscillations = 3.0f;

        m_SharedVisualAnimElapsed += deltaTime;

        float t = Mathf.Clamp01(m_SharedVisualAnimElapsed / duration);
        float decay = 1.0f - t;
        float punch = Mathf.Sin(t * Mathf.PI * oscillations) * amplitude * decay;

        m_SharedVisualCanvasGroup.alpha = 1.0f;
        m_SharedVisualRoot.localScale = Vector3.one * (1.0f + punch);

        if (t >= 1.0f)
        {
            m_SharedVisualRoot.localScale = Vector3.one;
            StopSharedVisualAnimation();
        }
    }

    private void UpdateHideAnimation(float deltaTime)
    {
        float duration = Mathf.Max(0.0001f, m_FadeDuration);

        m_SharedVisualAnimElapsed += deltaTime;

        float t = Mathf.Clamp01(m_SharedVisualAnimElapsed / duration);
        float easedT = EaseOutQuad(t);

        m_SharedVisualCanvasGroup.alpha = Mathf.Lerp(m_SharedVisualStartAlpha, m_SharedVisualTargetAlpha, easedT);
        m_SharedVisualRoot.localScale = Vector3.LerpUnclamped(
            m_SharedVisualStartScale,
            m_SharedVisualTargetScale,
            easedT);

        if (t >= 1.0f)
        {
            StopSharedVisualAnimation();
        }
    }

    private void StartNumberAnimation(int fromValue, int toValue)
    {
        m_NumberAnimFrom = fromValue;
        m_NumberAnimTo = toValue;
        m_NumberAnimElapsed = 0.0f;
        m_IsNumberAnimating = true;

        m_DisplayedSharedNumber = fromValue;
        m_SharedNumberText.text = m_DisplayedSharedNumber.ToString();
    }

    private void StopNumberAnimation()
    {
        m_IsNumberAnimating = false;
        m_NumberAnimElapsed = 0.0f;
    }

    private void UpdateSharedNumberAnimation(float deltaTime)
    {
        if (!m_IsNumberAnimating)
            return;

        if (m_NumberAnimDuration <= 0.0f)
        {
            m_DisplayedSharedNumber = m_NumberAnimTo;
            m_SharedNumberText.text = m_DisplayedSharedNumber.ToString();
            m_IsNumberAnimating = false;
            return;
        }

        m_NumberAnimElapsed += deltaTime;

        float t = Mathf.Clamp01(m_NumberAnimElapsed / m_NumberAnimDuration);
        float easedT = EaseOutQuad(t);

        float value = Mathf.Lerp(m_NumberAnimFrom, m_NumberAnimTo, easedT);
        m_DisplayedSharedNumber = Mathf.RoundToInt(value);
        m_SharedNumberText.text = m_DisplayedSharedNumber.ToString();

        if (t >= 1.0f)
        {
            m_DisplayedSharedNumber = m_NumberAnimTo;
            m_SharedNumberText.text = m_DisplayedSharedNumber.ToString();
            m_IsNumberAnimating = false;
        }
    }

    //-----------------------------------
    // Remove / Lifetime
    //-----------------------------------

    private void HandleEntryExpired(CombatFeedItem entry)
    {
        bool wasCurrent = entry == m_CurrentEntry;

        m_VisibleEntries.Remove(entry);

        if (wasCurrent)
        {
            m_CurrentEntry = null;
            HideSharedAnimated();
        }

        Destroy(entry.gameObject);
    }

    private void DestroyRemovedEntry(CombatFeedItem entry)
    {
        bool wasCurrent = entry == m_CurrentEntry;

        m_VisibleEntries.Remove(entry);

        if (wasCurrent)
        {
            m_CurrentEntry = null;
            HideSharedAnimated();
        }

        Destroy(entry.gameObject);
    }

    //-----------------------------------
    // Helpers
    //-----------------------------------

    private float GetDeltaTime()
    {
        return m_IgnoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
    }

    private float EaseOutQuad(float t)
    {
        float invT = 1.0f - t;
        return 1.0f - invT * invT;
    }

    private float EaseOutBack(float t)
    {
        const float s = 1.70158f;
        float x = t - 1.0f;
        return 1.0f + (s + 1.0f) * x * x * x + s * x * x;
    }

    private Sprite GetPresetIcon(CombatFeedType type)
    {
        int index = (int)type;

        if (m_IconPresets == null)
        {
            Debug.LogWarning("CombatFeedPanel: m_IconPresets is null.");
            return null;
        }

        if (index < 0 || index >= m_IconPresets.Count)
        {
            Debug.LogWarning("CombatFeedPanel: icon preset index out of range. Type = " + type);
            return null;
        }

        if (m_IconPresets[index] == null)
        {
            Debug.LogWarning("CombatFeedPanel: icon preset is null. Type = " + type);
            return null;
        }

        return m_IconPresets[index];
    }

    private Vector2 GetSlotPos(int index)
    {
        return m_CurrentSlot + new Vector2(0.0f, -m_SlotSpacing * index);
    }

    private float GetSlotAlpha(int index)
    {
        if (index <= 0)
        {
            return m_CurrentAlpha;
        }

        if (index == 1)
        {
            return m_HistoryAlpha1;
        }

        return m_HistoryAlpha2;
    }

    private float GetSlotHold(int index)
    {
        if (index <= 0)
        {
            return m_CurrentHold;
        }

        if (index == 1)
        {
            return m_HistoryHold1;
        }

        return m_HistoryHold2;
    }
}