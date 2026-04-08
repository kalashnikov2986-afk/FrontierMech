using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using UnityEditorInternal;

public class SnapToSurfaceEditor : EditorWindow
{
    public LayerMask snapLayers;  // Layers to snap to (e.g., Ground, Obstacle)
    public bool m_ToggleRotate;


    // =====================================================================
    // Fields
    // =====================================================================
    private float m_GridSize = 8f;
    private bool m_IgnoreY = true; // Default snap only on XZ plane
    private float m_ChunkSize = 1024;
    private float m_EdgeResolution = 64;
    private float m_EdgeHeight = 100;

    //-----------------------------------
    // SnapToSurface - 边界容错 epsilon
    //-----------------------------------
    private const float k_SnapEpsilon = 0.02f; // 2cm，足够躲开 Terrain 边界数值问题
    private const float k_RayUpOffset = 100.0f;
    private const float k_RayMaxDistance = 10000.0f;

    [MenuItem("Tools/Snap to Surface")]
    public static void ShowWindow()
    {
        GetWindow<SnapToSurfaceEditor>("Snap to Surface");
    }
    private void OnEnable()
    {
        if (snapLayers == 0)
        {
            snapLayers = LayerMask.GetMask("Ground");
        }
    }
    void OnGUI()
    {
        GUILayout.Label("Snap Selected Objects to Surface", EditorStyles.boldLabel);

        // Layer mask field for selecting snap layers
        snapLayers = LayerMaskField("Snap Layers", snapLayers);
        m_ToggleRotate = GUILayout.Toggle(m_ToggleRotate, "Rotate");
        if (GUILayout.Button("Snap to Surface"))
        {
            SnapSelectedObjectsToSurface(m_ToggleRotate);
        }



        GUILayout.Label("Snap Selected Objects to Grid", EditorStyles.boldLabel);

        m_GridSize = EditorGUILayout.FloatField(new GUIContent("Grid Size (m)"), Mathf.Max(0.0001f, m_GridSize));
        m_IgnoreY = EditorGUILayout.Toggle(new GUIContent("Ignore Y (XZ only)"), m_IgnoreY);

        m_ChunkSize = EditorGUILayout.FloatField(new GUIContent("ChunkSize"), m_ChunkSize);
        m_EdgeResolution = EditorGUILayout.FloatField(new GUIContent("EdgeResolution"), m_EdgeResolution);
        m_EdgeHeight = EditorGUILayout.FloatField(new GUIContent("EdgeHeight"), m_EdgeHeight);
        EditorGUILayout.Space();

        using (new EditorGUI.DisabledScope(Selection.transforms.Length == 0))
        {
            if (GUILayout.Button("Snap To Grid"))
            {
                SnapToGrid();
            }
        }
        using (new EditorGUI.DisabledScope(Selection.transforms.Length == 0))
        {
            if (GUILayout.Button("Snap To Edge"))
            {
                SnapToEdge();
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Select one or more objects in the Scene/Hierarchy, then click 'Snap Selection'.", MessageType.Info);
    }
    private LayerMask LayerMaskField(string label, LayerMask layerMask)
    {
        // Get layer names
        string[] layerNames = GetLayerNames();

        // Convert LayerMask to a bitmask for MaskField
        int mask = EditorGUILayout.MaskField(label, InternalEditorUtility.LayerMaskToConcatenatedLayersMask(layerMask), layerNames);

        // Convert the bitmask back to LayerMask and return
        return InternalEditorUtility.ConcatenatedLayersMaskToLayerMask(mask);
    }
    private string[] GetLayerNames()
    {
        // Get all layer names up to 32 layers
        string[] layerNames = new string[32];
        for (int i = 0; i < 32; i++)
        {
            layerNames[i] = LayerMask.LayerToName(i);
            if (string.IsNullOrEmpty(layerNames[i]))
            {
                layerNames[i] = $"Layer {i}";
            }
        }
        return layerNames;
    }
    void SnapSelectedObjectsToSurface(bool bRotate)
    {
        if (Selection.gameObjects.Length == 0)
        {
            Debug.LogWarning("Please select one or more objects to snap to the surface.");
            return;
        }

        // 8 方向 + 原点（原点先试，所以这里不放 0）
        Vector3[] xzOffsets = new Vector3[]
        {
        new Vector3( k_SnapEpsilon, 0f, 0f),
        new Vector3(-k_SnapEpsilon, 0f, 0f),
        new Vector3(0f, 0f,  k_SnapEpsilon),
        new Vector3(0f, 0f, -k_SnapEpsilon),
        new Vector3( k_SnapEpsilon, 0f,  k_SnapEpsilon),
        new Vector3(-k_SnapEpsilon, 0f,  k_SnapEpsilon),
        new Vector3( k_SnapEpsilon, 0f, -k_SnapEpsilon),
        new Vector3(-k_SnapEpsilon, 0f, -k_SnapEpsilon),
        };

        foreach (GameObject selectedObject in Selection.gameObjects)
        {
            if (selectedObject == null)
                continue;

            Transform t = selectedObject.transform;
            Vector3 objectPosition = t.position;

            RaycastHit hit;
            bool foundValidHit = false;

            // 1) 先原地射线
            Vector3 rayStartPos = new Vector3(objectPosition.x, objectPosition.y + k_RayUpOffset, objectPosition.z);
            if (TryGetValidSurfaceHit(t, rayStartPos, out hit))
            {
                foundValidHit = true;
            }
            else
            {
                // 2) 再用 epsilon 偏移点重试（专治 Terrain 边界线 miss）
                for (int i = 0; i < xzOffsets.Length; i++)
                {
                    Vector3 off = xzOffsets[i];
                    Vector3 rayStartPos2 = new Vector3(
                        objectPosition.x + off.x,
                        objectPosition.y + k_RayUpOffset,
                        objectPosition.z + off.z
                    );

                    if (TryGetValidSurfaceHit(t, rayStartPos2, out hit))
                    {
                        foundValidHit = true;
                        break;
                    }
                }
            }

            if (!foundValidHit)
            {
                Debug.LogWarning($"No valid surface found to snap {selectedObject.name}. Make sure the surface is not a parent and is in the correct layers.");
                continue;
            }

            // 记录 Undo
            Undo.RecordObject(t, "Snap To Surface");

            // 只改 Y（把 pivot 贴在命中点高度上）
            t.position = new Vector3(objectPosition.x, hit.point.y, objectPosition.z);

            if (bRotate)
            {
                Vector3 currentUp = t.up;
                Vector3 targetUp = hit.normal;

                Quaternion deltaRotation = Quaternion.FromToRotation(currentUp, targetUp);
                Quaternion newRotation = deltaRotation * t.rotation;
                t.rotation = newRotation;
            }

            Debug.Log($"Snapped {selectedObject.name} to {hit.collider.name} at {hit.point}");
        }
    }



    // =====================================================================
    // SnapToGrid
    // =====================================================================
    private void SnapToGrid()
    {
        var transforms = Selection.transforms;
        if (transforms == null || transforms.Length == 0) return;

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();

        foreach (var t in transforms)
        {
            if (t == null) continue;

            Undo.RecordObject(t, "Snap To Grid");

            Vector3 pos = t.position;
            pos.x = Mathf.Round(pos.x / m_GridSize) * m_GridSize;
            pos.z = Mathf.Round(pos.z / m_GridSize) * m_GridSize;

            if (!m_IgnoreY)
            {
                pos.y = Mathf.Round(pos.y / m_GridSize) * m_GridSize;
            }

            t.position = pos;
        }

        Undo.CollapseUndoOperations(undoGroup);
        SceneView.RepaintAll();

        Debug.Log($"Snapped {transforms.Length} object(s) to {m_GridSize} m grid" + (m_IgnoreY ? " (XZ only)" : " (XYZ)"));
    }

    // =====================================================================
    // SnapToEdge
    // =====================================================================
    private void SnapToEdge()
    {
        Transform[] transforms = Selection.transforms;
        if (transforms == null || transforms.Length == 0)
            return;

        if (m_ChunkSize <= 0.0f)
        {
            Debug.LogWarning("ChunkSize 必须大于 0 才能 SnapToEdge。");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();

        float half = m_ChunkSize * 0.5f;

        foreach (Transform t in transforms)
        {
            if (t == null)
                continue;

            Undo.RecordObject(t, "Snap To Edge");

            Vector3 pos = t.position;

            // 计算这个点所属 Chunk 的中心（X / Z 分开算）
            float centerX = GetChunkCenterCoordinate(pos.x);
            float centerZ = GetChunkCenterCoordinate(pos.z);

            // 当前 Chunk 的四条边界
            float minX = centerX - half;
            float maxX = centerX + half;
            float minZ = centerZ - half;
            float maxZ = centerZ + half;

            // 左边：x = minX
            Vector3 candLeft = pos;
            candLeft.x = minX + k_SnapEpsilon;
            candLeft.z = Mathf.Clamp(pos.z, minZ, maxZ);

            // 右边：x = maxX
            Vector3 candRight = pos;
            candRight.x = maxX - k_SnapEpsilon;
            candRight.z = Mathf.Clamp(pos.z, minZ, maxZ);

            // 下边：z = minZ
            Vector3 candBottom = pos;
            candBottom.z = minZ + k_SnapEpsilon;
            candBottom.x = Mathf.Clamp(pos.x, minX, maxX);

            // 上边：z = maxZ
            Vector3 candTop = pos;
            candTop.z = maxZ - k_SnapEpsilon;
            candTop.x = Mathf.Clamp(pos.x, minX, maxX);

            float dLeft = (candLeft - pos).sqrMagnitude;
            float dRight = (candRight - pos).sqrMagnitude;
            float dBottom = (candBottom - pos).sqrMagnitude;
            float dTop = (candTop - pos).sqrMagnitude;

            // 选最近的一个投影点
            Vector3 best = candLeft;
            float bestDist = dLeft;
            int bestEdge = 0; // 0 左, 1 右, 2 下, 3 上

            if (dRight < bestDist)
            {
                best = candRight;
                bestDist = dRight;
                bestEdge = 1;
            }
            if (dBottom < bestDist)
            {
                best = candBottom;
                bestDist = dBottom;
                bestEdge = 2;
            }
            if (dTop < bestDist)
            {
                best = candTop;
                bestDist = dTop;
                bestEdge = 3;
            }

            // 沿着边方向做 32 间隔对齐（或你设定的分辨率）
            switch (bestEdge)
            {
                // 左 / 右：x 已经在边上，沿 Z 方向对齐
                case 0:
                case 1:
                    best.z = SnapAlongEdgeInChunk(best.z, centerZ);
                    break;

                // 下 / 上：z 已经在边上，沿 X 方向对齐
                case 2:
                case 3:
                    best.x = SnapAlongEdgeInChunk(best.x, centerX);
                    break;
            }

            // Y 是否也 snap，可以复用 Grid 的逻辑
            if (!m_IgnoreY)
            {
                best.y = m_EdgeHeight;
            }

            t.position = best;
        }

        Undo.CollapseUndoOperations(undoGroup);
        SceneView.RepaintAll();

        Debug.Log(
            $"Snapped {transforms.Length} object(s) to nearest chunk edge " +
            $"(chunkSize = {m_ChunkSize}, edgeResolution = {m_EdgeResolution})"
        );
    }

    //-----------------------------------
    // Chunk 辅助：算出当前坐标所在 Chunk 的中心
    //-----------------------------------
    private float GetChunkCenterCoordinate(float coord)
    {
        if (m_ChunkSize <= 0.0f)
        {
            return 0.0f;
        }

        float half = m_ChunkSize * 0.5f;

        // 让 [-half, half) 作为 index = 0 的 chunk
        float index = Mathf.Floor((coord + half) / m_ChunkSize);
        return index * m_ChunkSize;
    }

    //-----------------------------------
    // 沿着某条边方向，按 m_EdgeResolution 在当前 Chunk 内对齐
    //-----------------------------------
    private float SnapAlongEdgeInChunk(float coord, float chunkCenter)
    {
        if (m_EdgeResolution <= 0.0f || m_ChunkSize <= 0.0f)
        {
            return coord;
        }

        float half = m_ChunkSize * 0.5f;

        // 转成以 Chunk 中心为原点的局部坐标
        float local = coord - chunkCenter;

        // 限制在 [-half, half]
        local = Mathf.Clamp(local, -half, half);

        // 按分辨率对齐
        local = Mathf.Round(local / m_EdgeResolution) * m_EdgeResolution;

        // 再次保险限定一下范围
        local = Mathf.Clamp(local, -half, half);

        // 转回世界坐标
        return chunkCenter + local;
    }

    private bool TryGetValidSurfaceHit(Transform self, Vector3 rayStartPos, out RaycastHit outHit)
    {
        outHit = default;

        RaycastHit[] hits = Physics.RaycastAll(
            rayStartPos,
            Vector3.down,
            k_RayMaxDistance,
            snapLayers,
            QueryTriggerInteraction.Ignore
        );

        if (hits == null || hits.Length == 0)
            return false;

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];

            // 排除自己/父节点
            Transform current = hit.transform;
            bool bIgnore = false;
            while (current != null)
            {
                if (self == current)
                {
                    bIgnore = true;
                    break;
                }
                current = current.parent;
            }
            if (bIgnore)
                continue;

            outHit = hit;
            return true;
        }

        return false;
    }
}
