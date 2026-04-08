#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

//-----------------------------------
// LootReceiveFilterDrawer
// - CategoryMask 勾选的分类：显示对应 Allowed 数组
// - 未勾选的分类：隐藏并自动清空对应数组（避免残留影响逻辑）
// - 每个数组提供快捷按钮：Allow All(清空) / Select All Values(填满全部非 None)
//-----------------------------------
[CustomPropertyDrawer(typeof(LootReceiveFilter))]
public class LootReceiveFilterDrawer : PropertyDrawer
{
    private const float kVSpace = 2f;
    private const float kButtonW = 110f;
    private const float kButtonGap = 4f;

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

        SerializedProperty pMask = property.FindPropertyRelative("m_CategoryMask");

        SerializedProperty pInv = property.FindPropertyRelative("m_AllowedInventoryTypes");
        SerializedProperty pWeapon = property.FindPropertyRelative("m_AllowedWeaponTypes");
        SerializedProperty pAmmo = property.FindPropertyRelative("m_AllowedAmmoTypes");
        SerializedProperty pGrenade = property.FindPropertyRelative("m_AllowedGrenadeTypes");
        SerializedProperty pEquip = property.FindPropertyRelative("m_AllowedEquipmentTypes");
        SerializedProperty pRepair = property.FindPropertyRelative("m_AllowedRepairAugmentTypes");
        SerializedProperty pCard = property.FindPropertyRelative("m_AllowedAccessCardTypes");
        SerializedProperty pTool = property.FindPropertyRelative("m_AllowedToolTypes");
        SerializedProperty pMisc = property.FindPropertyRelative("m_AllowedMiscTypes");

        float y = position.y + EditorGUIUtility.singleLineHeight + kVSpace;

        // ---------------------------
        // Line: CategoryMask (+ quick buttons)
        // EnumFlagsField 是 Unity 官方 flags UI：包含 Nothing/Everything 等选项:contentReference[oaicite:3]{index=3}
        // ---------------------------
        Rect maskRect = new Rect(position.x, y, position.width, EditorGUIUtility.singleLineHeight);

        Rect maskFieldRect = new Rect(maskRect.x, maskRect.y, maskRect.width - (kButtonW * 2 + kButtonGap), maskRect.height);
        Rect btnAllRect = new Rect(maskFieldRect.xMax + kButtonGap, maskRect.y, kButtonW, maskRect.height);
        Rect btnNoneRect = new Rect(btnAllRect.xMax + kButtonGap, maskRect.y, kButtonW, maskRect.height);

        Enum currentMaskEnum = (LootItemCategory)pMask.intValue;
        Enum newMaskEnum = EditorGUI.EnumFlagsField(maskFieldRect, new GUIContent("Category Mask"), currentMaskEnum);
        int newMaskInt = Convert.ToInt32(newMaskEnum);

        if (GUI.Button(btnAllRect, "All Defined"))
        {
            newMaskInt = (int)GetAllDefinedCategoryMask();
        }
        if (GUI.Button(btnNoneRect, "None"))
        {
            newMaskInt = (int)LootItemCategory.None;
        }

        if (newMaskInt != pMask.intValue)
        {
            pMask.intValue = newMaskInt;
        }

        LootItemCategory mask = (LootItemCategory)pMask.intValue;

        y += EditorGUIUtility.singleLineHeight + kVSpace;

        // ---------------------------
        // 自动清理：一级分类未勾选 -> 清空对应数组
        // ClearArray 官方等价于 arraySize=0:contentReference[oaicite:4]{index=4}
        // ---------------------------
        AutoClearIfCategoryOff(mask, LootItemCategory.Inventory, pInv);
        AutoClearIfCategoryOff(mask, LootItemCategory.Weapon, pWeapon);
        AutoClearIfCategoryOff(mask, LootItemCategory.Ammo, pAmmo);
        AutoClearIfCategoryOff(mask, LootItemCategory.Grenade, pGrenade);
        AutoClearIfCategoryOff(mask, LootItemCategory.Equipment, pEquip);
        AutoClearIfCategoryOff(mask, LootItemCategory.RepairAugment, pRepair);
        AutoClearIfCategoryOff(mask, LootItemCategory.AccessCard, pCard);
        AutoClearIfCategoryOff(mask, LootItemCategory.Tool, pTool);
        AutoClearIfCategoryOff(mask, LootItemCategory.Misc, pMisc);

        // ---------------------------
        // Draw sections (only when category enabled)
        // ---------------------------
        if (Has(mask, LootItemCategory.Inventory))
            y = DrawEnumArraySection<LootInventoryType>(position.x, y, position.width, "Inventory Types", pInv);

        if (Has(mask, LootItemCategory.Weapon))
            y = DrawEnumArraySection<LootWeaponType>(position.x, y, position.width, "Weapon Types", pWeapon);

        if (Has(mask, LootItemCategory.Ammo))
            y = DrawEnumArraySection<LootAmmoType>(position.x, y, position.width, "Ammo Types", pAmmo);

        if (Has(mask, LootItemCategory.Grenade))
            y = DrawEnumArraySection<LootGrenadeType>(position.x, y, position.width, "Grenade Types", pGrenade);

        if (Has(mask, LootItemCategory.Equipment))
            y = DrawEnumArraySection<LootEquipmentType>(position.x, y, position.width, "Equipment Types", pEquip);

        if (Has(mask, LootItemCategory.RepairAugment))
            y = DrawEnumArraySection<LootRepairAugmentType>(position.x, y, position.width, "Repair/Augment Types", pRepair);

        if (Has(mask, LootItemCategory.AccessCard))
            y = DrawEnumArraySection<LootAccessCardType>(position.x, y, position.width, "Access Card Types", pCard);

        if (Has(mask, LootItemCategory.Tool))
            y = DrawEnumArraySection<LootToolType>(position.x, y, position.width, "Tool Types", pTool);

        if (Has(mask, LootItemCategory.Misc))
            y = DrawEnumArraySection<LootMiscType>(position.x, y, position.width, "Misc Types", pMisc);

        EditorGUI.indentLevel--;
        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded)
            return EditorGUIUtility.singleLineHeight;

        SerializedProperty pMask = property.FindPropertyRelative("m_CategoryMask");

        SerializedProperty pInv = property.FindPropertyRelative("m_AllowedInventoryTypes");
        SerializedProperty pWeapon = property.FindPropertyRelative("m_AllowedWeaponTypes");
        SerializedProperty pAmmo = property.FindPropertyRelative("m_AllowedAmmoTypes");
        SerializedProperty pGrenade = property.FindPropertyRelative("m_AllowedGrenadeTypes");
        SerializedProperty pEquip = property.FindPropertyRelative("m_AllowedEquipmentTypes");
        SerializedProperty pRepair = property.FindPropertyRelative("m_AllowedRepairAugmentTypes");
        SerializedProperty pCard = property.FindPropertyRelative("m_AllowedAccessCardTypes");
        SerializedProperty pTool = property.FindPropertyRelative("m_AllowedToolTypes");
        SerializedProperty pMisc = property.FindPropertyRelative("m_AllowedMiscTypes");

        LootItemCategory mask = (LootItemCategory)pMask.intValue;

        float h = 0f;

        // foldout
        h += EditorGUIUtility.singleLineHeight;

        // CategoryMask line
        h += kVSpace + EditorGUIUtility.singleLineHeight;

        // sections (each: header line + array children height)
        if (Has(mask, LootItemCategory.Inventory)) h += GetSectionHeight(pInv);
        if (Has(mask, LootItemCategory.Weapon)) h += GetSectionHeight(pWeapon);
        if (Has(mask, LootItemCategory.Ammo)) h += GetSectionHeight(pAmmo);
        if (Has(mask, LootItemCategory.Grenade)) h += GetSectionHeight(pGrenade);
        if (Has(mask, LootItemCategory.Equipment)) h += GetSectionHeight(pEquip);
        if (Has(mask, LootItemCategory.RepairAugment)) h += GetSectionHeight(pRepair);
        if (Has(mask, LootItemCategory.AccessCard)) h += GetSectionHeight(pCard);
        if (Has(mask, LootItemCategory.Tool)) h += GetSectionHeight(pTool);
        if (Has(mask, LootItemCategory.Misc)) h += GetSectionHeight(pMisc);

        return h;
    }

    // ---------------------------
    // Section drawing
    // ---------------------------
    private float DrawEnumArraySection<TEnum>(float x, float y, float width, string title, SerializedProperty arrayProp)
        where TEnum : struct, Enum
    {
        // Header line: title + buttons
        Rect headerRect = new Rect(x, y, width, EditorGUIUtility.singleLineHeight);

        Rect titleRect = new Rect(headerRect.x, headerRect.y, headerRect.width - (kButtonW * 2 + kButtonGap), headerRect.height);
        Rect allowAllRect = new Rect(titleRect.xMax + kButtonGap, headerRect.y, kButtonW, headerRect.height);
        Rect selectAllRect = new Rect(allowAllRect.xMax + kButtonGap, headerRect.y, kButtonW, headerRect.height);

        EditorGUI.LabelField(titleRect, title, EditorStyles.boldLabel);

        if (GUI.Button(allowAllRect, "Allow All"))
        {
            // 你 ListMatch 规则里：空数组 => true，所以清空就是“不限制”
            // ClearArray 官方等价 arraySize=0:contentReference[oaicite:5]{index=5}
            if (arrayProp != null && arrayProp.isArray)
                arrayProp.ClearArray();
        }

        if (GUI.Button(selectAllRect, "Select All Values"))
        {
            FillEnumArrayAllValues<TEnum>(arrayProp, includeNone: false);
        }

        y += EditorGUIUtility.singleLineHeight + kVSpace;

        // Draw actual array (Unity 默认数组 UI)
        if (arrayProp != null)
        {
            float ph = EditorGUI.GetPropertyHeight(arrayProp, true);
            Rect propRect = new Rect(x, y, width, ph);
            EditorGUI.PropertyField(propRect, arrayProp, new GUIContent("Allowed"), true);
            y += ph + kVSpace;
        }

        return y;
    }

    private static float GetSectionHeight(SerializedProperty arrayProp)
    {
        if (arrayProp == null)
            return 0f;

        float h = 0f;

        // header line
        h += kVSpace + EditorGUIUtility.singleLineHeight;

        // array body
        h += kVSpace + EditorGUI.GetPropertyHeight(arrayProp, true);

        return h;
    }

    // ---------------------------
    // Helpers
    // ---------------------------
    private static bool Has(LootItemCategory mask, LootItemCategory bit)
    {
        return (mask & bit) != 0;
    }

    private static void AutoClearIfCategoryOff(LootItemCategory mask, LootItemCategory bit, SerializedProperty arrayProp)
    {
        if (arrayProp == null || !arrayProp.isArray)
            return;

        if (!Has(mask, bit))
        {
            if (arrayProp.arraySize > 0)
                arrayProp.ClearArray();
        }
    }

    private static LootItemCategory GetAllDefinedCategoryMask()
    {
        Array values = Enum.GetValues(typeof(LootItemCategory));
        LootItemCategory mask = LootItemCategory.None;

        for (int i = 0; i < values.Length; i++)
        {
            LootItemCategory v = (LootItemCategory)values.GetValue(i);
            if (v == LootItemCategory.None)
                continue;

            mask |= v;
        }

        return mask;
    }

    private static void FillEnumArrayAllValues<TEnum>(SerializedProperty arrayProp, bool includeNone)
        where TEnum : struct, Enum
    {
        if (arrayProp == null || !arrayProp.isArray)
            return;

        Array values = Enum.GetValues(typeof(TEnum));

        // 先数一遍需要多少个
        int count = 0;
        for (int i = 0; i < values.Length; i++)
        {
            TEnum v = (TEnum)values.GetValue(i);
            int iv = Convert.ToInt32(v);
            if (!includeNone && iv == 0)
                continue;
            count++;
        }

        arrayProp.arraySize = count;

        int writeIndex = 0;
        for (int i = 0; i < values.Length; i++)
        {
            TEnum v = (TEnum)values.GetValue(i);
            int iv = Convert.ToInt32(v);
            if (!includeNone && iv == 0)
                continue;

            SerializedProperty elem = arrayProp.GetArrayElementAtIndex(writeIndex);
            // enum 的 SerializedProperty 最稳就是写 intValue
            elem.intValue = iv;

            writeIndex++;
        }
    }
}
#endif
