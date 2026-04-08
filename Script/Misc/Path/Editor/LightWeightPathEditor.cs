using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

[CustomEditor(typeof(LightWeightPath))]
public class LightWeightPathEditor : Editor
{
    private LightWeightPath m_Path;
    private SerializedProperty m_NodesProperty;
    private SerializedProperty m_SelectedNodesProperty;

    private void OnEnable()
    {
        m_Path = (LightWeightPath)target;
        m_NodesProperty = serializedObject.FindProperty("m_Nodes");
        m_SelectedNodesProperty = serializedObject.FindProperty("m_SelectedNodes");
    }

    private void OnSceneGUI()
    {
        if (m_Path.m_Nodes == null) return;

        for (int i = 0; i < m_Path.m_Nodes.Count; i++)
        {
            AWPathNode node = m_Path.m_Nodes[i];
            Vector3 worldPos = m_Path.transform.TransformPoint(node.m_Position);
            
            // **Dynamic cube size based on scene zoom**
            float cubeSize = 0.2f * HandleUtility.GetHandleSize(worldPos);

            // Draw Handles for node position movement
            EditorGUI.BeginChangeCheck();
            Vector3 newPosition = Handles.PositionHandle(worldPos, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(m_Path, "Move Path Node");
                node.m_Position = m_Path.transform.InverseTransformPoint(newPosition);
                EditorUtility.SetDirty(m_Path);
            }

            // Draw Larger Cube Handles for Selection
            Handles.color = m_Path.m_SelectedNodes.Contains(i) ? Color.red : Color.yellow;
            if (Handles.Button(worldPos, Quaternion.identity, cubeSize * 0.8f, cubeSize * 0.8f, Handles.CubeHandleCap))
            {
                if (!m_Path.m_SelectedNodes.Contains(i))
                    m_Path.m_SelectedNodes.Add(i);
                else
                    m_Path.m_SelectedNodes.Remove(i);

                EditorUtility.SetDirty(m_Path);
            }
        }
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Draw default inspector properties
        EditorGUILayout.PropertyField(m_NodesProperty, true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("m_IsLoop"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("m_SnapLayers"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("m_ToggleRotate"));

        GUILayout.Space(10);
        GUILayout.Label("Select Nodes to Modify:", EditorStyles.boldLabel);

        // Show selection list
        for (int i = 0; i < m_Path.m_Nodes.Count; i++)
        {
            bool isSelected = m_Path.m_SelectedNodes.Contains(i);
            bool newSelection = EditorGUILayout.ToggleLeft($"Node {i}", isSelected);

            if (newSelection && !isSelected)
                m_Path.m_SelectedNodes.Add(i);
            else if (!newSelection && isSelected)
                m_Path.m_SelectedNodes.Remove(i);
        }

        GUILayout.Space(10);

        // Snap selected nodes to ground
        if (GUILayout.Button("Attach Selected Nodes to Ground"))
        {
            Undo.RecordObject(m_Path, "Snap Nodes to Surface");
            m_Path.AttachSelectedNodesToGround();
            EditorUtility.SetDirty(m_Path);
        }

        // Remove selected nodes
        if (GUILayout.Button("Remove Selected Nodes"))
        {
            Undo.RecordObject(m_Path, "Remove Nodes");
            m_Path.m_SelectedNodes.Sort((a, b) => b.CompareTo(a)); // Remove in reverse order to avoid index shift
            foreach (int index in m_Path.m_SelectedNodes)
            {
                if (index >= 0 && index < m_Path.m_Nodes.Count)
                    m_Path.m_Nodes.RemoveAt(index);
            }
            m_Path.m_SelectedNodes.Clear();
            EditorUtility.SetDirty(m_Path);
        }

        if (GUILayout.Button("Clear All Nodes"))
        {
            Undo.RecordObject(m_Path, "Clear Path");
            m_Path.m_Nodes.Clear();
            m_Path.m_SelectedNodes.Clear();
            EditorUtility.SetDirty(m_Path);
        }

        serializedObject.ApplyModifiedProperties();
    }
}
