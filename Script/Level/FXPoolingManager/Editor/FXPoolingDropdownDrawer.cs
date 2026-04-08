using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(FXPoolingDropdown))]
public class FXPoolingDropdownDrawer : PropertyDrawer
{
    //-----------------------------------
    // 缓存字典 SO 引用
    //-----------------------------------
    private ParticleEffectDictionarySOO m_EffectDictionary;

    //-----------------------------------
    // 指定路径（相对于项目根 Assets 下）
    //-----------------------------------
    private const string c_DictionaryAssetPath = "Assets/ScriptableObjects/ParticleEffectDictionarySOO.asset";

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        //-----------------------------------
        // 如果还没加载，则通过 AssetDatabase 加载
        //-----------------------------------
        if (m_EffectDictionary == null)
        {
            m_EffectDictionary = AssetDatabase.LoadAssetAtPath<ParticleEffectDictionarySOO>(c_DictionaryAssetPath);
            if (m_EffectDictionary == null)
            {
                EditorGUI.LabelField(position, label.text, $"Asset not found at path: {c_DictionaryAssetPath}");
                return;
            }
        }

        //-----------------------------------
        // 从字典中取得名字数组
        //-----------------------------------
        int count = m_EffectDictionary.m_Resources.Count;
        string[] effectNames = new string[count];
        for (int i = 0; i < count; i++)
        {
            effectNames[i] = m_EffectDictionary.m_Resources[i].m_ResName;
        }

        //-----------------------------------
        // 当前字符串值对应索引
        //-----------------------------------
        int currentIndex = System.Array.IndexOf(effectNames, property.stringValue);
        if (currentIndex < 0) currentIndex = 0;

        //-----------------------------------
        // 绘制下拉菜单
        //-----------------------------------
        int selectedIndex = EditorGUI.Popup(position, label.text, currentIndex, effectNames);

        //-----------------------------------
        // 将选中值回写
        //-----------------------------------
        property.stringValue = effectNames[selectedIndex];
    }
}
