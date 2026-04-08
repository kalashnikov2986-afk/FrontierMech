//-----------------------------------
// MenuWidget
//-----------------------------------
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class MenuWidget : UIPanelBase
{
    [SerializeField]
    private List<GenericButton> m_ButtonSlots = new List<GenericButton>();

    private readonly List<TaskMenuEntryData> m_Entries = new List<TaskMenuEntryData>();
    private int m_SelectedIndex = -1;
    private Action<TaskMenuEntryData> m_OnSelected;

    protected virtual void Awake()
    {
        RegisterButtons();
        ClearSelection();
    }

    public int GetCapacity()
    {
        return m_ButtonSlots.Count;
    }

    public int GetEntryCount()
    {
        return m_Entries.Count;
    }

    public void Bind(List<TaskMenuEntryData> entries, Action<TaskMenuEntryData> onSelected, bool autoSelectFirst)
    {
        m_OnSelected = onSelected;
        m_Entries.Clear();

        int max = m_ButtonSlots.Count;
        int count = entries != null ? Mathf.Min(entries.Count, max) : 0;

        for (int i = 0; i < count; i++)
        {
            m_Entries.Add(entries[i]);
        }

        for (int i = 0; i < m_ButtonSlots.Count; i++)
        {
            GenericButton button = m_ButtonSlots[i];
            if (button == null)
                continue;

            bool hasEntry = i < m_Entries.Count;
            button.gameObject.SetActive(hasEntry);

            if (!hasEntry)
            {
                button.SetBadge(false);
                button.SetNormalVisual();

                TextMeshProUGUI emptyText = GetButtonText(button);
                if (emptyText != null)
                    emptyText.text = string.Empty;

                continue;
            }

            TaskMenuEntryData entry = m_Entries[i];

            TextMeshProUGUI text = GetButtonText(button);
            if (text != null)
                text.text = entry.m_Title;

            button.SetBadge(entry.m_ShowBadge);
        }

        if (m_Entries.Count <= 0)
        {
            m_SelectedIndex = -1;
            ApplySelectionVisual();
            return;
        }

        if (autoSelectFirst)
            SelectIndex(0, true);
        else
            ApplySelectionVisual();
    }

    public void Clear()
    {
        m_Entries.Clear();
        m_SelectedIndex = -1;

        for (int i = 0; i < m_ButtonSlots.Count; i++)
        {
            GenericButton button = m_ButtonSlots[i];
            if (button == null)
                continue;

            button.gameObject.SetActive(false);
            button.SetBadge(false);
            button.SetNormalVisual();

            TextMeshProUGUI text = GetButtonText(button);
            if (text != null)
                text.text = string.Empty;
        }
    }

    public void ClearSelection()
    {
        m_SelectedIndex = -1;
        ApplySelectionVisual();
    }

    public bool SelectIndex(int index, bool notify)
    {
        if (index < 0 || index >= m_Entries.Count)
            return false;

        m_SelectedIndex = index;
        ApplySelectionVisual();

        if (notify && m_OnSelected != null)
            m_OnSelected.Invoke(m_Entries[index]);

        return true;
    }

    public bool SelectById(string id, bool notify)
    {
        if (string.IsNullOrEmpty(id))
            return false;

        for (int i = 0; i < m_Entries.Count; i++)
        {
            TaskMenuEntryData entry = m_Entries[i];
            if (entry == null)
                continue;

            if (string.Equals(entry.m_Id, id, StringComparison.Ordinal))
                return SelectIndex(i, notify);
        }

        return false;
    }

    private void RegisterButtons()
    {
        for (int i = 0; i < m_ButtonSlots.Count; i++)
        {
            GenericButton button = m_ButtonSlots[i];
            if (button == null)
                continue;

            int capturedIndex = i;
            button.m_OnSelect = delegate ()
            {
                OnClickSlot(capturedIndex);
            };
        }
    }

    private void OnClickSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= m_Entries.Count)
            return;

        SelectIndex(slotIndex, true);
    }

    private void ApplySelectionVisual()
    {
        for (int i = 0; i < m_ButtonSlots.Count; i++)
        {
            GenericButton button = m_ButtonSlots[i];
            if (button == null)
                continue;

            bool selected = i == m_SelectedIndex && i < m_Entries.Count;
            button.SetSelectedVisual(selected);
        }
    }

    private TextMeshProUGUI GetButtonText(GenericButton button)
    {
        if (button == null)
            return null;

        return button.GetComponentInChildren<TextMeshProUGUI>(true);
    }
}