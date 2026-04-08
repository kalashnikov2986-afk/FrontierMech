using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class WeaponSlotEntrySkill
{
    public bool m_Enable = true;
    public GameConstants.BodyPartIndex m_Slot;   // The slot type (Primary, Secondary, etc.)
    public SkillData m_Skill;     // The weapon assigned to the slot
    public GlobalInputManager.CtrlButton m_Hotkey; // ÐÂÔö£ºQ/E Î»ÖÃ
}

[CreateAssetMenu(fileName = "New Skill List Data", menuName = "ScriptableObjects/Unit/SkillListData", order = 1)]
public class SkillListData : ScriptableObject
{
    [Header("General Settings")]
    [Tooltip("The side this unit belongs to.")]
    public List<WeaponSlotEntrySkill> m_Skills;
}