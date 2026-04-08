#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.AI;

//-----------------------------------
// CoverSpotEdgeNearObstacleBakerWindow_Multi (EdgeFilter = WallNormal-based)
// - 基础：NavMesh 边缘(count==1)采样点 + 附近能探测到 Obstacle => 候选 CoverSpot
// - 过滤：用 RaycastHit.normal 得到“墙面水平法线 wallN”
//        左右沿墙切线偏移后，再朝墙方向 Raycast：
//        1) 不命中 => 绕过墙角
//        2) 命中但命中法线与原墙法线差很多 => 说明换面(拐角) => 也算绕过
// - 球顶/箱顶：wallN≈0（命中上表面）=> 直接淘汰
// - Offset 侧移过程中不允许穿过任何 ObstacleMask（SphereCastAll）
// - ✅ 新增：CoverPos / PeekPos 都要“远离 NavMesh 边缘 keepAway”（默认 0.5m）
// - ✅ 新增：左右探身方向允许在一定角度范围内微调，确保探身站位落在 NavMesh 且 keepAway
//-----------------------------------
public class CoverSpotEdgeNearObstacleBakerWindow_Multi : EditorWindow
{
    [Header("Target")]
    [SerializeField] private Transform m_Parent;
    [SerializeField] private string m_RootName = "AutoCoverSpots_Simple";

    [Header("Sampling")]
    [SerializeField] private float m_Spacing = 3.0f;
    [SerializeField] private float m_NavSampleMaxDistance = 2.0f;
    [SerializeField] private float m_MergeDistance = 5.0f;

    [Header("NavMesh Edge Inset")]
    [Tooltip("CoverPos / PeekPos 距离 NavMesh 边缘至少多少米（建议 0.3~0.8）")]
    [SerializeField] private float m_KeepAwayFromNavEdge = 0.5f;

    [Tooltip("左右探身方向允许摆角范围（度），用于把探身站位“摆回”可走区域")]
    [SerializeField] private float m_ShiftAngleAdjustMax = 25.0f;

    [Header("Obstacle Detect (Robust)")]
    [SerializeField] private LayerMask m_ObstacleMask;
    [SerializeField] private float m_ObstacleReachRadius = 6.0f;
    [SerializeField] private float m_ObstacleReachHalfHeight = 30.0f;
    [SerializeField] private bool m_IgnoreTrigger = true;

    [Header("Edge Filter (Peek)")]
    [SerializeField] private bool m_EnableEdgeFilter = true;
    [SerializeField] private float m_EyeHeight = 1.2f;
    [SerializeField] private float m_WallProbeLength = 8.0f;
    [SerializeField] private float m_ForwardRayLength = 8.0f;

    [Tooltip("左右偏移距离范围")]
    [SerializeField] private float m_ShiftMin = 4.0f;
    [SerializeField] private float m_ShiftMax = 6.0f;
    [SerializeField] private float m_ShiftStep = 1.0f;

    [Tooltip("偏移点再投到 NavMesh 的半径")]
    [SerializeField] private float m_ShiftNavSampleMaxDistance = 2.0f;

    [Tooltip("命中法线与原墙法线夹角大于该值，视为换面(绕过拐角)")]
    [SerializeField] private float m_CornerAngleDegrees = 70.0f;

    [Header("Walkable Test Points (Required)")]
    [SerializeField] private List<Transform> m_WalkableTestPts = new List<Transform>();

    // ✅ 计数器
    private int m_Fail_NotReachable;
    private bool m_LoggedMissingWalkablePts;

    //-----------------------------------
    // ✅ 基于“探身位置”的可射击角度区间估计
    //-----------------------------------
    [SerializeField] private float m_PeekArc_MinClearDistance = 20.0f;
    [SerializeField] private float m_PeekArc_StepDegrees = 3.0f;
    private const float k_PeekArc_OriginForwardEpsilon = 0.08f;

    //-----------------------------------
    // ✅ Offset 路径不穿过 Obstacle
    //-----------------------------------
    [Header("Shift Cross Obstacle Filter")]
    [SerializeField] private bool m_BlockShiftCrossObstacle = true;

    [Tooltip("用 SphereCast 的半径来判断侧移路径是否穿过障碍（建议 0.15~0.35）")]
    [SerializeField] private float m_ShiftPathRadius = 0.25f;

    [Tooltip("起点贴墙时会产生 distance≈0 的命中；同一 obstacle 在该距离内命中将被忽略")]
    [SerializeField] private float m_ShiftPathStartIgnoreDistance = 0.20f;

    [SerializeField] private bool m_EnablePeek = true;

    [Header("CoverSpot Defaults")]
    [SerializeField] private float m_DefaultSpotAngle = 120f;
    [SerializeField] private float m_DefaultCenterAngle = 0f;
    [SerializeField] private float m_DefaultStaticValue = 1.0f;

    [Tooltip("探身时，从侧移站位再往 faceDir 方向“探出”多少米（不额外新增参数，沿用你已有的概念）")]
    [SerializeField] private float m_DefaultAttackPeek = 1.0f;

    [Header("Output")]
    [SerializeField] private bool m_RegisterUndo = true;

    [Header("Debug")]
    [SerializeField] private bool m_DebugDraw = true;
    [SerializeField] private float m_DebugDuration = 2.0f;
    [SerializeField] private int m_DebugMaxLogs = 30;
    private int m_DebugLogCount;

    // Counters
    private int m_Fail_NoObstacle;
    private int m_Fail_NoWallHit;
    private int m_Fail_TopSurface;
    private int m_Fail_NoSideOption;
    private int m_Fail_ShiftCrossObstacle;

    [MenuItem("Tools/CoverSpot/Bake Edge CoverSpots (WallNormal EdgeFilter)...")]
    private static void Open()
    {
        CoverSpotEdgeNearObstacleBakerWindow_Multi w = GetWindow<CoverSpotEdgeNearObstacleBakerWindow_Multi>();
        w.titleContent = new GUIContent("CoverSpot Baker (WallNormal)");
        w.minSize = new Vector2(560, 560);
        w.Show();
    }

    private void OnEnable()
    {
        AutoAssignDefaults();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Bake CoverSpots - NavMesh Edge Near Obstacle (WallNormal EdgeFilter)", EditorStyles.boldLabel);

        m_Parent = (Transform)EditorGUILayout.ObjectField("Parent", m_Parent, typeof(Transform), true);
        m_RootName = EditorGUILayout.TextField("Root Name", m_RootName);

        EditorGUILayout.Space();
        m_Spacing = EditorGUILayout.FloatField("Spacing", m_Spacing);
        m_NavSampleMaxDistance = EditorGUILayout.FloatField("Nav Sample Max Dist", m_NavSampleMaxDistance);
        m_MergeDistance = EditorGUILayout.FloatField("Merge Distance (Global)", m_MergeDistance);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("NavMesh Edge Inset", EditorStyles.boldLabel);
        using (new EditorGUI.IndentLevelScope())
        {
            m_KeepAwayFromNavEdge = EditorGUILayout.FloatField("Keep Away From Edge", m_KeepAwayFromNavEdge);
            m_ShiftAngleAdjustMax = EditorGUILayout.FloatField("Shift Angle Adjust Max", m_ShiftAngleAdjustMax);
        }

        EditorGUILayout.Space();
        m_ObstacleMask = LayerMaskField("Obstacle Mask", m_ObstacleMask);
        m_ObstacleReachRadius = EditorGUILayout.FloatField("Obstacle Reach Radius", m_ObstacleReachRadius);
        m_ObstacleReachHalfHeight = EditorGUILayout.FloatField("Obstacle Reach Half Height", m_ObstacleReachHalfHeight);
        m_IgnoreTrigger = EditorGUILayout.Toggle("Ignore Trigger", m_IgnoreTrigger);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Walkable Test Points (Required)", EditorStyles.boldLabel);
        DrawTransformList(ref m_WalkableTestPts);

        EditorGUILayout.Space();
        m_EnableEdgeFilter = EditorGUILayout.Toggle("Enable Edge Filter", m_EnableEdgeFilter);
        using (new EditorGUI.IndentLevelScope())
        {
            m_EyeHeight = EditorGUILayout.FloatField("Eye Height", m_EyeHeight);
            m_WallProbeLength = EditorGUILayout.FloatField("Wall Probe Length", m_WallProbeLength);
            m_ForwardRayLength = EditorGUILayout.FloatField("Forward Ray Length", m_ForwardRayLength);

            m_ShiftMin = EditorGUILayout.FloatField("Shift Min", m_ShiftMin);
            m_ShiftMax = EditorGUILayout.FloatField("Shift Max", m_ShiftMax);
            m_ShiftStep = EditorGUILayout.FloatField("Shift Step", m_ShiftStep);
            m_ShiftNavSampleMaxDistance = EditorGUILayout.FloatField("Shift NavSample MaxDist", m_ShiftNavSampleMaxDistance);

            m_CornerAngleDegrees = EditorGUILayout.FloatField("Corner Angle Degrees", m_CornerAngleDegrees);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Shift Cross Obstacle Filter", EditorStyles.boldLabel);
        m_BlockShiftCrossObstacle = EditorGUILayout.Toggle("Block Shift Cross Obstacle", m_BlockShiftCrossObstacle);
        using (new EditorGUI.IndentLevelScope())
        {
            m_ShiftPathRadius = EditorGUILayout.FloatField("Shift Path Radius", m_ShiftPathRadius);
            m_ShiftPathStartIgnoreDistance = EditorGUILayout.FloatField("Start Ignore Dist", m_ShiftPathStartIgnoreDistance);
        }

        EditorGUILayout.Space();
        m_EnablePeek = EditorGUILayout.Toggle("EnablePeek", m_EnablePeek);
        EditorGUILayout.LabelField("Peek Arc Params", EditorStyles.boldLabel);
        using (new EditorGUI.IndentLevelScope())
        {
            m_PeekArc_MinClearDistance = EditorGUILayout.FloatField("Peek Min Clear Dist", m_PeekArc_MinClearDistance);
            m_PeekArc_StepDegrees = EditorGUILayout.FloatField("Peek Step Degrees", m_PeekArc_StepDegrees);
        }

        EditorGUILayout.Space();
        m_DefaultSpotAngle = EditorGUILayout.FloatField("Default Spot Angle", m_DefaultSpotAngle);
        m_DefaultCenterAngle = EditorGUILayout.FloatField("Default Center Angle", m_DefaultCenterAngle);
        m_DefaultStaticValue = EditorGUILayout.FloatField("Default Static Value", m_DefaultStaticValue);
        m_DefaultAttackPeek = EditorGUILayout.FloatField("Default Attack Peek", m_DefaultAttackPeek);

        EditorGUILayout.Space();
        m_RegisterUndo = EditorGUILayout.Toggle("Register Undo", m_RegisterUndo);

        EditorGUILayout.Space();
        m_DebugDraw = EditorGUILayout.Toggle("Debug Draw", m_DebugDraw);
        m_DebugDuration = EditorGUILayout.FloatField("Debug Duration", m_DebugDuration);
        m_DebugMaxLogs = EditorGUILayout.IntField("Debug Max Logs", m_DebugMaxLogs);

        EditorGUILayout.Space(12);
        using (new EditorGUI.DisabledScope(m_Parent == null))
        {
            if (GUILayout.Button("Bake", GUILayout.Height(34)))
            {
                ClearRoot();
                Bake();
            }
                
            if (GUILayout.Button("Clear Root", GUILayout.Height(26)))
            {
                ClearRoot();
            }
        }
    }

    private static LayerMask LayerMaskField(string label, LayerMask layerMask)
    {
        int mask = EditorGUILayout.MaskField(label, layerMask.value, InternalEditorUtility.layers);
        layerMask.value = mask;
        return layerMask;
    }

    private void Bake()
    {
        if (m_Parent == null) return;

        int counter = 0;
        m_DebugLogCount = 0;
        m_Fail_NoObstacle = 0;
        m_Fail_NoWallHit = 0;
        m_Fail_TopSurface = 0;
        m_Fail_NoSideOption = 0;
        m_Fail_ShiftCrossObstacle = 0;
        m_Fail_NotReachable = 0;
        m_LoggedMissingWalkablePts = false;

        Transform root = GetOrCreateRoot(m_Parent, m_RootName, m_RegisterUndo);

        NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
        Vector3[] vtx = tri.vertices;
        int[] idx = tri.indices;
        int triCount = idx.Length / 3;

        Dictionary<EdgeKey, int> edgeCount = new Dictionary<EdgeKey, int>(idx.Length);
        int i = 0;
        while (i < idx.Length)
        {
            int i0 = idx[i + 0];
            int i1 = idx[i + 1];
            int i2 = idx[i + 2];
            AddEdge(edgeCount, i0, i1);
            AddEdge(edgeCount, i1, i2);
            AddEdge(edgeCount, i2, i0);
            i += 3;
        }

        int boundaryEdgeCount = 0;
        foreach (KeyValuePair<EdgeKey, int> kv in edgeCount)
        {
            if (kv.Value == 1) boundaryEdgeCount++;
        }

        SpatialHash dedup = new SpatialHash(m_MergeDistance);

        int tested = 0;
        int failNavSample = 0;
        int failDedup = 0;
        int created = 0;

        float spacing = Mathf.Max(0.05f, m_Spacing);
        float cornerCos = Mathf.Cos(Mathf.Deg2Rad * Mathf.Clamp(m_CornerAngleDegrees, 0f, 179f));

        QueryTriggerInteraction qti = m_IgnoreTrigger ? QueryTriggerInteraction.Ignore : QueryTriggerInteraction.Collide;

        foreach (KeyValuePair<EdgeKey, int> kv in edgeCount)
        {
            if (kv.Value != 1) continue;

            Vector3 a = vtx[kv.Key.m_A];
            Vector3 b = vtx[kv.Key.m_B];

            float len = Vector3.Distance(a, b);
            if (len < 0.001f) continue;

            int steps = Mathf.Max(1, Mathf.CeilToInt(len / spacing));
            int s = 0;
            while (s <= steps)
            {
                tested++;

                Vector3 p = Vector3.Lerp(a, b, (float)s / (float)steps);

                // 1) 先投到 NavMesh
                Vector3 navPos;
                if (!TryProjectNavPosAndKeepAwayEdge(p, m_NavSampleMaxDistance, out navPos))
                {
                    failNavSample++;
                    s++;
                    continue;
                }

                //-----------------------------------
                // ✅ 强制可寻路（用最终 navPos 检查）
                //-----------------------------------
                if (!IsReachableFromAnyWalkableTestPoint(navPos))
                {
                    m_Fail_NotReachable++;
                    s++;
                    continue;
                }

                // 2) 找附近 obstacle
                Collider nearest = FindNearestObstacle(navPos, qti);
                if (nearest == null)
                {
                    m_Fail_NoObstacle++;
                    s++;
                    continue;
                }

                // 3) EdgeFilter
                List<CoverSpot.AttackOption> options = null;
                Quaternion spotRot = Quaternion.identity;

                if (m_EnableEdgeFilter)
                {
                    if (!TryBuildCornerOptions_WallNormal(navPos, nearest, qti, cornerCos, out options, out spotRot))
                    {
                        m_Fail_NoSideOption++;
                        s++;
                        continue;
                    }
                }
                else
                {
                    Vector3 cp = nearest.ClosestPoint(navPos);
                    Vector3 away = navPos - cp;
                    away.y = 0f;
                    spotRot = (away.sqrMagnitude > 0.0001f) ? Quaternion.LookRotation(away.normalized, Vector3.up) : Quaternion.identity;

                    options = new List<CoverSpot.AttackOption>(1);
                    options.Add(MakeDefaultOption(Vector3.zero));
                }

                // 4) 去重（用最终 navPos）
                if (!dedup.TryAdd(navPos))
                {
                    failDedup++;
                    s++;
                    continue;
                }

                // 5) 创建
                GameObject go = new GameObject($"CoverSpot_{counter}");
                counter++;

                if (m_RegisterUndo) Undo.RegisterCreatedObjectUndo(go, "Bake CoverSpots");

                go.transform.SetParent(root, true);
                go.transform.position = navPos;
                go.transform.rotation = spotRot;

                CoverSpot spot = go.AddComponent<CoverSpot>();
                spot.m_StaticValue = m_DefaultStaticValue;

                if (spot.m_AttackOptions == null) spot.m_AttackOptions = new List<CoverSpot.AttackOption>();
                else spot.m_AttackOptions.Clear();

                int addCount = Mathf.Min(2, options.Count);
                for (int k2 = 0; k2 < addCount; k2++)
                {
                    spot.m_AttackOptions.Add(options[k2]);
                }

                created++;
                s++;
            }
        }

        Debug.Log(
            "--------------------------------------------------\n" +
            "[CoverSpotAutoBaker(WallNormal EdgeFilter)] Root=" + root.name + "\n" +
            $"Tri: vtx={vtx.Length}, idx={idx.Length}, tri={triCount}\n" +
            $"Edges: total={edgeCount.Count}, boundary(count==1)={boundaryEdgeCount}\n" +
            $"Sample Tested={tested}\n" +
            $"Fail: NavSample={failNavSample}, Dedup={failDedup}\n" +
            $"Fail: NoObstacle={m_Fail_NoObstacle}, NoWallHit={m_Fail_NoWallHit}, TopSurface={m_Fail_TopSurface}, NoSideOption={m_Fail_NoSideOption}\n" +
            $"Fail: ShiftCrossObstacle={m_Fail_ShiftCrossObstacle}\n" +
            $"Fail: NotReachable={m_Fail_NotReachable}\n" +
            $"Created={created}\n" +
            "--------------------------------------------------"
        );

        EditorUtility.SetDirty(root.gameObject);
    }

    // -------------------------
    // Corner option builder (WallNormal-based)
    // -------------------------
    private bool TryBuildCornerOptions_WallNormal(
        Vector3 coverPos,
        Collider obstacle,
        QueryTriggerInteraction qti,
        float cornerCos,
        out List<CoverSpot.AttackOption> outOptions,
        out Quaternion outRot
    )
    {
        outOptions = null;
        outRot = Quaternion.identity;

        Vector3 origin = coverPos + Vector3.up * Mathf.Max(0f, m_EyeHeight);

        // 方向：指向 obstacle 的中心（稳定）
        Vector3 toCenter = obstacle.bounds.center - origin;
        toCenter.y = 0f;
        if (toCenter.sqrMagnitude < 0.0001f) return false;
        toCenter.Normalize();

        RaycastHit hit;
        bool hitWall = Physics.Raycast(origin, toCenter, out hit, Mathf.Max(0.1f, m_WallProbeLength), m_ObstacleMask, qti);
        if (m_DebugDraw)
            Debug.DrawRay(origin, toCenter * m_WallProbeLength, hitWall ? Color.yellow : Color.red, m_DebugDuration);

        if (!hitWall || hit.collider != obstacle)
        {
            m_Fail_NoWallHit++;
            LogOnce($"[EdgeFail] NoWallHit or HitOther | pos={coverPos} obstacle={obstacle.name}");
            return false;
        }

        // 取水平墙法线
        Vector3 wallN = hit.normal;
        wallN.y = 0f;

        // 上表面：水平分量太小 => 淘汰
        if (wallN.sqrMagnitude < 0.0004f)
        {
            m_Fail_TopSurface++;
            LogOnce($"[EdgeFail] TopSurface (no horizontal wall normal) | pos={coverPos} obstacle={obstacle.name}");
            return false;
        }
        wallN.Normalize();

        // 朝向：forward = away from wall
        Vector3 faceDir = -wallN;
        outRot = Quaternion.LookRotation(faceDir, Vector3.up);

        Vector3 sideDir = Vector3.Cross(Vector3.up, faceDir).normalized;
        Vector3 leftDir = -sideDir;
        Vector3 rightDir = sideDir;

        List<CoverSpot.AttackOption> opts = new List<CoverSpot.AttackOption>(2);

        if (!m_EnablePeek)
        {
            opts.Add(MakeDefaultOption(Vector3.zero));
        }
        else
        {
            bool leftOk = FindSideOption_ByWallNormal(coverPos, outRot, obstacle, faceDir, wallN, leftDir, qti, cornerCos, true, opts);
            bool rightOk = FindSideOption_ByWallNormal(coverPos, outRot, obstacle, faceDir, wallN, rightDir, qti, cornerCos, false, opts);

            if (!leftOk && !rightOk) return false;
        }

        outOptions = opts;
        return true;
    }

    private bool FindSideOption_ByWallNormal(
        Vector3 coverPos,
        Quaternion spotRot,
        Collider obstacle,
        Vector3 faceDir,
        Vector3 wallN,
        Vector3 shiftDir,
        QueryTriggerInteraction qti,
        float cornerCos,
        bool isLeft,
        List<CoverSpot.AttackOption> outOpts
    )
    {
        float minD = Mathf.Max(0f, m_ShiftMin);
        float maxD = Mathf.Max(minD, m_ShiftMax);
        float step = Mathf.Max(0.05f, m_ShiftStep);

        float rayLen = Mathf.Max(0.1f, m_ForwardRayLength);

        float d = minD;
        while (d <= maxD + 0.0001f)
        {
            // ✅ 在该距离 d 上，允许 shiftDir 在一定范围内“摆角”尝试，让探身站位落在 NavMesh 且 keepAway
            Vector3 peekStandPos;
            if (!TryFindPeekStandPos_WithAngleAdjust(coverPos, faceDir, shiftDir, d, out peekStandPos))
            {
                d += step;
                continue;
            }

            //-----------------------------------
            // ✅ 侧移路径不穿过障碍（用 coverPos -> peekStandPos）
            //-----------------------------------
            if (m_BlockShiftCrossObstacle)
            {
                if (IsShiftPathCrossingObstacle(coverPos, peekStandPos, obstacle, qti))
                {
                    m_Fail_ShiftCrossObstacle++;

                    if (m_DebugDraw)
                    {
                        Vector3 a = coverPos + Vector3.up * Mathf.Max(0f, m_EyeHeight);
                        Vector3 b = peekStandPos + Vector3.up * Mathf.Max(0f, m_EyeHeight);
                        Debug.DrawLine(a, b, new Color(0.4f, 0.2f, 1.0f), m_DebugDuration);
                    }

                    d += step;
                    continue;
                }
            }

            Vector3 origin = peekStandPos + Vector3.up * Mathf.Max(0f, m_EyeHeight);

            RaycastHit hit;
            bool hitAny = Physics.Raycast(origin, faceDir, out hit, rayLen, m_ObstacleMask, qti);

            if (m_DebugDraw)
            {
                Color c = hitAny ? Color.red : Color.green;
                Debug.DrawRay(origin, faceDir * rayLen, c, m_DebugDuration);
            }

            if (!hitAny)
            {
                CoverSpot.AttackOption opt = MakeOptionFromWorldPos(coverPos, spotRot, peekStandPos);
                TryApplyPeekArcByRaycast(coverPos, spotRot, ref opt, qti);
                outOpts.Add(opt);
                return true;
            }

            if (hit.collider == obstacle)
            {
                Vector3 n2 = hit.normal;
                n2.y = 0f;
                if (n2.sqrMagnitude > 0.0004f)
                {
                    n2.Normalize();
                    float dot = Vector3.Dot(n2, wallN);
                    if (dot < cornerCos)
                    {
                        CoverSpot.AttackOption opt = MakeOptionFromWorldPos(coverPos, spotRot, peekStandPos);
                        TryApplyPeekArcByRaycast(coverPos, spotRot, ref opt, qti);
                        outOpts.Add(opt);
                        return true;
                    }
                }
            }

            d += step;
        }

        return false;
    }

    //-----------------------------------
    // ✅ 关键新增：在 shiftDir 方向上允许摆角，找一个“探身站位 peekStandPos”
    // 规则：
    // 1) 先找侧移站位 sideNav = Project(coverPos + rotatedShiftDir * d)，并 keepAway
    // 2) 再往 faceDir 探出 m_DefaultAttackPeek 米得到 peekWant
    // 3) peekStandPos = Project(peekWant)，并 keepAway
    //-----------------------------------
    private bool TryFindPeekStandPos_WithAngleAdjust(
        Vector3 coverPos,
        Vector3 faceDir,
        Vector3 baseShiftDir,
        float dist,
        out Vector3 peekStandPos
    )
    {
        peekStandPos = Vector3.zero;

        float maxAdjust = Mathf.Max(0f, m_ShiftAngleAdjustMax);
        const float kStepDeg = 5.0f;
        int stepCount = Mathf.Max(0, Mathf.CeilToInt(maxAdjust / kStepDeg));

        // 顺序：0, +5, -5, +10, -10 ...
        int i = 0;
        while (i <= stepCount)
        {
            if (i == 0)
            {
                if (TryBuildPeekByAngle(coverPos, faceDir, baseShiftDir, 0f, dist, out peekStandPos))
                    return true;
            }
            else
            {
                float a1 = i * kStepDeg;
                if (TryBuildPeekByAngle(coverPos, faceDir, baseShiftDir, a1, dist, out peekStandPos))
                    return true;

                float a2 = -i * kStepDeg;
                if (TryBuildPeekByAngle(coverPos, faceDir, baseShiftDir, a2, dist, out peekStandPos))
                    return true;
            }

            i++;
        }

        return false;
    }

    private bool TryBuildPeekByAngle(
        Vector3 coverPos,
        Vector3 faceDir,
        Vector3 baseShiftDir,
        float angleDeg,
        float dist,
        out Vector3 peekStandPos
    )
    {
        peekStandPos = Vector3.zero;

        Quaternion yaw = Quaternion.AngleAxis(angleDeg, Vector3.up);
        Vector3 dir = (yaw * baseShiftDir);
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return false;
        dir.Normalize();

        // 1) 侧移站位
        Vector3 sideWant = coverPos + dir * dist;

        Vector3 sideNav;
        if (!TryProjectNavPosAndKeepAwayEdge(sideWant, m_ShiftNavSampleMaxDistance, out sideNav))
            return false;

        // 2) 探出一步（世界）
        Vector3 peekWant = sideNav + (faceDir.normalized * Mathf.Max(0f, m_DefaultAttackPeek));

        // 3) 探身站位再投 NavMesh 并 keepAway
        Vector3 peekNav;
        if (!TryProjectNavPosAndKeepAwayEdge(peekWant, m_ShiftNavSampleMaxDistance, out peekNav))
            return false;

        peekStandPos = peekNav;
        return true;
    }

    //-----------------------------------
    // ✅ 新增：把任意位置投到 NavMesh，并保证远离 NavMesh 边缘 keepAway
    // - SamplePosition 得到最近可走点
    // - FindClosestEdge 得到边缘距离/法线，若太近则沿法线两侧尝试“推回”到内部
    //-----------------------------------
    private bool TryProjectNavPosAndKeepAwayEdge(Vector3 want, float sampleMaxDist, out Vector3 outPos)
    {
        outPos = Vector3.zero;

        NavMeshHit navHit;
        if (!NavMesh.SamplePosition(want, out navHit, Mathf.Max(0.01f, sampleMaxDist), NavMesh.AllAreas))
            return false;

        Vector3 p = navHit.position;

        float keepAway = Mathf.Max(0f, m_KeepAwayFromNavEdge);
        if (keepAway <= 0.001f)
        {
            outPos = p;
            return true;
        }

        float edgeDist;
        Vector3 edgeNormal;
        if (!TryGetClosestEdgeInfo(p, out edgeDist, out edgeNormal))
        {
            outPos = p;
            return true;
        }

        if (edgeDist >= keepAway)
        {
            outPos = p;
            return true;
        }

        // 推回内部（法线方向不确定，尝试两侧，选 edgeDist 更大的）
        float push = (keepAway - edgeDist) + 0.05f;
        Vector3 n = edgeNormal;
        n.y = 0f;

        if (n.sqrMagnitude < 0.0001f)
        {
            outPos = p;
            return true;
        }
        n.Normalize();

        Vector3 cand1 = p + n * push;
        Vector3 cand2 = p - n * push;

        Vector3 best = p;
        float bestD = edgeDist;

        if (TryProjectOnly(cand1, sampleMaxDist, out Vector3 p1))
        {
            if (TryGetClosestEdgeInfo(p1, out float d1, out Vector3 _))
            {
                if (d1 > bestD)
                {
                    bestD = d1;
                    best = p1;
                }
            }
        }

        if (TryProjectOnly(cand2, sampleMaxDist, out Vector3 p2))
        {
            if (TryGetClosestEdgeInfo(p2, out float d2, out Vector3 _))
            {
                if (d2 > bestD)
                {
                    bestD = d2;
                    best = p2;
                }
            }
        }

        // 如果两侧都没把距离推到 keepAway，就至少返回 best（更安全：离边缘更远）
        outPos = best;
        return true;
    }

    private bool TryProjectOnly(Vector3 want, float sampleMaxDist, out Vector3 outPos)
    {
        outPos = Vector3.zero;

        NavMeshHit navHit;
        if (!NavMesh.SamplePosition(want, out navHit, Mathf.Max(0.01f, sampleMaxDist), NavMesh.AllAreas))
            return false;

        outPos = navHit.position;
        return true;
    }

    private bool TryGetClosestEdgeInfo(Vector3 navPos, out float edgeDistance, out Vector3 edgeNormal)
    {
        edgeDistance = 0f;
        edgeNormal = Vector3.zero;

        NavMeshHit edgeHit;
        if (!NavMesh.FindClosestEdge(navPos, out edgeHit, NavMesh.AllAreas))
            return false;

        edgeDistance = edgeHit.distance;
        edgeNormal = edgeHit.normal;
        return true;
    }

    //-----------------------------------
    // ✅ 侧移路径是否穿过 Obstacle
    //-----------------------------------
    private bool IsShiftPathCrossingObstacle(Vector3 coverPos, Vector3 shiftedPos, Collider baseObstacle, QueryTriggerInteraction qti)
    {
        float radius = Mathf.Max(0.01f, m_ShiftPathRadius);

        Vector3 start = coverPos + Vector3.up * Mathf.Max(0f, m_EyeHeight);
        Vector3 end = shiftedPos + Vector3.up * Mathf.Max(0f, m_EyeHeight);

        Vector3 delta = end - start;
        float dist = delta.magnitude;
        if (dist < 0.001f) return false;

        Vector3 dir = delta / dist;

        Ray ray = new Ray(start, dir);
        RaycastHit[] hits = Physics.SphereCastAll(ray, radius, dist, m_ObstacleMask, qti);
        if (hits == null || hits.Length == 0) return false;

        float ignoreDist = Mathf.Max(0f, m_ShiftPathStartIgnoreDistance);

        int i = 0;
        while (i < hits.Length)
        {
            Collider c = hits[i].collider;
            if (c == null) { i++; continue; }

            if (m_IgnoreTrigger && c.isTrigger) { i++; continue; }

            if (c == baseObstacle && hits[i].distance <= ignoreDist)
            {
                i++;
                continue;
            }

            return true;
        }

        return false;
    }

    private CoverSpot.AttackOption MakeOptionFromWorldPos(Vector3 coverPos, Quaternion spotRot, Vector3 worldStandPos)
    {
        Vector3 worldOffset = worldStandPos - coverPos;
        worldOffset.y = 0f;

        Vector3 localOffset = Quaternion.Inverse(spotRot) * worldOffset;
        localOffset.y = 0f;

        CoverSpot.AttackOption opt = new CoverSpot.AttackOption();
        opt.m_bEnabled = true;
        opt.m_AttackOffset = new Vector3(localOffset.x, 0f, localOffset.z);
        opt.m_CenterAngle = m_DefaultCenterAngle;
        opt.m_SpotAngle = m_DefaultSpotAngle;
        return opt;
    }

    private CoverSpot.AttackOption MakeDefaultOption(Vector3 localShiftXZ)
    {
        CoverSpot.AttackOption opt = new CoverSpot.AttackOption();
        opt.m_bEnabled = true;

        // 兼容你原本语义：默认从 coverPos 向外“探出”一小步
        opt.m_AttackOffset = new Vector3(localShiftXZ.x, 0f, localShiftXZ.z + m_DefaultAttackPeek);
        opt.m_CenterAngle = m_DefaultCenterAngle;
        opt.m_SpotAngle = m_DefaultSpotAngle;

        return opt;
    }

    // -------------------------
    // Obstacle detect helper
    // -------------------------
    private Collider FindNearestObstacle(Vector3 navPos, QueryTriggerInteraction qti)
    {
        float r = Mathf.Max(0.05f, m_ObstacleReachRadius);
        float hh = Mathf.Max(0.0f, m_ObstacleReachHalfHeight);

        Vector3 capA = navPos + Vector3.up * hh;
        Vector3 capB = navPos - Vector3.up * hh;

        Collider[] hits = Physics.OverlapCapsule(capA, capB, r, m_ObstacleMask, qti);
        return GetNearestNonTrigger(hits, navPos, m_IgnoreTrigger);
    }

    private void LogOnce(string msg)
    {
        if (m_DebugLogCount >= m_DebugMaxLogs) return;
        m_DebugLogCount++;
        Debug.Log(msg);
    }

    // -------------------------
    // Root / Clear
    // -------------------------
    private void ClearRoot()
    {
        if (m_Parent == null) return;

        Transform root = m_Parent.Find(m_RootName);
        if (root == null) return;

        if (m_RegisterUndo)
            Undo.DestroyObjectImmediate(root.gameObject);
        else
            DestroyImmediate(root.gameObject);
    }

    private static Transform GetOrCreateRoot(Transform parent, string name, bool registerUndo)
    {
        Transform root = parent.Find(name);
        if (root != null) return root;

        GameObject go = new GameObject(name);
        if (registerUndo)
            Undo.RegisterCreatedObjectUndo(go, "Create CoverSpot Root");

        go.transform.SetParent(parent, true);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        return go.transform;
    }

    // -------------------------
    // Edge count
    // -------------------------
    private static void AddEdge(Dictionary<EdgeKey, int> map, int a, int b)
    {
        EdgeKey k = new EdgeKey(a, b);
        if (map.TryGetValue(k, out int c)) map[k] = c + 1;
        else map[k] = 1;
    }

    private static Collider GetNearestNonTrigger(Collider[] hits, Vector3 pos, bool ignoreTrigger)
    {
        if (hits == null || hits.Length == 0) return null;

        float best = float.MaxValue;
        Collider bestCol = null;

        int i = 0;
        while (i < hits.Length)
        {
            Collider c = hits[i];
            if (c == null) { i++; continue; }
            if (ignoreTrigger && c.isTrigger) { i++; continue; }

            Vector3 cp = c.ClosestPoint(pos);
            float dx = pos.x - cp.x;
            float dz = pos.z - cp.z;
            float d2 = dx * dx + dz * dz;

            if (d2 < best)
            {
                best = d2;
                bestCol = c;
            }

            i++;
        }

        return bestCol;
    }

    private struct EdgeKey : IEquatable<EdgeKey>
    {
        public int m_A;
        public int m_B;

        public EdgeKey(int a, int b)
        {
            if (a < b) { m_A = a; m_B = b; }
            else { m_A = b; m_B = a; }
        }

        public bool Equals(EdgeKey other) { return m_A == other.m_A && m_B == other.m_B; }
        public override bool Equals(object obj) { return obj is EdgeKey other && Equals(other); }

        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + m_A;
                h = h * 31 + m_B;
                return h;
            }
        }
    }

    private class SpatialHash
    {
        private readonly float m_CellSize;
        private readonly float m_MergeDistSqr;
        private readonly Dictionary<Vector2Int, List<Vector3>> m_Buckets;

        public SpatialHash(float mergeDistance)
        {
            float d = Mathf.Max(0.05f, mergeDistance);
            m_CellSize = d;
            m_MergeDistSqr = d * d;
            m_Buckets = new Dictionary<Vector2Int, List<Vector3>>(4096);
        }

        public bool TryAdd(Vector3 pos)
        {
            Vector2Int c = ToCell(pos);

            int dx = -1;
            while (dx <= 1)
            {
                int dy = -1;
                while (dy <= 1)
                {
                    Vector2Int cc = new Vector2Int(c.x + dx, c.y + dy);
                    if (m_Buckets.TryGetValue(cc, out List<Vector3> list))
                    {
                        int i = 0;
                        while (i < list.Count)
                        {
                            if (PlaneSqr(list[i], pos) <= m_MergeDistSqr)
                                return false;
                            i++;
                        }
                    }
                    dy++;
                }
                dx++;
            }

            if (!m_Buckets.TryGetValue(c, out List<Vector3> self))
            {
                self = new List<Vector3>(8);
                m_Buckets[c] = self;
            }

            self.Add(pos);
            return true;
        }

        private Vector2Int ToCell(Vector3 pos)
        {
            int x = Mathf.FloorToInt(pos.x / m_CellSize);
            int y = Mathf.FloorToInt(pos.z / m_CellSize);
            return new Vector2Int(x, y);
        }

        private static float PlaneSqr(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }

    private void DrawTransformList(ref List<Transform> list)
    {
        if (list == null) list = new List<Transform>();

        int removeIndex = -1;

        int i = 0;
        while (i < list.Count)
        {
            EditorGUILayout.BeginHorizontal();
            list[i] = (Transform)EditorGUILayout.ObjectField("Pt " + i, list[i], typeof(Transform), true);
            if (GUILayout.Button("-", GUILayout.Width(22)))
                removeIndex = i;
            EditorGUILayout.EndHorizontal();
            i++;
        }

        if (removeIndex >= 0 && removeIndex < list.Count)
            list.RemoveAt(removeIndex);

        if (GUILayout.Button("+ Add Test Point"))
            list.Add(null);
    }

    //-----------------------------------
    // ✅ 可达性检测（强制规则）
    //-----------------------------------
    private bool IsReachableFromAnyWalkableTestPoint(Vector3 coverPos)
    {
        if (m_WalkableTestPts == null || m_WalkableTestPts.Count == 0)
        {
            if (!m_LoggedMissingWalkablePts)
            {
                m_LoggedMissingWalkablePts = true;
                Debug.LogWarning("[CoverSpotBaker] WalkableTestPts is empty. All spots will be rejected by reachability rule.");
            }
            return false;
        }

        NavMeshHit targetHit;
        if (!NavMesh.SamplePosition(coverPos, out targetHit, 2.0f, NavMesh.AllAreas))
            return false;

        Vector3 target = targetHit.position;

        NavMeshPath path = new NavMeshPath();

        int i = 0;
        while (i < m_WalkableTestPts.Count)
        {
            Transform t = m_WalkableTestPts[i];
            if (t == null) { i++; continue; }

            NavMeshHit startHit;
            if (!NavMesh.SamplePosition(t.position, out startHit, 2.0f, NavMesh.AllAreas))
            {
                i++;
                continue;
            }

            bool ok = NavMesh.CalculatePath(startHit.position, target, NavMesh.AllAreas, path);
            if (ok && path.status == NavMeshPathStatus.PathComplete)
                return true;

            i++;
        }

        return false;
    }

    private bool TryApplyPeekArcByRaycast(
        Vector3 coverPos,
        Quaternion spotRot,
        ref CoverSpot.AttackOption opt,
        QueryTriggerInteraction qti
    )
    {
        float maxSpotAngle = Mathf.Max(1.0f, m_DefaultSpotAngle);
        float half = maxSpotAngle * 0.5f;

        Vector3 peekWorld = coverPos + (spotRot * opt.m_AttackOffset);
        Vector3 origin = peekWorld + Vector3.up * Mathf.Max(0f, m_EyeHeight);

        Vector3 fwd = spotRot * Vector3.forward;
        origin += fwd * k_PeekArc_OriginForwardEpsilon;

        float step = Mathf.Clamp(m_PeekArc_StepDegrees, 0.5f, 15f);
        int sampleCount = Mathf.Max(2, Mathf.CeilToInt(maxSpotAngle / step) + 1);

        float bestStart = 0f;
        float bestEnd = 0f;
        int bestLen = 0;

        int curLen = 0;
        float curStart = 0f;

        int i = 0;
        while (i < sampleCount)
        {
            float t = (sampleCount == 1) ? 0f : (float)i / (float)(sampleCount - 1);
            float ang = Mathf.Lerp(-half, half, t);

            Quaternion yaw = Quaternion.AngleAxis(ang, Vector3.up);
            Vector3 dir = (yaw * fwd).normalized;

            bool blocked = Physics.Raycast(origin, dir, m_PeekArc_MinClearDistance, m_ObstacleMask, qti);

            if (m_DebugDraw)
            {
                Debug.DrawRay(
                    origin,
                    dir * m_PeekArc_MinClearDistance,
                    blocked ? new Color(1f, 0.35f, 0.35f) : new Color(0.35f, 1f, 0.35f),
                    m_DebugDuration
                );
            }

            bool valid = !blocked;

            if (valid)
            {
                if (curLen == 0) curStart = ang;
                curLen++;

                if (i == sampleCount - 1 && curLen > bestLen)
                {
                    bestLen = curLen;
                    bestStart = curStart;
                    bestEnd = ang;
                }
            }
            else
            {
                if (curLen > bestLen)
                {
                    bestLen = curLen;
                    bestStart = curStart;
                    bestEnd = ang - (maxSpotAngle / (sampleCount - 1));
                }
                curLen = 0;
            }

            i++;
        }

        if (bestLen <= 0) return false;

        float span = Mathf.Abs(bestEnd - bestStart);
        span = Mathf.Max(span, step);

        float center = (bestStart + bestEnd) * 0.5f;

        opt.m_CenterAngle = center;
        opt.m_SpotAngle = Mathf.Clamp(span, 1f, maxSpotAngle);

        return true;
    }

    private void AutoAssignDefaults()
    {
        if (m_Parent == null)
        {
            Transform spot = FindTransformInLoadedScenesByName("Spot");
            if (spot != null)
                m_Parent = spot;
        }

        if (m_ObstacleMask.value == 0)
        {
            int layer = LayerMask.NameToLayer("Obstacle");
            if (layer >= 0)
                m_ObstacleMask = (1 << layer);
        }

        if (m_WalkableTestPts == null)
            m_WalkableTestPts = new List<Transform>();

        bool needFill = (m_WalkableTestPts.Count == 0);
        if (!needFill)
        {
            bool anyNonNull = false;
            int i = 0;
            while (i < m_WalkableTestPts.Count)
            {
                if (m_WalkableTestPts[i] != null) { anyNonNull = true; break; }
                i++;
            }
            needFill = !anyNonNull;
        }

        if (needFill)
        {
            Transform t = FindTransformInLoadedScenesByName("Walkable");
            if (t == null) t = FindTransformInLoadedScenesByName("WalkablePt");

            if (t != null)
            {
                m_WalkableTestPts.Clear();
                m_WalkableTestPts.Add(t);
            }
        }
    }

    private static Transform FindTransformInLoadedScenesByName(string name)
    {
        Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
        int i = 0;
        while (i < all.Length)
        {
            Transform t = all[i];
            if (t != null && t.name == name)
            {
                if (t.gameObject.scene.IsValid() && t.gameObject.scene.isLoaded)
                    return t;
            }
            i++;
        }
        return null;
    }
}
#endif
