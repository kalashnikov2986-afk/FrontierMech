using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ParticleEffectDictionarySOO))]
public class ParticleEffectDictionarySOOEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // 绘制默认字段
        DrawDefaultInspector();

        //-----------------------------------
        // 添加按钮：Populate From Folder
        //-----------------------------------
        ParticleEffectDictionarySOO dict = (ParticleEffectDictionarySOO)target;

        EditorGUILayout.Space();
        if (GUILayout.Button("Populate From Folder"))
        {
            dict.PopulateFromFolder();
        }
    }
}
