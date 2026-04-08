using TMPro;
using UnityEngine;
using UnityEngine.UI;

//-----------------------------------
// UpgradeNodeVisualState
//-----------------------------------
public enum UpgradeNodeVisualState
{
    Locked = 0,
    Blocked = 1,
    Available = 2,
    Applied = 3,
}

//-----------------------------------
// UpgradeTreeNodeItem
//-----------------------------------
public class UpgradeTreeNodeItem : MonoBehaviour
{
    [SerializeField] private RectTransform m_Root;
    [SerializeField] private GenericButton m_Button;
    [SerializeField] private Image m_Background;
    [SerializeField] private TextMeshProUGUI m_NameText;
    [SerializeField] private TextMeshProUGUI m_StateText;
    [SerializeField] private GameObject m_SelectedMark;

    [Header("Colors")]
    [SerializeField] private Color m_LockedColor = new Color(0.25f, 0.25f, 0.25f, 1f);
    [SerializeField] private Color m_BlockedColor = new Color(0.45f, 0.45f, 0.25f, 1f);
    [SerializeField] private Color m_AvailableColor = new Color(0.20f, 0.55f, 0.20f, 1f);
    [SerializeField] private Color m_AppliedColor = new Color(0.20f, 0.55f, 0.85f, 1f);

    private UpgradeTreePanel m_Owner;
    private UpgradeNodeDataAsset m_Data;
    private UpgradeNodeVisualState m_State;

    public RectTransform Root
    {
        get { return m_Root; }
    }

    public UpgradeNodeDataAsset Data
    {
        get { return m_Data; }
    }

    private void Awake()
    {
        m_Button.m_KeepSelectedOnClick = true;
        m_Button.m_OnSelect += OnClickSelf;
    }

    public void Bind(UpgradeTreePanel owner, UpgradeNodeDataAsset data, UpgradeNodeVisualState state)
    {
        m_Owner = owner;
        m_Data = data;
        m_NameText.text = data != null ? data.name : "NULL";

        RefreshState(state);
        SetSelectedVisual(false);
    }

    public void RefreshState(UpgradeNodeVisualState state)
    {
        m_State = state;

        switch (m_State)
        {
            case UpgradeNodeVisualState.Locked:
                m_Background.color = m_LockedColor;
                m_StateText.text = "Locked";
                break;
            case UpgradeNodeVisualState.Blocked:
                m_Background.color = m_BlockedColor;
                m_StateText.text = "Blocked";
                break;
            case UpgradeNodeVisualState.Available:
                m_Background.color = m_AvailableColor;
                m_StateText.text = "Available";
                break;
            case UpgradeNodeVisualState.Applied:
                m_Background.color = m_AppliedColor;
                m_StateText.text = "Applied";
                break;
        }
    }

    public void SetSelectedVisual(bool selected)
    {
        if (m_SelectedMark != null)
            m_SelectedMark.SetActive(selected);

        if (!selected)
            m_Button.Deselect();
    }

    private void OnClickSelf()
    {
        if (m_Owner != null)
            m_Owner.OnNodeSelected(this);
    }
}