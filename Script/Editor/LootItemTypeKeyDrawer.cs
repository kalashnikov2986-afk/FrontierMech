#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

//-----------------------------------
// LootItemTypeKeyDrawer
// - 根据 m_CategoryType 只显示对应二级字段
// - 其余二级字段自动清为 None(0)
// - 三级字段：按二级（目前仅 Equipment 的部分类型）显示，并清理无效值
// - m_LootUseEffectType 始终显示且不受清理影响
//
// 注意：不要在 PropertyDrawer 内部调用 serializedObject.Update / ApplyModifiedProperties
//-----------------------------------
[CustomPropertyDrawer(typeof(LootItemTypeKey))]
public class LootItemTypeKeyDrawer : PropertyDrawer
{
    private const float kVSpace = 2f;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        Rect foldRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        property.isExpanded = EditorGUI.Foldout(foldRect, property.isExpanded, label, true);

        if (!property.isExpanded)
        {
            EditorGUI.EndProperty();
            return;
        }

        EditorGUI.indentLevel++;

        //-----------------------------------
        // Find props
        //-----------------------------------
        SerializedProperty pCategory = property.FindPropertyRelative("m_CategoryType");

        SerializedProperty pInventory = property.FindPropertyRelative("m_InventoryType");
        SerializedProperty pWeapon = property.FindPropertyRelative("m_WeaponType");
        SerializedProperty pAmmo = property.FindPropertyRelative("m_AmmoType");
        SerializedProperty pGrenade = property.FindPropertyRelative("m_GrenadeType");
        SerializedProperty pEquipment = property.FindPropertyRelative("m_EquipmentType");
        SerializedProperty pRepairAugment = property.FindPropertyRelative("m_RepairAugmentType");
        SerializedProperty pAccessCard = property.FindPropertyRelative("m_AccessCardType");
        SerializedProperty pTool = property.FindPropertyRelative("m_ToolType");
        SerializedProperty pMisc = property.FindPropertyRelative("m_MiscType");

        SerializedProperty pTier3 = property.FindPropertyRelative("m_Tier3");
        SerializedProperty pUseEffect = property.FindPropertyRelative("m_LootUseEffectType");

        //-----------------------------------
        // Line 1: Category（把 Flags 当“单选主类”用）
        //-----------------------------------
        int lineIndex = 1;
        Rect line = GetLineRect(position, lineIndex++);

        LootItemCategory currentRaw = (LootItemCategory)pCategory.intValue;
        LootItemCategory currentPrimary = GetPrimaryCategorySingle(currentRaw);

        EditorGUI.BeginChangeCheck();
        LootItemCategory newPrimary = (LootItemCategory)EditorGUI.EnumPopup(line, "Category", currentPrimary);
        bool categoryChanged = EditorGUI.EndChangeCheck();

        if (categoryChanged)
        {
            // 强制只保存一个主类（避免 Flags 多选造成逻辑混乱）
            pCategory.intValue = (int)newPrimary;
        }

        // 重新读取（考虑刚刚写回）
        LootItemCategory primary = GetPrimaryCategorySingle((LootItemCategory)pCategory.intValue);

        //-----------------------------------
        // 清理无关二级字段（只在“非 0 时”才清，避免每帧反复写入）
        //-----------------------------------
        CleanupSecondaryByPrimary(
            primary,
            pInventory, pWeapon, pAmmo, pGrenade, pEquipment, pRepairAugment, pAccessCard, pTool, pMisc
        );

        //-----------------------------------
        // Line 2: Secondary（按主类只显示一个）
        //-----------------------------------
        SerializedProperty secondary = GetSecondaryPropertyByPrimary(
            primary,
            pInventory, pWeapon, pAmmo, pGrenade, pEquipment, pRepairAugment, pAccessCard, pTool, pMisc
        );

        bool equipmentChangedThisFrame = false;

        if (secondary != null)
        {
            Rect secondaryRect = GetLineRect(position, lineIndex++);

            // 只有 Equipment 会影响 Tier3，因此这里单独捕获变化
            if (primary == LootItemCategory.Equipment)
            {
                int before = pEquipment.intValue;
                EditorGUI.BeginChangeCheck();
                EditorGUI.PropertyField(secondaryRect, pEquipment, GetSecondaryLabel(primary));
                bool changed = EditorGUI.EndChangeCheck();
                if (changed && before != pEquipment.intValue)
                {
                    equipmentChangedThisFrame = true;
                }
            }
            else
            {
                EditorGUI.PropertyField(secondaryRect, secondary, GetSecondaryLabel(primary));
            }
        }

        //-----------------------------------
        // Tier3：只在特定上下文显示
        // - 先清理无效 Tier3（避免残留）
        // - 若二级切换导致 Tier3 类型变化：清空
        //-----------------------------------
        if (equipmentChangedThisFrame)
        {
            // 二级 EquipmentType 发生变化，Tier3 很可能不再适用
            if (pTier3.intValue != 0)
                pTier3.intValue = 0;
        }

        CleanupTier3ByContext(primary, pEquipment, pTier3);

        if (HasTier3(primary, pEquipment))
        {
            Rect tier3Rect = GetLineRect(position, lineIndex++);
            DrawTier3Field(tier3Rect, pTier3, primary, pEquipment);
        }

        //-----------------------------------
        // Always show: LootUseEffectType（不受影响）
        //-----------------------------------
        Rect effectRect = GetLineRect(position, lineIndex++);
        EditorGUI.PropertyField(effectRect, pUseEffect, new GUIContent("Use Effect"));

        EditorGUI.indentLevel--;
        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded)
            return EditorGUIUtility.singleLineHeight;

        SerializedProperty pCategory = property.FindPropertyRelative("m_CategoryType");
        SerializedProperty pEquipment = property.FindPropertyRelative("m_EquipmentType");

        LootItemCategory primary = GetPrimaryCategorySingle((LootItemCategory)pCategory.intValue);

        // lines: foldout + category + useEffect + (optional secondary) + (optional tier3)
        int lines = 1 + 1 + 1; // foldout + category + useEffect
        if (HasSecondary(primary))
            lines += 1;
        if (HasTier3(primary, pEquipment))
            lines += 1;

        return lines * EditorGUIUtility.singleLineHeight + (lines - 1) * kVSpace;
    }

    //-----------------------------------
    // Layout helper
    //-----------------------------------
    private static Rect GetLineRect(Rect position, int lineIndexFrom0Top)
    {
        float y = position.y + lineIndexFrom0Top * (EditorGUIUtility.singleLineHeight + kVSpace);
        return new Rect(position.x, y, position.width, EditorGUIUtility.singleLineHeight);
    }

    //-----------------------------------
    // 从 Flags 里取“最低位”当主类（与你 runtime 逻辑一致）
    //-----------------------------------
    private static LootItemCategory GetPrimaryCategorySingle(LootItemCategory flags)
    {
        if (flags == LootItemCategory.None)
            return LootItemCategory.None;

        int mask = (int)flags;
        int lowestBit = mask & -mask;
        return (LootItemCategory)lowestBit;
    }

    private static bool HasSecondary(LootItemCategory primary)
    {
        switch (primary)
        {
            case LootItemCategory.Inventory:
            case LootItemCategory.Weapon:
            case LootItemCategory.Ammo:
            case LootItemCategory.Grenade:
            case LootItemCategory.Equipment:
            case LootItemCategory.RepairAugment:
            case LootItemCategory.AccessCard:
            case LootItemCategory.Tool:
            case LootItemCategory.Misc:
                return true;
            default:
                return false;
        }
    }

    private static GUIContent GetSecondaryLabel(LootItemCategory primary)
    {
        switch (primary)
        {
            case LootItemCategory.Inventory: return new GUIContent("Inventory Type");
            case LootItemCategory.Weapon: return new GUIContent("Weapon Type");
            case LootItemCategory.Ammo: return new GUIContent("Ammo Type");
            case LootItemCategory.Grenade: return new GUIContent("Grenade Type");
            case LootItemCategory.Equipment: return new GUIContent("Equipment Type");
            case LootItemCategory.RepairAugment: return new GUIContent("RepairAugment Type");
            case LootItemCategory.AccessCard: return new GUIContent("AccessCard Type");
            case LootItemCategory.Tool: return new GUIContent("Tool Type");
            case LootItemCategory.Misc: return new GUIContent("Misc Type");
            default: return GUIContent.none;
        }
    }

    private static SerializedProperty GetSecondaryPropertyByPrimary(
        LootItemCategory primary,
        SerializedProperty pInventory,
        SerializedProperty pWeapon,
        SerializedProperty pAmmo,
        SerializedProperty pGrenade,
        SerializedProperty pEquipment,
        SerializedProperty pRepairAugment,
        SerializedProperty pAccessCard,
        SerializedProperty pTool,
        SerializedProperty pMisc)
    {
        switch (primary)
        {
            case LootItemCategory.Inventory: return pInventory;
            case LootItemCategory.Weapon: return pWeapon;
            case LootItemCategory.Ammo: return pAmmo;
            case LootItemCategory.Grenade: return pGrenade;
            case LootItemCategory.Equipment: return pEquipment;
            case LootItemCategory.RepairAugment: return pRepairAugment;
            case LootItemCategory.AccessCard: return pAccessCard;
            case LootItemCategory.Tool: return pTool;
            case LootItemCategory.Misc: return pMisc;
            default:
                return null;
        }
    }

    //-----------------------------------
    // 清理无关二级字段：
    // - 只在“非 0 时”才清，避免每帧反复写入导致 prefab override/dirty 抖动
    //-----------------------------------
    private static void CleanupSecondaryByPrimary(
        LootItemCategory primary,
        SerializedProperty pInventory,
        SerializedProperty pWeapon,
        SerializedProperty pAmmo,
        SerializedProperty pGrenade,
        SerializedProperty pEquipment,
        SerializedProperty pRepairAugment,
        SerializedProperty pAccessCard,
        SerializedProperty pTool,
        SerializedProperty pMisc)
    {
        if (primary != LootItemCategory.Inventory && pInventory.intValue != 0) pInventory.intValue = 0;
        if (primary != LootItemCategory.Weapon && pWeapon.intValue != 0) pWeapon.intValue = 0;
        if (primary != LootItemCategory.Ammo && pAmmo.intValue != 0) pAmmo.intValue = 0;
        if (primary != LootItemCategory.Grenade && pGrenade.intValue != 0) pGrenade.intValue = 0;
        if (primary != LootItemCategory.Equipment && pEquipment.intValue != 0) pEquipment.intValue = 0;
        if (primary != LootItemCategory.RepairAugment && pRepairAugment.intValue != 0) pRepairAugment.intValue = 0;
        if (primary != LootItemCategory.AccessCard && pAccessCard.intValue != 0) pAccessCard.intValue = 0;
        if (primary != LootItemCategory.Tool && pTool.intValue != 0) pTool.intValue = 0;
        if (primary != LootItemCategory.Misc && pMisc.intValue != 0) pMisc.intValue = 0;
    }

    //=========================================================
    // Tier3 logic
    //=========================================================

    //-----------------------------------
    // 当前版本：Tier3 只在 Equipment 的部分二级类型下有效
    //-----------------------------------
    private static bool HasTier3(LootItemCategory primary, SerializedProperty pEquipment)
    {
        if (primary != LootItemCategory.Equipment)
            return false;

        LootEquipmentType equipType = (LootEquipmentType)pEquipment.intValue;
        switch (equipType)
        {
            case LootEquipmentType.MechBaseAugment:
            case LootEquipmentType.MechWeaponAugment:
            case LootEquipmentType.TurretWeaponAugment:
                return true;
            default:
                return false;
        }
    }

    private static void CleanupTier3ByContext(
        LootItemCategory primary,
        SerializedProperty pEquipment,
        SerializedProperty pTier3)
    {
        // 非适用上下文：清掉残留
        if (!HasTier3(primary, pEquipment))
        {
            if (pTier3.intValue != 0)
                pTier3.intValue = 0;
        }
    }

    private static GUIContent GetTier3Label(LootEquipmentType equipType)
    {
        switch (equipType)
        {
            case LootEquipmentType.MechBaseAugment:
                return new GUIContent("Mech Base Augment");
            case LootEquipmentType.MechWeaponAugment:
                return new GUIContent("Mech Weapon Augment");
            case LootEquipmentType.TurretWeaponAugment:
                return new GUIContent("Turret Weapon Augment");
            default:
                return new GUIContent("Tier3");
        }
    }

    private static void DrawTier3Field(
        Rect rect,
        SerializedProperty pTier3,
        LootItemCategory primary,
        SerializedProperty pEquipment)
    {
        if (primary != LootItemCategory.Equipment)
            return;

        LootEquipmentType equipType = (LootEquipmentType)pEquipment.intValue;

        if (equipType == LootEquipmentType.MechBaseAugment)
        {
            LootEquipmentMechBaseAugment current = (LootEquipmentMechBaseAugment)pTier3.intValue;
            EditorGUI.BeginChangeCheck();
            LootEquipmentMechBaseAugment next =
                (LootEquipmentMechBaseAugment)EditorGUI.EnumPopup(rect, GetTier3Label(equipType), current);
            if (EditorGUI.EndChangeCheck())
                pTier3.intValue = (int)next;

            return;
        }

        if (equipType == LootEquipmentType.MechWeaponAugment)
        {
            LootEquipmentMechWeaponAugment current = (LootEquipmentMechWeaponAugment)pTier3.intValue;
            EditorGUI.BeginChangeCheck();
            LootEquipmentMechWeaponAugment next =
                (LootEquipmentMechWeaponAugment)EditorGUI.EnumPopup(rect, GetTier3Label(equipType), current);
            if (EditorGUI.EndChangeCheck())
                pTier3.intValue = (int)next;

            return;
        }
        if (equipType == LootEquipmentType.TurretWeaponAugment)
        {
            LootEquipmentTurretWeaponAugment current = (LootEquipmentTurretWeaponAugment)pTier3.intValue;
            EditorGUI.BeginChangeCheck();
            LootEquipmentTurretWeaponAugment next =
                (LootEquipmentTurretWeaponAugment)EditorGUI.EnumPopup(rect, GetTier3Label(equipType), current);
            if (EditorGUI.EndChangeCheck())
                pTier3.intValue = (int)next;

            return;
        }
        // 其他 EquipmentType：不显示 Tier3（HasTier3 已保证通常不会进来）
    }
}
#endif
