#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.UI;
using UnityEngine;

[CustomEditor(typeof(HDRImage)), CanEditMultipleObjects]
public class HDRImageEditor : ImageEditor
{
    SerializedProperty m_HDRColor;
    SerializedProperty m_HDREmission;
    SerializedProperty m_WriteToColor;
    SerializedProperty m_WriteToEmission;

    protected override void OnEnable()
    {
        base.OnEnable();
        m_HDRColor        = serializedObject.FindProperty("m_HDRColor");
        m_HDREmission     = serializedObject.FindProperty("m_HDREmission");
        m_WriteToColor    = serializedObject.FindProperty("m_WriteToColor");
        m_WriteToEmission = serializedObject.FindProperty("m_WriteToEmission");
    }

    public override void OnInspectorGUI()
    {
        // 先画 Image 原本的 Inspector
        base.OnInspectorGUI();

        // 然后画我们新增的 HDR 字段
        serializedObject.Update();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("HDR Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(m_WriteToColor,    new GUIContent("Write To _Color"));
        EditorGUILayout.PropertyField(m_WriteToEmission, new GUIContent("Write To _EmissionColor"));
        EditorGUILayout.PropertyField(m_HDRColor,        new GUIContent("HDR Color"));
        EditorGUILayout.PropertyField(m_HDREmission,     new GUIContent("HDR Emission"));

        serializedObject.ApplyModifiedProperties();
    }
}
#endif
