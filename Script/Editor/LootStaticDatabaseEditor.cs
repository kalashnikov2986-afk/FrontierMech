#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GlobalLootDatabase))]
public class LootStaticDatabaseEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        //-----------------------------------
        // 添加 “Populate From Folder” 按钮
        //-----------------------------------
        GlobalLootDatabase db = (GlobalLootDatabase)target;

        EditorGUILayout.Space();
        if (GUILayout.Button("Populate From Folder"))
        {
            db.PopulateFromFolder();
        }

        // 你也可以顺手给一个只重建索引的按钮
        if (GUILayout.Button("Rebuild Index"))
        {
            db.BuildIndex();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
