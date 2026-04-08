using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GenericObjectDictionarySO))]
public class GenericObjectDictionarySOEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // 绘制默认 Inspector 字段
        DrawDefaultInspector();

        //-----------------------------------
        // 添加 “刷新列表” 按钮
        //-----------------------------------
        GenericObjectDictionarySO dict = (GenericObjectDictionarySO)target;
        EditorGUILayout.Space();
        if (GUILayout.Button("Populate From Folder"))
        {
            dict.PopulateFromFolder();
        }
    }
}
