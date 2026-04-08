#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

//-----------------------------------
// LootDataStaticEditor
// - 按钮：把 m_Guid / m_DisplayName / m_Description 统一改为 m_Icon.name
// - 然后“尝试”把 .asset 文件名也改为同名（失败也不影响字段赋值）
//-----------------------------------
[CustomEditor(typeof(DataAssetLoot))]
[CanEditMultipleObjects]
public class LootDataStaticEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(8f);

        GUI.enabled = !Application.isPlaying;

        if (GUILayout.Button("Apply Icon Name To Guid/DisplayName/Description (+Try Rename Asset)"))
        {
            ApplyIconNameToFieldsAndTryRename();
        }

        GUI.enabled = true;
    }

    //-----------------------------------
    // ApplyIconNameToFieldsAndTryRename
    //-----------------------------------
    private void ApplyIconNameToFieldsAndTryRename()
    {
        UnityEngine.Object[] selection = targets;
        if (selection == null || selection.Length <= 0)
        {
            return;
        }

        int changedFieldsCount = 0;
        int renamedAssetCount = 0;

        for (int i = 0; i < selection.Length; i++)
        {
            DataAssetLoot data = selection[i] as DataAssetLoot;
            if (data == null)
            {
                continue;
            }

            Sprite icon = data.GetIcon();
            if (icon == null)
            {
                Debug.LogWarning("[LootDataStaticEditor] Icon is null, skip: " + data.name, data);
                continue;
            }

            string desiredName = SanitizeFileName(icon.name);
            if (string.IsNullOrEmpty(desiredName))
            {
                Debug.LogWarning("[LootDataStaticEditor] Icon name is empty after sanitize, skip: " + data.name, data);
                continue;
            }

            string assetPath = AssetDatabase.GetAssetPath(data);
            if (string.IsNullOrEmpty(assetPath))
            {
                Debug.LogWarning("[LootDataStaticEditor] Asset path is empty, skip: " + data.name, data);
                continue;
            }

            //-----------------------------------
            // 1) 先改字段：无论之后 RenameAsset 成功/失败/不需要，都要执行
            //-----------------------------------
            Undo.RecordObject(data, "Apply Icon Name To LootDataStatic Fields"); // Undo 支持 :contentReference[oaicite:1]{index=1}

            SerializedObject so = new SerializedObject(data);
            so.Update(); // 修改前 Update，修改后 ApplyModifiedProperties :contentReference[oaicite:2]{index=2}

            bool changedThisAsset = false;

            SerializedProperty guidProp = so.FindProperty("m_Guid");
            SerializedProperty displayNameProp = so.FindProperty("m_DisplayName");
            SerializedProperty descProp = so.FindProperty("m_Description");

            // FindProperty 可拿到 [SerializeField] private 字段 :contentReference[oaicite:3]{index=3}
            if (guidProp != null && guidProp.stringValue != desiredName)
            {
                guidProp.stringValue = desiredName;
                changedThisAsset = true;
            }

            if (displayNameProp != null && displayNameProp.stringValue != desiredName)
            {
                displayNameProp.stringValue = desiredName;
                changedThisAsset = true;
            }

            if (descProp != null && descProp.stringValue != desiredName)
            {
                descProp.stringValue = desiredName;
                changedThisAsset = true;
            }

            if (changedThisAsset)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(data); // 标记资产需要保存 :contentReference[oaicite:4]{index=4}
                changedFieldsCount++;
            }

            //-----------------------------------
            // 2) 再“尝试”改 .asset 文件名
            //    - 如果已经同名：不做 Rename，但上面的字段依旧会改/会保存
            //    - 如果重名导致失败：记录错误，但不要影响字段赋值结果
            //-----------------------------------
            string oldFileName = Path.GetFileNameWithoutExtension(assetPath);

            if (!string.Equals(oldFileName, desiredName, StringComparison.Ordinal))
            {
                string error = AssetDatabase.RenameAsset(assetPath, desiredName);
                // 成功返回空串；失败返回错误信息 :contentReference[oaicite:5]{index=5}
                if (!string.IsNullOrEmpty(error))
                {
                    Debug.LogWarning("[LootDataStaticEditor] RenameAsset failed (fields already applied): "
                                     + assetPath + " -> " + desiredName + " | " + error, data);
                }
                else
                {
                    // Rename 成功后，顺手同步对象名（通常会自动同步，这里再保险）
                    data.name = desiredName;
                    EditorUtility.SetDirty(data);

                    renamedAssetCount++;
                }
            }
        }

        //-----------------------------------
        // 3) 保存策略：只要字段改过就 SaveAssets；只有真正重命名过才 Refresh
        //-----------------------------------
        if (changedFieldsCount > 0 || renamedAssetCount > 0)
        {
            AssetDatabase.SaveAssets();
        }

        if (renamedAssetCount > 0)
        {
            AssetDatabase.Refresh();
        }

        Debug.Log("[LootDataStaticEditor] Fields changed: " + changedFieldsCount + ", Assets renamed: " + renamedAssetCount);
    }

    //-----------------------------------
    // SanitizeFileName
    //-----------------------------------
    private string SanitizeFileName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return string.Empty;
        }

        char[] invalidChars = Path.GetInvalidFileNameChars();
        for (int i = 0; i < invalidChars.Length; i++)
        {
            name = name.Replace(invalidChars[i].ToString(), "_");
        }

        return name.Trim();
    }
}
#endif
