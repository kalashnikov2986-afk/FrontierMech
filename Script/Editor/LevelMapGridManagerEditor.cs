
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(LevelMapGridManager))]
public class LevelMapGridManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        LevelMapGridManager mapGridManager = (LevelMapGridManager)target;
        if (GUILayout.Button("Pre-build Grid Data"))
        {
            mapGridManager.GenerateGridData();
        }
    }
}
#endif
