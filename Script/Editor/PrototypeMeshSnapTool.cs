//-----------------------------------
// PrototypeMeshSnapTool
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class PrototypeMeshSnapTool
{
    //-----------------------------------
    // Config
    //-----------------------------------
    private const bool USE_BOUNDARY_EDGES_ONLY = true;

    // true = 允许 XYZ 全部移动
    // 你如果只想平面拼接，可把 Y 改成 false
    private const bool ALLOW_MOVE_X = true;
    private const bool ALLOW_MOVE_Y = true;
    private const bool ALLOW_MOVE_Z = true;

    //-----------------------------------
    // Data
    //-----------------------------------
    private struct EdgeKey : IEquatable<EdgeKey>
    {
        public int m_A;
        public int m_B;

        public EdgeKey(int a, int b)
        {
            if (a < b)
            {
                m_A = a;
                m_B = b;
            }
            else
            {
                m_A = b;
                m_B = a;
            }
        }

        public bool Equals(EdgeKey other)
        {
            return m_A == other.m_A && m_B == other.m_B;
        }

        public override bool Equals(object obj)
        {
            if (obj is EdgeKey other)
            {
                return Equals(other);
            }

            return false;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (m_A * 397) ^ m_B;
            }
        }
    }

    private struct Edge
    {
        public Vector3 m_P0;
        public Vector3 m_P1;

        public Edge(Vector3 p0, Vector3 p1)
        {
            m_P0 = p0;
            m_P1 = p1;
        }
    }

    private struct SnapResult
    {
        public Vector3 m_SourceVertexWorld;
        public Vector3 m_TargetPointWorld;
        public float m_SqrDistance;
    }

    //-----------------------------------
    // Menu
    //-----------------------------------
    [MenuItem("Tools/Prototype/Snap A Vertex To B Edge %#;")]
    private static void SnapSelected()
    {
        Transform[] selected = Selection.transforms;
        if (selected == null || selected.Length != 2)
        {
            Debug.LogWarning("请选择 2 个场景物体。最后点中的物体视为 B，另一个视为 A。");
            return;
        }

        Transform transformB = Selection.activeTransform;
        Transform transformA = selected[0] == transformB ? selected[1] : selected[0];

        MeshFilter meshFilterA = transformA.GetComponent<MeshFilter>();
        MeshFilter meshFilterB = transformB.GetComponent<MeshFilter>();

        if (meshFilterA == null || meshFilterA.sharedMesh == null)
        {
            Debug.LogWarning("物体 A 没有 MeshFilter/sharedMesh。");
            return;
        }

        if (meshFilterB == null || meshFilterB.sharedMesh == null)
        {
            Debug.LogWarning("物体 B 没有 MeshFilter/sharedMesh。");
            return;
        }

        SnapResult result;
        bool found = TryFindBestSnap(meshFilterA, meshFilterB, out result);
        if (!found)
        {
            Debug.LogWarning("没有找到可用的顶点/边组合。");
            return;
        }

        Vector3 delta = result.m_TargetPointWorld - result.m_SourceVertexWorld;
        delta = ApplyAxisMask(delta);

        Undo.RecordObject(transformA, "Snap A Vertex To B Edge");
        transformA.position += delta;
        PrefabUtility.RecordPrefabInstancePropertyModifications(transformA);

        Debug.Log(
            "Snap 完成\n" +
            "A = " + transformA.name + "\n" +
            "B = " + transformB.name + "\n" +
            "Move Delta = " + delta + "\n" +
            "Distance = " + Mathf.Sqrt(result.m_SqrDistance)
        );
    }

    [MenuItem("Tools/Prototype/Snap A Vertex To B Edge %#j", true)]
    private static bool ValidateSnapSelected()
    {
        Transform[] selected = Selection.transforms;
        return selected != null && selected.Length == 2 && Selection.activeTransform != null;
    }

    //-----------------------------------
    // Core
    //-----------------------------------
    private static bool TryFindBestSnap(MeshFilter meshFilterA, MeshFilter meshFilterB, out SnapResult result)
    {
        Mesh meshA = meshFilterA.sharedMesh;
        Mesh meshB = meshFilterB.sharedMesh;

        Vector3[] verticesA = meshA.vertices;
        List<Edge> edgesB = BuildEdgesWorld(meshFilterB, USE_BOUNDARY_EDGES_ONLY);

        result = new SnapResult
        {
            m_SourceVertexWorld = Vector3.zero,
            m_TargetPointWorld = Vector3.zero,
            m_SqrDistance = float.MaxValue
        };

        if (verticesA == null || verticesA.Length == 0 || edgesB.Count == 0)
        {
            return false;
        }

        Transform transformA = meshFilterA.transform;

        for (int i = 0; i < verticesA.Length; i++)
        {
            Vector3 vertexWorld = transformA.TransformPoint(verticesA[i]);

            for (int e = 0; e < edgesB.Count; e++)
            {
                Edge edge = edgesB[e];
                Vector3 closestPoint = ClosestPointOnSegment(vertexWorld, edge.m_P0, edge.m_P1);
                float sqrDistance = (vertexWorld - closestPoint).sqrMagnitude;

                if (sqrDistance < result.m_SqrDistance)
                {
                    result.m_SourceVertexWorld = vertexWorld;
                    result.m_TargetPointWorld = closestPoint;
                    result.m_SqrDistance = sqrDistance;
                }
            }
        }

        return result.m_SqrDistance < float.MaxValue;
    }

    //-----------------------------------
    // Build Edges
    //-----------------------------------
    private static List<Edge> BuildEdgesWorld(MeshFilter meshFilter, bool boundaryOnly)
    {
        Mesh mesh = meshFilter.sharedMesh;
        Transform transform = meshFilter.transform;

        Vector3[] vertices = mesh.vertices;
        Dictionary<EdgeKey, int> edgeUseCount = new Dictionary<EdgeKey, int>(256);

        int subMeshCount = mesh.subMeshCount;
        for (int sub = 0; sub < subMeshCount; sub++)
        {
            int[] triangles = mesh.GetTriangles(sub);
            int triangleCount = triangles.Length;

            for (int i = 0; i < triangleCount; i += 3)
            {
                int i0 = triangles[i];
                int i1 = triangles[i + 1];
                int i2 = triangles[i + 2];

                AddEdgeCount(edgeUseCount, new EdgeKey(i0, i1));
                AddEdgeCount(edgeUseCount, new EdgeKey(i1, i2));
                AddEdgeCount(edgeUseCount, new EdgeKey(i2, i0));
            }
        }

        List<Edge> edges = new List<Edge>(edgeUseCount.Count);

        foreach (KeyValuePair<EdgeKey, int> pair in edgeUseCount)
        {
            if (boundaryOnly && pair.Value != 1)
            {
                continue;
            }

            EdgeKey key = pair.Key;
            Vector3 p0 = transform.TransformPoint(vertices[key.m_A]);
            Vector3 p1 = transform.TransformPoint(vertices[key.m_B]);

            if ((p1 - p0).sqrMagnitude < 0.0000001f)
            {
                continue;
            }

            edges.Add(new Edge(p0, p1));
        }

        return edges;
    }

    private static void AddEdgeCount(Dictionary<EdgeKey, int> dict, EdgeKey key)
    {
        int count;
        if (dict.TryGetValue(key, out count))
        {
            dict[key] = count + 1;
        }
        else
        {
            dict.Add(key, 1);
        }
    }

    //-----------------------------------
    // Math
    //-----------------------------------
    private static Vector3 ClosestPointOnSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float abSqr = Vector3.Dot(ab, ab);

        if (abSqr < 0.0000001f)
        {
            return a;
        }

        float t = Vector3.Dot(point - a, ab) / abSqr;
        t = Mathf.Clamp01(t);
        return a + ab * t;
    }

    private static Vector3 ApplyAxisMask(Vector3 delta)
    {
        float x = ALLOW_MOVE_X ? delta.x : 0.0f;
        float y = ALLOW_MOVE_Y ? delta.y : 0.0f;
        float z = ALLOW_MOVE_Z ? delta.z : 0.0f;
        return new Vector3(x, y, z);
    }
}