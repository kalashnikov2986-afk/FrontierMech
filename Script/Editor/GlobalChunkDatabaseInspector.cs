#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;    // EditorSceneManager
using UnityEngine.SceneManagement;    // Scene

[CustomEditor(typeof(GlobalChunkDatabase))]
public class GlobalChunkDatabaseInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space(8);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("从 Scene 读取入口/出口 (Bake)"))
            {
                GlobalChunkDatabase db = (GlobalChunkDatabase)target;
                if (db == null || db.chunks == null)
                {
                    return;
                }

                Undo.RecordObject(db, "Bake Entrances/Exits From Scenes");
                int updated = 0;
                int skipped = 0;

                foreach (ChunkAssetInfo info in db.chunks)
                {
                    if (info == null ||
                        info.m_SceneAsset == null)
                    {
                        skipped++;
                        continue;
                    }

                    // 通过 AssetReference 的 GUID 在 Editor 下直接拿到 Scene 路径
                    string path = AssetDatabase.GetAssetPath(info.m_SceneAsset);
                    if (string.IsNullOrEmpty(path))
                    {
                        Debug.LogWarning("找不到 Scene 资源路径: GUID = " + info.m_SceneAsset);
                        skipped++;
                        continue;
                    }

                    // 把 path 作为默认 key（与 Addressables 的 Key 对齐：用路径作为地址）
                    info.m_ScenePath = path;

                    // 打开 Scene（Additive，编辑器用）
                    Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    if (!scene.IsValid())
                    {
                        Debug.LogWarning("Scene 无效: " + path);
                        skipped++;
                        continue;
                    }

                    try
                    {
                        MapChunk mapChunk = FindMapChunkInScene(scene);
                        if (mapChunk == null)
                        {
                            Debug.LogWarning("Scene 未找到 MapChunk 组件: " + path);
                            skipped++;
                        }
                        else
                        {
                            BakeFromChunk(info, mapChunk);
                            updated++;
                        }
                    }
                    finally
                    {
                        // 烘焙完成后关闭该 Scene，避免污染当前编辑环境
                        EditorSceneManager.CloseScene(scene, true);
                    }
                }

                EditorUtility.SetDirty(db);
                AssetDatabase.SaveAssets();
                Debug.Log($"[ChunkAssetData] Scene 烘焙完成：更新 {updated}，跳过 {skipped}。");
            }
        }
    }

    //-----------------------------------
    // 在指定 Scene 中找到第一个 MapChunk（含子物体）
    //-----------------------------------
    private static MapChunk FindMapChunkInScene(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject root = roots[i];
            if (root == null)
            {
                continue;
            }

            MapChunk mapChunk = root.GetComponentInChildren<MapChunk>(true);
            if (mapChunk != null)
            {
                return mapChunk;
            }
        }

        return null;
    }

    private static void BakeFromChunk(ChunkAssetInfo info, MapChunk mapChunk)
    {
        BakeChunkFromChunk(info, mapChunk);
        BakePointsFromChunk(info, mapChunk);
    }

    //-----------------------------------
    // 从 MapChunk 烘焙入口 / 出口数量
    //-----------------------------------
    private static void BakeChunkFromChunk(ChunkAssetInfo info, MapChunk mapChunk)
    {
        info.m_EntranceDir = mapChunk.m_Entrance.m_Direction;
        info.m_ExitDir = mapChunk.m_Exit.m_Direction;
        info.m_SplineLength = mapChunk.m_Spline != null ? mapChunk.m_SplineLength : 0f;
    }
    //-----------------------------------
    // 烘焙占位点 / Marker 数据
    //-----------------------------------
    private static void BakePointsFromChunk(ChunkAssetInfo info, MapChunk mapChunk)
    {
        if (info == null || mapChunk == null)
        {
            Debug.LogError("[ChunkAssetDataInspector] BakePointsFromChunk 参数为空。");
            return;
        }

        ChunkPointMarker[] markers = mapChunk.m_TaskTriggerNode.GetComponentsInChildren<ChunkPointMarker>(true);

        List<ChunkPointData> baked = new List<ChunkPointData>();
        Transform chunkRoot = mapChunk.transform;

        for (int i = 0; i < markers.Length; i++)
        {
            ChunkPointMarker m = markers[i];
            if (!m) continue;
            ChunkPointData pd = m.m_ChunkPointData;
            // 使用相对于 MapChunk 根节点的本地坐标 / 旋转，便于运行时平移对齐
            pd.m_Pos = chunkRoot.InverseTransformPoint(m.transform.position);
            pd.m_Rot = Quaternion.Inverse(chunkRoot.rotation) * m.transform.rotation;
            pd.m_LinkPoses = new List<Vector3>();
            pd.m_LinkRots = new List<Quaternion>();
            for (int j = 0; j < m.m_MarkerLinks.Count; ++j)
            {
                Transform linkTf = m.m_MarkerLinks[j].gameObject.transform;
                pd.m_LinkPoses.Add(chunkRoot.InverseTransformPoint(linkTf.position));
                pd.m_LinkRots.Add(Quaternion.Inverse(chunkRoot.rotation) * linkTf.rotation);
            }
            baked.Add(pd);
        }

        info.m_PointCandidates = baked;

        // 入口 / 出口的代表点（同样用本地坐标更安全）
        if (mapChunk.m_Entrance.m_Point != null)
        {
            info.m_EntranceDir = mapChunk.m_Entrance.m_Direction;
            info.m_EntrancePt = chunkRoot.InverseTransformPoint(mapChunk.m_Entrance.m_Point.position);
        }

        if (mapChunk.m_Exit.m_Point != null)
        {
            info.m_ExitDir = mapChunk.m_Exit.m_Direction;
            info.m_ExitPt = chunkRoot.InverseTransformPoint(mapChunk.m_Exit.m_Point.position);
        }

        Debug.Log($"[ChunkAssetDataInspector] {info.m_ScenePath} 占位点烘焙完成：{baked.Count} 个。");
    }
}
#endif
