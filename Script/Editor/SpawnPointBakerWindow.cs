#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

//-----------------------------------
// SpawnPoint Baker
//-----------------------------------
public class SpawnPointBakerWindow : EditorWindow
{
    [Header("Output")]
    [SerializeField] private Transform m_Parent;
    [SerializeField] private string m_RootName = "AutoSpawnPoints";
    [SerializeField] private bool m_RegisterUndo = true;

    [Header("Sampling")]
    [SerializeField] private float m_Spacing = 128.0f;
    [SerializeField] private float m_NavSampleMaxDistance = 24.0f;
    [SerializeField] private float m_MergeDistance = 64.0f;

    [Header("Filters")]
    [SerializeField] private float m_KeepAwayFromNavEdge = 6.0f;
    [SerializeField] private LayerMask m_ObstacleMask;
    [SerializeField] private float m_ClearanceRadius = 12.0f;
    [SerializeField] private float m_ClearanceHeight = 2.0f;

    [Header("Occlusion")]
    [SerializeField] private float m_ProbeEyeHeight = 1.2f;
    [SerializeField] private float m_OcclusionProbeLength = 24.0f;
    [SerializeField] private int m_OcclusionRayCount = 8;

    [Header("Activity References")]
    [SerializeField] private List<Transform> m_MainPathPoints = new List<Transform>();
    [SerializeField] private List<Transform> m_CrystalSeederPoints = new List<Transform>();
    [SerializeField] private float m_NearActivityDistance = 24.0f;
    [SerializeField] private float m_FlankOcclusionMin = 0.2f;

    [Header("Reachability")]
    [SerializeField] private List<Transform> m_WalkableTestPoints = new List<Transform>();
    [SerializeField] private float m_ReachabilitySampleDistance = 2.0f;

    [Header("Debug")]
    [SerializeField] private bool m_LogAutoAssign = true;

    private Vector2 m_ScrollPos;

    [MenuItem("Tools/SpawnPoint/Bake Spawn Points")]
    private static void Open()
    {
        SpawnPointBakerWindow w = GetWindow<SpawnPointBakerWindow>();
        w.titleContent = new GUIContent("SpawnPoint Baker");
        w.minSize = new Vector2(520.0f, 650.0f);
        w.Show();
    }

    private void OnEnable()
    {
        AutoAssignDefaults(false);
    }

    private void OnGUI()
    {
        m_ScrollPos = EditorGUILayout.BeginScrollView(m_ScrollPos);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("SpawnPoint Baker", EditorStyles.boldLabel);

        m_Parent = (Transform)EditorGUILayout.ObjectField("Parent", m_Parent, typeof(Transform), true);
        m_RootName = EditorGUILayout.TextField("Root Name", m_RootName);
        m_RegisterUndo = EditorGUILayout.Toggle("Register Undo", m_RegisterUndo);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Auto Assign Scene Refs", GUILayout.Height(24)))
        {
            AutoAssignDefaults(true);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Sampling", EditorStyles.boldLabel);
        m_Spacing = EditorGUILayout.FloatField("Spacing", m_Spacing);
        m_NavSampleMaxDistance = EditorGUILayout.FloatField("Nav Sample Max Dist", m_NavSampleMaxDistance);
        m_MergeDistance = EditorGUILayout.FloatField("Merge Distance", m_MergeDistance);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Filters", EditorStyles.boldLabel);
        m_KeepAwayFromNavEdge = EditorGUILayout.FloatField("Keep Away From Nav Edge", m_KeepAwayFromNavEdge);
        m_ObstacleMask = LayerMaskField("Obstacle Mask", m_ObstacleMask);
        m_ClearanceRadius = EditorGUILayout.FloatField("Clearance Radius", m_ClearanceRadius);
        m_ClearanceHeight = EditorGUILayout.FloatField("Clearance Height", m_ClearanceHeight);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Occlusion", EditorStyles.boldLabel);
        m_ProbeEyeHeight = EditorGUILayout.FloatField("Probe Eye Height", m_ProbeEyeHeight);
        m_OcclusionProbeLength = EditorGUILayout.FloatField("Occlusion Probe Length", m_OcclusionProbeLength);
        m_OcclusionRayCount = EditorGUILayout.IntField("Occlusion Ray Count", m_OcclusionRayCount);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Train Spline Refs", EditorStyles.boldLabel);
        DrawTransformList(ref m_MainPathPoints, "Path Pt");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Crystal Seeder Refs", EditorStyles.boldLabel);
        DrawTransformList(ref m_CrystalSeederPoints, "Crystal Seeder");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Classification", EditorStyles.boldLabel);
        m_NearActivityDistance = EditorGUILayout.FloatField("Near Activity Distance", m_NearActivityDistance);
        m_FlankOcclusionMin = EditorGUILayout.FloatField("Flank Occlusion Min", m_FlankOcclusionMin);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Reachability", EditorStyles.boldLabel);
        DrawTransformList(ref m_WalkableTestPoints, "Walkable Pt");
        m_ReachabilitySampleDistance = EditorGUILayout.FloatField("Reachability Sample Dist", m_ReachabilitySampleDistance);

        EditorGUILayout.Space();
        m_LogAutoAssign = EditorGUILayout.Toggle("Log Auto Assign", m_LogAutoAssign);

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(m_Parent == null))
        {
            if (GUILayout.Button("Bake", GUILayout.Height(34)))
            {
                ClearRoot();
                Bake();
            }

            if (GUILayout.Button("Clear Root", GUILayout.Height(28)))
            {
                ClearRoot();
            }
        }

        EditorGUILayout.Space(8.0f);
        EditorGUILayout.EndScrollView();
    }

    private static LayerMask LayerMaskField(string label, LayerMask mask)
    {
        int raw = EditorGUILayout.MaskField(label, mask.value, UnityEditorInternal.InternalEditorUtility.layers);
        mask.value = raw;
        return mask;
    }

    //-----------------------------------
    // Bake
    //-----------------------------------
    private void Bake()
    {
        Transform root = GetOrCreateRoot(m_Parent, m_RootName, m_RegisterUndo);

        NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
        Vector3[] vertices = tri.vertices;
        int[] indices = tri.indices;

        SpatialHash dedup = new SpatialHash(m_MergeDistance);

        int tested = 0;
        int created = 0;
        int failNav = 0;
        int failEdge = 0;
        int failClearance = 0;
        int failReach = 0;
        int failDedup = 0;

        int frontCount = 0;
        int flankCount = 0;
        int fallbackCount = 0;

        int sampleSeed = 0;

        int i = 0;
        while (i < indices.Length)
        {
            Vector3 a = vertices[indices[i + 0]];
            Vector3 b = vertices[indices[i + 1]];
            Vector3 c = vertices[indices[i + 2]];

            float area = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            int sampleCount = Mathf.Max(1, Mathf.CeilToInt(area / Mathf.Max(1.0f, m_Spacing * m_Spacing)));

            int s = 0;
            while (s < sampleCount)
            {
                tested++;

                Vector3 want = SamplePointInTriangle(a, b, c, sampleSeed);
                sampleSeed++;

                NavMeshHit navHit;
                if (!NavMesh.SamplePosition(want, out navHit, m_NavSampleMaxDistance, NavMesh.AllAreas))
                {
                    failNav++;
                    s++;
                    continue;
                }

                Vector3 navPos = navHit.position;

                float edgeDistance;
                if (!TryGetEdgeDistance(navPos, out edgeDistance) || edgeDistance < m_KeepAwayFromNavEdge)
                {
                    failEdge++;
                    s++;
                    continue;
                }

                if (!HasEnoughClearance(navPos))
                {
                    failClearance++;
                    s++;
                    continue;
                }

                if (!IsReachableFromAnyWalkablePoint(navPos))
                {
                    failReach++;
                    s++;
                    continue;
                }

                if (!dedup.TryAdd(navPos))
                {
                    failDedup++;
                    s++;
                    continue;
                }

                float flowDistance = 0.0f;
                float splineDistance = 999999.0f;
                TryGetSplineInfo(navPos, out flowDistance, out splineDistance);

                float seederDistance = EstimatePointDistanceToCrystalSeeders(navPos);
                float activityDistance = Mathf.Min(splineDistance, seederDistance);

                float occlusionScore = EstimateOcclusion(navPos);
                SpawnPointRole role = ClassifyRole(activityDistance, occlusionScore);

                CreateSpawnPoint(root, navPos, role, flowDistance, activityDistance, edgeDistance, occlusionScore);
                created++;

                if (role == SpawnPointRole.Front)
                {
                    frontCount++;
                }
                else if (role == SpawnPointRole.Flank)
                {
                    flankCount++;
                }
                else
                {
                    fallbackCount++;
                }

                s++;
            }

            i += 3;
        }

        Debug.Log(
            "----------------------------------------\n" +
            "[SpawnPoint Baker]\n" +
            $"Tested={tested}\n" +
            $"Created={created}\n" +
            $"Front={frontCount}\n" +
            $"Flank={flankCount}\n" +
            $"Fallback={fallbackCount}\n" +
            $"Fail Nav={failNav}\n" +
            $"Fail Edge={failEdge}\n" +
            $"Fail Clearance={failClearance}\n" +
            $"Fail Reach={failReach}\n" +
            $"Fail Dedup={failDedup}\n" +
            "----------------------------------------"
        );

        EditorUtility.SetDirty(root.gameObject);
    }

    //-----------------------------------
    // Create
    //-----------------------------------
    private void CreateSpawnPoint(
        Transform root,
        Vector3 position,
        SpawnPointRole role,
        float flowDistance,
        float activityDistance,
        float edgeDistance,
        float occlusionScore)
    {
        Transform roleRoot = GetOrCreateRoleRoot(root, role, m_RegisterUndo);

        GameObject go = new GameObject($"Spawn_{role}_{roleRoot.childCount}");
        if (m_RegisterUndo)
        {
            Undo.RegisterCreatedObjectUndo(go, "Create SpawnPoint");
        }

        go.transform.SetParent(roleRoot, true);
        go.transform.position = position;
        go.transform.rotation = Quaternion.identity;

        SpawnPoint point = go.AddComponent<SpawnPoint>();
        point.ApplyBakedData(
            role,
            flowDistance,
            activityDistance,
            edgeDistance,
            occlusionScore,
            Mathf.Max(0.5f, m_MergeDistance * 0.35f));
    }

    //-----------------------------------
    // Classification
    // Front = 靠近列车路线或 CrystalSeeder 活动区
    // Flank = 远离活动区，且有一定遮挡
    // Fallback = 其余
    //-----------------------------------
    private SpawnPointRole ClassifyRole(float activityDistance, float occlusionScore)
    {
        bool nearActivity = activityDistance <= m_NearActivityDistance;

        if (nearActivity)
        {
            return SpawnPointRole.Front;
        }

        if (occlusionScore >= m_FlankOcclusionMin)
        {
            return SpawnPointRole.Flank;
        }

        return SpawnPointRole.Fallback;
    }

    //-----------------------------------
    // Occlusion
    //-----------------------------------
    private float EstimateOcclusion(Vector3 pos)
    {
        Vector3 origin = pos + Vector3.up * m_ProbeEyeHeight;
        int hitCount = 0;
        int rayCount = Mathf.Max(4, m_OcclusionRayCount);

        int i = 0;
        while (i < rayCount)
        {
            float angle = 360.0f * ((float)i / (float)rayCount);
            Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;

            RaycastHit hit;
            bool blocked = Physics.Raycast(origin, dir, out hit, m_OcclusionProbeLength, m_ObstacleMask, QueryTriggerInteraction.Ignore);
            if (blocked)
            {
                hitCount++;
            }

            i++;
        }

        return (float)hitCount / (float)rayCount;
    }

    //-----------------------------------
    // Clearance
    //-----------------------------------
    private bool HasEnoughClearance(Vector3 pos)
    {
        float radius = Mathf.Max(0.1f, m_ClearanceRadius);
        float height = Mathf.Max(radius * 2.0f, m_ClearanceHeight);

        Vector3 p0 = pos + Vector3.up * radius;
        Vector3 p1 = pos + Vector3.up * (height - radius);

        bool blocked = Physics.CheckCapsule(p0, p1, radius, m_ObstacleMask, QueryTriggerInteraction.Ignore);
        return !blocked;
    }

    //-----------------------------------
    // Reachability
    //-----------------------------------
    private bool IsReachableFromAnyWalkablePoint(Vector3 targetPos)
    {
        if (m_WalkableTestPoints == null || m_WalkableTestPoints.Count == 0)
        {
            return true;
        }

        NavMeshHit targetHit;
        if (!NavMesh.SamplePosition(targetPos, out targetHit, m_ReachabilitySampleDistance, NavMesh.AllAreas))
        {
            return false;
        }

        NavMeshPath path = new NavMeshPath();

        int i = 0;
        while (i < m_WalkableTestPoints.Count)
        {
            Transform t = m_WalkableTestPoints[i];
            if (t == null)
            {
                i++;
                continue;
            }

            NavMeshHit startHit;
            if (!NavMesh.SamplePosition(t.position, out startHit, m_ReachabilitySampleDistance, NavMesh.AllAreas))
            {
                i++;
                continue;
            }

            bool ok = NavMesh.CalculatePath(startHit.position, targetHit.position, NavMesh.AllAreas, path);
            if (ok && path.status == NavMeshPathStatus.PathComplete)
            {
                return true;
            }

            i++;
        }

        return false;
    }

    //-----------------------------------
    // Spline Info
    //-----------------------------------
    private bool TryGetSplineInfo(Vector3 pos, out float flowDistance, out float splineDistance)
    {
        flowDistance = 0.0f;
        splineDistance = 999999.0f;

        if (m_MainPathPoints == null || m_MainPathPoints.Count < 2)
        {
            return false;
        }

        float bestDistSqr = float.MaxValue;
        float cumulative = 0.0f;
        float bestFlow = 0.0f;

        int i = 1;
        while (i < m_MainPathPoints.Count)
        {
            Transform ta = m_MainPathPoints[i - 1];
            Transform tb = m_MainPathPoints[i];

            if (ta == null || tb == null)
            {
                i++;
                continue;
            }

            Vector3 a = ta.position;
            Vector3 b = tb.position;

            float segLen = Vector3.Distance(a, b);
            if (segLen < 0.001f)
            {
                i++;
                continue;
            }

            float t = ClosestPointTOnSegmentXZ(pos, a, b);
            Vector3 cp = Vector3.Lerp(a, b, t);

            float distSqr = FlatSqr(pos, cp);
            if (distSqr < bestDistSqr)
            {
                bestDistSqr = distSqr;
                bestFlow = cumulative + segLen * t;
            }

            cumulative += segLen;
            i++;
        }

        if (bestDistSqr == float.MaxValue)
        {
            return false;
        }

        flowDistance = bestFlow;
        splineDistance = Mathf.Sqrt(bestDistSqr);
        return true;
    }

    //-----------------------------------
    // CrystalSeeder distance
    //-----------------------------------
    private float EstimatePointDistanceToCrystalSeeders(Vector3 pos)
    {
        if (m_CrystalSeederPoints == null || m_CrystalSeederPoints.Count == 0)
        {
            return 999999.0f;
        }

        float bestDistSqr = float.MaxValue;

        int i = 0;
        while (i < m_CrystalSeederPoints.Count)
        {
            Transform t = m_CrystalSeederPoints[i];
            if (t == null)
            {
                i++;
                continue;
            }

            float distSqr = FlatSqr(pos, t.position);
            if (distSqr < bestDistSqr)
            {
                bestDistSqr = distSqr;
            }

            i++;
        }

        if (bestDistSqr == float.MaxValue)
        {
            return 999999.0f;
        }

        return Mathf.Sqrt(bestDistSqr);
    }

    private float ClosestPointTOnSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector2 pa = new Vector2(p.x - a.x, p.z - a.z);
        Vector2 ba = new Vector2(b.x - a.x, b.z - a.z);

        float denom = Vector2.Dot(ba, ba);
        if (denom < 0.0001f)
        {
            return 0.0f;
        }

        float t = Vector2.Dot(pa, ba) / denom;
        return Mathf.Clamp01(t);
    }

    //-----------------------------------
    // Nav edge
    //-----------------------------------
    private bool TryGetEdgeDistance(Vector3 navPos, out float edgeDistance)
    {
        edgeDistance = 0.0f;

        NavMeshHit edgeHit;
        if (!NavMesh.FindClosestEdge(navPos, out edgeHit, NavMesh.AllAreas))
        {
            return false;
        }

        edgeDistance = edgeHit.distance;
        return true;
    }

    //-----------------------------------
    // Sampling
    //-----------------------------------
    private Vector3 SamplePointInTriangle(Vector3 a, Vector3 b, Vector3 c, int index)
    {
        float u = Halton(index + 1, 2);
        float v = Halton(index + 1, 3);

        float su = Mathf.Sqrt(u);

        float w0 = 1.0f - su;
        float w1 = su * (1.0f - v);
        float w2 = su * v;

        return a * w0 + b * w1 + c * w2;
    }

    private float Halton(int index, int b)
    {
        float result = 0.0f;
        float f = 1.0f / (float)b;
        int i = index;

        while (i > 0)
        {
            result += f * (float)(i % b);
            i /= b;
            f /= (float)b;
        }

        return result;
    }

    //-----------------------------------
    // Root utils
    //-----------------------------------
    private void ClearRoot()
    {
        Transform root = m_Parent.Find(m_RootName);
        if (root == null)
        {
            return;
        }

        if (m_RegisterUndo)
        {
            Undo.DestroyObjectImmediate(root.gameObject);
        }
        else
        {
            DestroyImmediate(root.gameObject);
        }
    }

    private static Transform GetOrCreateRoot(Transform parent, string rootName, bool registerUndo)
    {
        Transform root = parent.Find(rootName);
        if (root != null)
        {
            return root;
        }

        GameObject go = new GameObject(rootName);
        if (registerUndo)
        {
            Undo.RegisterCreatedObjectUndo(go, "Create Spawn Root");
        }

        go.transform.SetParent(parent, true);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        return go.transform;
    }

    private static Transform GetOrCreateRoleRoot(Transform root, SpawnPointRole role, bool registerUndo)
    {
        string roleName = role.ToString();
        Transform child = root.Find(roleName);
        if (child != null)
        {
            return child;
        }

        GameObject go = new GameObject(roleName);
        if (registerUndo)
        {
            Undo.RegisterCreatedObjectUndo(go, "Create Spawn Role Root");
        }

        go.transform.SetParent(root, true);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        return go.transform;
    }

    //-----------------------------------
    // GUI utils
    //-----------------------------------
    private void DrawTransformList(ref List<Transform> list, string itemLabel)
    {
        if (list == null)
        {
            list = new List<Transform>();
        }

        int removeIndex = -1;

        int i = 0;
        while (i < list.Count)
        {
            EditorGUILayout.BeginHorizontal();
            list[i] = (Transform)EditorGUILayout.ObjectField($"{itemLabel} {i}", list[i], typeof(Transform), true);
            if (GUILayout.Button("-", GUILayout.Width(24)))
            {
                removeIndex = i;
            }
            EditorGUILayout.EndHorizontal();
            i++;
        }

        if (removeIndex >= 0 && removeIndex < list.Count)
        {
            list.RemoveAt(removeIndex);
        }

        if (GUILayout.Button($"+ Add {itemLabel}"))
        {
            list.Add(null);
        }
    }

    //-----------------------------------
    // Auto Assign
    //-----------------------------------
    private void AutoAssignDefaults(bool forceRefresh)
    {
        AutoAssignParent();

        if (m_ObstacleMask.value == 0)
        {
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            if (obstacleLayer >= 0)
            {
                m_ObstacleMask = (1 << obstacleLayer);
            }
        }

        AutoAssignMainPathPoints(forceRefresh);
        AutoAssignCrystalSeederPoints(forceRefresh);
        AutoAssignWalkableTestPoints(forceRefresh);

        if (m_LogAutoAssign)
        {
            Debug.Log(
                "[SpawnPointBaker] AutoAssign | " +
                $"SplinePts={(m_MainPathPoints != null ? m_MainPathPoints.Count : 0)} | " +
                $"CrystalSeeders={(m_CrystalSeederPoints != null ? m_CrystalSeederPoints.Count : 0)} | " +
                $"WalkablePts={(m_WalkableTestPoints != null ? m_WalkableTestPoints.Count : 0)}");
        }

        Repaint();
    }

    private void AutoAssignParent()
    {
        if (m_Parent == null)
        {
            Transform spot = FindTransformInLoadedScenesByName("SpawnPoint");
            if (spot != null)
            {
                m_Parent = spot;
            }
        }
    }

    private void AutoAssignMainPathPoints(bool forceRefresh)
    {
        if (!forceRefresh && HasAnyValidTransform(m_MainPathPoints))
        {
            return;
        }

        Transform splineRoot = FindTransformByHierarchyPathInLoadedScenes("SceneChunk/Logic/Spline");
        if (splineRoot == null)
        {
            return;
        }

        if (m_MainPathPoints == null)
        {
            m_MainPathPoints = new List<Transform>();
        }
        else
        {
            m_MainPathPoints.Clear();
        }

        int childCount = splineRoot.childCount;
        int i = 0;
        while (i < childCount)
        {
            Transform child = splineRoot.GetChild(i);
            if (child != null)
            {
                m_MainPathPoints.Add(child);
            }
            i++;
        }
    }

    private void AutoAssignCrystalSeederPoints(bool forceRefresh)
    {
        if (!forceRefresh && HasAnyValidTransform(m_CrystalSeederPoints))
        {
            return;
        }

        if (m_CrystalSeederPoints == null)
        {
            m_CrystalSeederPoints = new List<Transform>();
        }
        else
        {
            m_CrystalSeederPoints.Clear();
        }

        CrystalSeeder[] seeders = Resources.FindObjectsOfTypeAll<CrystalSeeder>();

        int i = 0;
        while (i < seeders.Length)
        {
            CrystalSeeder seeder = seeders[i];
            if (seeder != null &&
                seeder.gameObject.scene.IsValid() &&
                seeder.gameObject.scene.isLoaded)
            {
                m_CrystalSeederPoints.Add(seeder.transform);
            }

            i++;
        }
    }

    private void AutoAssignWalkableTestPoints(bool forceRefresh)
    {
        if (!forceRefresh && HasAnyValidTransform(m_WalkableTestPoints))
        {
            return;
        }

        Transform walkableRoot = FindTransformByHierarchyPathInLoadedScenes("SceneChunk/Static/WalkablePt");
        if (walkableRoot == null)
        {
            return;
        }

        if (m_WalkableTestPoints == null)
        {
            m_WalkableTestPoints = new List<Transform>();
        }
        else
        {
            m_WalkableTestPoints.Clear();
        }

        if (walkableRoot.childCount > 0)
        {
            int i = 0;
            while (i < walkableRoot.childCount)
            {
                Transform child = walkableRoot.GetChild(i);
                if (child != null)
                {
                    m_WalkableTestPoints.Add(child);
                }
                i++;
            }
        }
        else
        {
            m_WalkableTestPoints.Add(walkableRoot);
        }
    }

    //-----------------------------------
    // Find helpers
    //-----------------------------------
    private static Transform FindTransformByHierarchyPathInLoadedScenes(string hierarchyPath)
    {
        if (string.IsNullOrEmpty(hierarchyPath))
        {
            return null;
        }

        Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();

        int i = 0;
        while (i < all.Length)
        {
            Transform t = all[i];
            if (t == null)
            {
                i++;
                continue;
            }

            if (!t.gameObject.scene.IsValid() || !t.gameObject.scene.isLoaded)
            {
                i++;
                continue;
            }

            string path = GetHierarchyPath(t);
            if (path == hierarchyPath)
            {
                return t;
            }

            i++;
        }

        return null;
    }

    private static string GetHierarchyPath(Transform t)
    {
        if (t == null)
        {
            return string.Empty;
        }

        List<string> names = new List<string>();

        Transform current = t;
        while (current != null)
        {
            names.Add(current.name);
            current = current.parent;
        }

        names.Reverse();
        return string.Join("/", names);
    }

    private static bool HasAnyValidTransform(List<Transform> list)
    {
        if (list == null || list.Count == 0)
        {
            return false;
        }

        int i = 0;
        while (i < list.Count)
        {
            if (list[i] != null)
            {
                return true;
            }
            i++;
        }

        return false;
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
                {
                    return t;
                }
            }

            i++;
        }

        return null;
    }

    private static float FlatSqr(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    //-----------------------------------
    // Spatial hash
    //-----------------------------------
    private class SpatialHash
    {
        private readonly float m_CellSize;
        private readonly float m_MergeDistanceSqr;
        private readonly Dictionary<Vector2Int, List<Vector3>> m_Buckets =
            new Dictionary<Vector2Int, List<Vector3>>();

        public SpatialHash(float mergeDistance)
        {
            float d = Mathf.Max(0.1f, mergeDistance);
            m_CellSize = d;
            m_MergeDistanceSqr = d * d;
        }

        public bool TryAdd(Vector3 pos)
        {
            Vector2Int cell = ToCell(pos);

            int dx = -1;
            while (dx <= 1)
            {
                int dy = -1;
                while (dy <= 1)
                {
                    Vector2Int c = new Vector2Int(cell.x + dx, cell.y + dy);

                    List<Vector3> list;
                    if (m_Buckets.TryGetValue(c, out list))
                    {
                        int i = 0;
                        while (i < list.Count)
                        {
                            if (FlatSqr(list[i], pos) <= m_MergeDistanceSqr)
                            {
                                return false;
                            }

                            i++;
                        }
                    }

                    dy++;
                }

                dx++;
            }

            List<Vector3> bucket;
            if (!m_Buckets.TryGetValue(cell, out bucket))
            {
                bucket = new List<Vector3>(8);
                m_Buckets[cell] = bucket;
            }

            bucket.Add(pos);
            return true;
        }

        private Vector2Int ToCell(Vector3 pos)
        {
            int x = Mathf.FloorToInt(pos.x / m_CellSize);
            int y = Mathf.FloorToInt(pos.z / m_CellSize);
            return new Vector2Int(x, y);
        }
    }
}
#endif