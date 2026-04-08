//-----------------------------------
// Editor: 清理材质中残留未用属性
//-----------------------------------
using UnityEditor;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public static class MaterialCleanupTool
{
    [MenuItem("Tools/Material Cleanup/Remove Unused Properties")]
    public static void RemoveUnusedProperties()
    {
        string[] matGUIDs = AssetDatabase.FindAssets("t:Material");
        int cleanedCount = 0;

        foreach (string guid in matGUIDs)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;

            Shader shader = mat.shader;
            if (shader == null) continue;

            // 获取 shader 所有属性名
            int propCount = ShaderUtil.GetPropertyCount(shader);
            HashSet<string> validNames = new HashSet<string>();
            for (int i = 0; i < propCount; i++)
            {
                validNames.Add(ShaderUtil.GetPropertyName(shader, i));
            }

            // 以 SerializedObject 形式处理 .mat
            SerializedObject so = new SerializedObject(mat);
            SerializedProperty sp = so.FindProperty("m_SavedProperties");
            if (sp != null)
            {
                // texture props
                SerializedProperty tex = sp.FindPropertyRelative("m_TexEnvs");
                for (int i = tex.arraySize - 1; i >= 0; i--)
                {
                    SerializedProperty elem = tex.GetArrayElementAtIndex(i);
                    string pname = elem.FindPropertyRelative("first").stringValue;
                    if (!validNames.Contains(pname))
                    {
                        tex.DeleteArrayElementAtIndex(i);
                        cleanedCount++;
                    }
                }
                // colour props
                SerializedProperty cols = sp.FindPropertyRelative("m_Colours");
                for (int i = cols.arraySize - 1; i >= 0; i--)
                {
                    SerializedProperty elem = cols.GetArrayElementAtIndex(i);
                    string pname = elem.FindPropertyRelative("first").stringValue;
                    if (!validNames.Contains(pname))
                    {
                        cols.DeleteArrayElementAtIndex(i);
                        cleanedCount++;
                    }
                }
                // float/Vector props
                SerializedProperty floats = sp.FindPropertyRelative("m_Floats");
                for (int i = floats.arraySize - 1; i >= 0; i--)
                {
                    SerializedProperty elem = floats.GetArrayElementAtIndex(i);
                    string pname = elem.FindPropertyRelative("first").stringValue;
                    if (!validNames.Contains(pname))
                    {
                        floats.DeleteArrayElementAtIndex(i);
                        cleanedCount++;
                    }
                }

                if (cleanedCount > 0)
                {
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(mat);
                }
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Material cleanup done. Removed {cleanedCount} unused properties.");
    }
}
