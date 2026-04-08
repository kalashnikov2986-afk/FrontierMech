//-----------------------------------
// DataAssetUnitEditor
//-----------------------------------
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DataAssetUnit))]
[CanEditMultipleObjects]
public class DataAssetUnitEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // 画默认 Inspector
        this.serializedObject.Update();
        this.DrawDefaultInspector();
        this.serializedObject.ApplyModifiedProperties(); // 让 Inspector 的改动落回对象 :contentReference[oaicite:1]{index=1}

        EditorGUILayout.Space(8);

        if (GUILayout.Button("从 AIData 同步 ModelPrefab"))
        {
            this.SyncModelPrefabFromAIData();
        }
    }

    private void SyncModelPrefabFromAIData()
    {
        for (int i = 0; i < this.targets.Length; i++)
        {
            DataAssetUnit unit = this.targets[i] as DataAssetUnit;
            if (unit == null)
            {
                continue;
            }

            if (unit.m_AIData == null)
            {
                Debug.LogWarning("m_AIData 为空，无法同步 m_ModelPrefab。", unit);
                continue;
            }

            Undo.RecordObject(unit, "Sync ModelPrefab From AIData");
            unit.m_ModelPrefab = unit.m_AIData.m_UnitToSpawn;

            // ScriptableObject 用代码改值后，标脏才能确保保存到磁盘 :contentReference[oaicite:2]{index=2}
            EditorUtility.SetDirty(unit);
        }

        AssetDatabase.SaveAssets();
    }
}
#endif