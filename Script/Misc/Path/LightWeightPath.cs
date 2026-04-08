using UnityEngine;
using System.Collections.Generic;
using System;

#if UNITY_EDITOR
using UnityEditor;
#endif

//----------------------------------------
//用于空投飞船的路径点类
//----------------------------------------
[System.Serializable]
public class AWPathNode
{
    public Vector3 m_Position;
    public Quaternion m_Rotation;

}

public class LightWeightPath : MonoBehaviour
{
    public List<AWPathNode> m_Nodes = new List<AWPathNode>();
    public bool m_IsLoop;
    public LayerMask m_SnapLayers;
    public bool m_ToggleRotate;
    public List<int> m_SelectedNodes = new List<int>();
    public Vector3 GetPos(int index)
    {
        return transform.TransformPoint(m_Nodes[index].m_Position);
    }
    public Quaternion GetRot(int index)
    {
        return m_Nodes[index].m_Rotation;
    }
#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (m_Nodes == null || m_Nodes.Count == 0) return;

        for (int i = 0; i < m_Nodes.Count; i++)
        {
            Vector3 worldPos = transform.TransformPoint(m_Nodes[i].m_Position);

            // **Dynamic cube size based on scene zoom**
            float cubeSize = 0.2f * HandleUtility.GetHandleSize(worldPos);

            // Highlight selected nodes
            Gizmos.color = m_SelectedNodes.Contains(i) ? Color.red : Color.yellow;
            Gizmos.DrawCube(worldPos, Vector3.one * cubeSize); // **Bigger Cube Gizmo**

            // Draw connecting lines
            if (i < m_Nodes.Count - 1)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(worldPos, transform.TransformPoint(m_Nodes[i + 1].m_Position));
            }
            else if (m_IsLoop && m_Nodes.Count > 1)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(worldPos, transform.TransformPoint(m_Nodes[0].m_Position));
            }
        }
    }
#endif
    public void AttachSelectedNodesToGround()
    {
        foreach (int index in m_SelectedNodes)
        {
            if (index < 0 || index >= m_Nodes.Count) continue;

            AWPathNode node = m_Nodes[index];
            Vector3 worldPosition = transform.TransformPoint(node.m_Position);
            Vector3 rayStartPos = new Vector3(worldPosition.x, worldPosition.y + 100.0f, worldPosition.z);

            if (Physics.Raycast(rayStartPos, Vector3.down, out RaycastHit hit, Mathf.Infinity, m_SnapLayers))
            {
                node.m_Position = transform.InverseTransformPoint(hit.point);
                if (m_ToggleRotate)
                {
                    Vector3 newUpDirection = hit.normal;
                    Vector3 currentForward = transform.forward;
                    node.m_Rotation = Quaternion.LookRotation(currentForward, newUpDirection);
                }
            }
        }
    }

    public Vector3 GetLastPos()
    {
        return transform.TransformPoint(m_Nodes[m_Nodes.Count - 1].m_Position);
    }
}
