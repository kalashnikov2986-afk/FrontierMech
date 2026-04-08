//-----------------------------------
// CostWidget
// - 固定最大数量版本：
//   2 个文字需求
//   1 个普通货币
//   1 个稀有货币
//   2 个道具需求
// - 直接通过 GlobalGameEconomyManager 读取当前拥有值
//-----------------------------------
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CostWidget : MonoBehaviour
{
    //-----------------------------------
    // Refs
    //-----------------------------------
    [Serializable]
    private class TextRequirementRef
    {
        public GameObject m_Root;
        public GameObject m_InsufficientIndicator;
        public TextMeshProUGUI m_DescText;

        public void Hide()
        {
            if (m_Root != null)
                m_Root.SetActive(false);
        }

        public void Set(string desc, bool isSatisfied)
        {
            if (m_Root == null)
                return;

            bool show = !string.IsNullOrEmpty(desc);
            m_Root.SetActive(show);

            if (!show)
                return;

            if (m_DescText != null)
                m_DescText.text = desc;

            if (m_InsufficientIndicator != null)
                m_InsufficientIndicator.SetActive(!isSatisfied);
        }
    }

    [Serializable]
    private class CurrencyRequirementRef
    {
        public GameObject m_Root;
        public GameObject m_InsufficientIndicator;
        public TextMeshProUGUI m_CountText;

        public void Hide()
        {
            if (m_Root != null)
                m_Root.SetActive(false);
        }

        public void Set(int current, int required)
        {
            if (m_Root == null)
                return;

            bool show = required > 0;
            m_Root.SetActive(show);

            if (!show)
                return;

            if (m_CountText != null)
                m_CountText.text = required.ToString();//CostWidget.FormatCount(current, required);

            if (m_InsufficientIndicator != null)
                m_InsufficientIndicator.SetActive(current < required);
        }
    }

    [Serializable]
    private class ItemRequirementRef
    {
        public GameObject m_Root;
        public GameObject m_InsufficientIndicator;
        public Image m_Icon;
        public TextMeshProUGUI m_CountText;

        public void Hide()
        {
            if (m_Root != null)
                m_Root.SetActive(false);
        }

        public void Set(int current, int required, Sprite icon)
        {
            if (m_Root == null)
                return;

            bool show = required > 0;
            m_Root.SetActive(show);

            if (!show)
                return;

            if (m_Icon != null)
            {
                m_Icon.sprite = icon;
                m_Icon.enabled = icon != null;
            }

            if (m_CountText != null)
                m_CountText.text = CostWidget.FormatCount(current, required);

            if (m_InsufficientIndicator != null)
                m_InsufficientIndicator.SetActive(current < required);
        }
    }

    //-----------------------------------
    // Inspector
    //-----------------------------------
    [Header("Text Requirements")]
    [SerializeField] private TextRequirementRef[] m_TextRequirements = new TextRequirementRef[2];

    [Header("Currencies")]
    [SerializeField] private CurrencyRequirementRef m_Credits;
    [SerializeField] private CurrencyRequirementRef m_RareCredits;

    [Header("Item Requirements")]
    [SerializeField] private ItemRequirementRef[] m_ItemRequirements = new ItemRequirementRef[2];

    //-----------------------------------
    // Unity
    //-----------------------------------
    private void Awake()
    {
        HideAll();
    }

    //-----------------------------------
    // Public
    //-----------------------------------
    public void HideAll()
    {
        HideTextRequirements();
        HideCurrencyRequirements();
        HideItemRequirements();
    }

    public void HideTextRequirements()
    {
        for (int i = 0; i < m_TextRequirements.Length; i++)
        {
            if (m_TextRequirements[i] != null)
                m_TextRequirements[i].Hide();
        }
    }

    public void HideCurrencyRequirements()
    {
        if (m_Credits != null)
            m_Credits.Hide();

        if (m_RareCredits != null)
            m_RareCredits.Hide();
    }

    public void HideItemRequirements()
    {
        for (int i = 0; i < m_ItemRequirements.Length; i++)
        {
            if (m_ItemRequirements[i] != null)
                m_ItemRequirements[i].Hide();
        }
    }

    public void SetTextRequirement(int index, string desc, bool isSatisfied)
    {
        if (index < 0 || index >= m_TextRequirements.Length)
            return;

        if (m_TextRequirements[index] == null)
            return;

        m_TextRequirements[index].Set(desc, isSatisfied);
    }

    public void SetCredits(int current, int required)
    {
        if (m_Credits == null)
            return;

        m_Credits.Set(current, required);
    }

    public void SetRareCredits(int current, int required)
    {
        if (m_RareCredits == null)
            return;

        m_RareCredits.Set(current, required);
    }

    public void SetItemRequirement(int index, string itemGuid, int current, int required)
    {
        if (index < 0 || index >= m_ItemRequirements.Length)
            return;

        if (m_ItemRequirements[index] == null)
            return;

        if (required <= 0 || string.IsNullOrEmpty(itemGuid))
        {
            m_ItemRequirements[index].Hide();
            return;
        }

        DataAssetLoot lootData = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(itemGuid);
        Sprite icon = lootData != null ? lootData.GetIcon() : null;

        m_ItemRequirements[index].Set(current, required, icon);
    }

    //-----------------------------------
    // 主接口：
    // - 只根据 TransferBundle 刷新货币 + 道具需求
    // - 文字需求默认隐藏，外部可再单独 SetTextRequirement
    //-----------------------------------
    public void SetByTransferBundle(TransferBundle cost)
    {
        HideAll();

        GlobalGameEconomyManager eco = GlobalGameManager.Instance.m_GlobalGameEconomyManager;
        if (eco == null)
            return;

        Currency currentCurrency = eco.GetCurrentCurrency();

        SetCredits(currentCurrency.m_Credits, cost.m_Currency.m_Credits);
        SetRareCredits(currentCurrency.m_RareCredits, cost.m_Currency.m_RareCredits);

        List<ItemAmount> items = cost.m_Items;
        if (items == null || items.Count <= 0)
            return;

        int itemCount = Mathf.Min(items.Count, m_ItemRequirements.Length);
        for (int i = 0; i < itemCount; i++)
        {
            ItemAmount need = items[i];
            int currentAmount = eco.GetOwnedItemCount(need.m_ItemGuid);

            SetItemRequirement(
                i,
                need.m_ItemGuid,
                currentAmount,
                need.m_Amount
            );
        }
    }

    //-----------------------------------
    // 主接口：
    // - TransferBundle + 文字条件一起设置
    //-----------------------------------
    public void SetByTransferBundle(
        TransferBundle cost,
        string textDesc0,
        bool textSatisfied0,
        string textDesc1,
        bool textSatisfied1)
    {
        SetByTransferBundle(cost);

        SetTextRequirement(0, textDesc0, textSatisfied0);
        SetTextRequirement(1, textDesc1, textSatisfied1);
    }

    //-----------------------------------
    // 扩展接口：
    // - 先刷新成本，再用列表覆盖文字条件
    //-----------------------------------
    public void SetByTransferBundle(
        TransferBundle cost,
        List<string> textDescs,
        List<bool> textSatisfiedList)
    {
        SetByTransferBundle(cost);

        if (textDescs == null || textSatisfiedList == null)
            return;

        int count = Mathf.Min(m_TextRequirements.Length, textDescs.Count, textSatisfiedList.Count);
        for (int i = 0; i < count; i++)
        {
            SetTextRequirement(i, textDescs[i], textSatisfiedList[i]);
        }
    }

    //-----------------------------------
    // Private
    //-----------------------------------
    private static string FormatCount(int current, int required)
    {
        return "(" + current + "/" + required + ")";
    }
}