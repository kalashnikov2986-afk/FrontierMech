using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

[CustomPropertyDrawer(typeof(GenericObjectDropdown))]
public class GenericObjectDropdownDrawer : PropertyDrawer
{
    //-----------------------------------
    // 缓存：枚举 -> SO
    //-----------------------------------
    private readonly Dictionary<GenericPoolingManager.GenericType, GenericObjectDictionarySO> m_Cache =
        new Dictionary<GenericPoolingManager.GenericType, GenericObjectDictionarySO>();

    //-----------------------------------
    // 你可以统一放的目录，也可以换成别的
    //-----------------------------------
    private const string c_BaseFolder = "Assets/ScriptableObjects/";

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        GenericObjectDropdown attr = (GenericObjectDropdown)attribute;
        GenericPoolingManager.GenericType type = attr.m_Type;

        // 1. 先从缓存拿
        GenericObjectDictionarySO dict;
        if (!m_Cache.TryGetValue(type, out dict) || dict == null)
        {
            // 2. 如果缓存里没有，就按规则加载
            dict = LoadDictionaryByType(type);
            m_Cache[type] = dict;   // 不管成不成，都写回，避免疯狂加载
        }

        if (dict == null)
        {
            EditorGUI.LabelField(position, label.text, $"No dictionary for: {type}");
            return;
        }

        // 3. 列名字
        int count = dict.m_Resources.Count;
        if (count == 0)
        {
            EditorGUI.LabelField(position, label.text, $"Empty dictionary ({type})");
            return;
        }

        string[] names = new string[count];
        for (int i = 0; i < count; i++)
        {
            names[i] = dict.m_Resources[i].m_ResName;
        }

        // 4. 找当前值的位置
        int currentIndex = System.Array.IndexOf(names, property.stringValue);
        if (currentIndex < 0) currentIndex = 0;

        // 5. 画下拉
        int selectedIndex = EditorGUI.Popup(position, label.text, currentIndex, names);

        // 6. 写回属性
        property.stringValue = names[selectedIndex];
    }

    //-----------------------------------
    // 按枚举加载对应的SO
    // 这里给你两种策略：
    //  A. 硬编码表
    //  B. 自动搜
    //-----------------------------------
    private GenericObjectDictionarySO LoadDictionaryByType(GenericPoolingManager.GenericType type)
    {
        // ---------- A. 硬编码路径版（推荐，最快） ----------
        // 你只要把这几个资源建出来就行：
        // Assets/ScriptableObjects/GenericObject_Bullet.asset
        // Assets/ScriptableObjects/GenericObject_Unit.asset
        // Assets/ScriptableObjects/GenericObject_Item.asset
        string fileName = string.Empty;
        switch (type)
        {
            case GenericPoolingManager.GenericType.Projectile:
                fileName = "GenericPooling_Projectile.asset";
                break;
            case GenericPoolingManager.GenericType.Unit:
                fileName = "GenericPooling_Unit.asset";
                break;
            case GenericPoolingManager.GenericType.Feedback:
                fileName = "GenericPooling_Feedkback.asset";
                break;
            case GenericPoolingManager.GenericType.Item:
                fileName = "GenericPooling_Item.asset";
                break;
        }

        string fullPath = c_BaseFolder + fileName;
        GenericObjectDictionarySO so =
            AssetDatabase.LoadAssetAtPath<GenericObjectDictionarySO>(fullPath);
        if (so != null)
            return so;

        // ---------- B. 自动搜名字版（兜底） ----------
        // 命名规则不一致也能找到：搜所有这个类型的SO，然后挑名字里带这个枚举的
        string[] guids = AssetDatabase.FindAssets("t:GenericObjectDictionarySO");
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            // 简单点：看路径里有没有这个枚举名字
            if (path.Contains(type.ToString()))
            {
                GenericObjectDictionarySO found =
                    AssetDatabase.LoadAssetAtPath<GenericObjectDictionarySO>(path);
                if (found != null)
                    return found;
            }
        }

        // 都没找到就返回空
        return null;
    }
}
