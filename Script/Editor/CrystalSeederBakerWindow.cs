#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

//-----------------------------------
// CrystalSeeder Baker
//-----------------------------------
public class CrystalSeederBakerWindow : EditorWindow
{
    [SerializeField] private Vector2 m_ScrollPos = Vector2.zero;
    [Header("Output")]
    [SerializeField] private Transform m_Parent;
    [SerializeField] private string m_RootName = "AutoCrystalSeeders";
    [SerializeField] private bool m_RegisterUndo = true;

    [Header("Sampling")]
    [SerializeField] private float m_Spacing = 36.0f;
    [SerializeField] private float m_NavSampleMaxDistance = 36.0f;
    [SerializeField] private float m_MergeDistance = 64.0f;

    [Header("Filters")]
    [SerializeField] private float m_KeepAwayFromNavEdge = 12.0f;
    [SerializeField] private LayerMask m_ObstacleMask;
    [SerializeField] private float m_ClearanceRadius = 36.0f;
    [SerializeField] private float m_ClearanceHeight = 2.0f;
    [SerializeField] private bool m_IgnoreTrigger = true;

    [Header("Classification")]
    [SerializeField] private List<Transform> m_MainPathPoints = new List<Transform>();
    [SerializeField] private float m_RoadsideDistance = 10.0f;
    [SerializeField] private float m_NearObstacleDistance = 6.0f;
    [SerializeField] private float m_ObstacleSearchRadius = 12.0f;

    [Header("Reachability")]
    [SerializeField] private List<Transform> m_WalkableTestPoints = new List<Transform>();
    [SerializeField] private float m_ReachabilitySampleDistance = 2.0f;

    [Header("Seeder Defaults")]
    [SerializeField] private LayerMask m_GroundLayers;
    [SerializeField] private float m_HeightOffset = 0.02f;
    [SerializeField] private float m_RaycastStartHeight = 200.0f;
    [SerializeField] private float m_MaxSlopeAngle = 60.0f;
    [SerializeField] private float m_MinSpacing = 0.0f;
    [SerializeField] private int m_MaxTriesPerCrystal = 8;
    [SerializeField] private int m_MinCount = 8;
    [SerializeField] private int m_MaxCount = 16;
    [SerializeField, Range(0f, 1f)] private float m_RateLv3 = 0f;
    [SerializeField, Range(0f, 1f)] private float m_RateLv2 = 0f;
    [SerializeField, Range(0f, 1f)] private float m_RateLv1 = 1.0f;
    [SerializeField] private bool m_SeedOnStart = false;

    [Header("Radius By Type")]
    [SerializeField] private float m_RoadsideRadiusMin = 5.0f;
    [SerializeField] private float m_RoadsideRadiusMax = 15.0f;
    [SerializeField] private float m_OpenFieldRadiusMin = 6.0f;
    [SerializeField] private float m_OpenFieldRadiusMax = 15.0f;
    [SerializeField] private float m_NearObstacleRadiusMin = 5.0f;
    [SerializeField] private float m_NearObstacleRadiusMax = 15.0f;

    [Header("Debug")]
    [SerializeField] private bool m_DebugDraw = false;
    [SerializeField] private float m_DebugDuration = 4.0f;

    [MenuItem("Tools/CrystalSeeder/Bake Crystal Seeders")]
    private static void Open()
    {
        CrystalSeederBakerWindow w = GetWindow<CrystalSeederBakerWindow>();
        w.titleContent = new GUIContent("CrystalSeeder Baker");
        w.minSize = new Vector2(560.0f, 860.0f);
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
        EditorGUILayout.LabelField("CrystalSeeder Baker", EditorStyles.boldLabel);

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
        m_IgnoreTrigger = EditorGUILayout.Toggle("Ignore Trigger", m_IgnoreTrigger);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Classification", EditorStyles.boldLabel);
        DrawTransformList(ref m_MainPathPoints, "Path Pt");
        m_RoadsideDistance = EditorGUILayout.FloatField("Roadside Distance", m_RoadsideDistance);
        m_NearObstacleDistance = EditorGUILayout.FloatField("Near Obstacle Distance", m_NearObstacleDistance);
        m_ObstacleSearchRadius = EditorGUILayout.FloatField("Obstacle Search Radius", m_ObstacleSearchRadius);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Reachability", EditorStyles.boldLabel);
        DrawTransformList(ref m_WalkableTestPoints, "Walkable Pt");
        m_ReachabilitySampleDistance = EditorGUILayout.FloatField("Reachability Sample Dist", m_ReachabilitySampleDistance);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Seeder Defaults", EditorStyles.boldLabel);
        m_GroundLayers = LayerMaskField("Ground Layers", m_GroundLayers);
        m_HeightOffset = EditorGUILayout.FloatField("Height Offset", m_HeightOffset);
        m_RaycastStartHeight = EditorGUILayout.FloatField("Raycast Start Height", m_RaycastStartHeight);
        m_MaxSlopeAngle = EditorGUILayout.FloatField("Max Slope Angle", m_MaxSlopeAngle);
        m_MinSpacing = EditorGUILayout.FloatField("Min Spacing", m_MinSpacing);
        m_MaxTriesPerCrystal = EditorGUILayout.IntField("Max Tries Per Crystal", m_MaxTriesPerCrystal);
        m_MinCount = EditorGUILayout.IntField("Min Count", m_MinCount);
        m_MaxCount = EditorGUILayout.IntField("Max Count", m_MaxCount);
        m_RateLv3 = EditorGUILayout.Slider("Rate Lv3", m_RateLv3, 0f, 1f);
        m_RateLv2 = EditorGUILayout.Slider("Rate Lv2", m_RateLv2, 0f, 1f);
        m_RateLv1 = EditorGUILayout.Slider("Rate Lv1", m_RateLv1, 0f, 1f);
        m_SeedOnStart = EditorGUILayout.Toggle("Seed On Start", m_SeedOnStart);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Radius By Type", EditorStyles.boldLabel);
        m_RoadsideRadiusMin = EditorGUILayout.FloatField("Roadside Radius Min", m_RoadsideRadiusMin);
        m_RoadsideRadiusMax = EditorGUILayout.FloatField("Roadside Radius Max", m_RoadsideRadiusMax);
        m_OpenFieldRadiusMin = EditorGUILayout.FloatField("OpenField Radius Min", m_OpenFieldRadiusMin);
        m_OpenFieldRadiusMax = EditorGUILayout.FloatField("OpenField Radius Max", m_OpenFieldRadiusMax);
        m_NearObstacleRadiusMin = EditorGUILayout.FloatField("NearObstacle Radius Min", m_NearObstacleRadiusMin);
        m_NearObstacleRadiusMax = EditorGUILayout.FloatField("NearObstacle Radius Max", m_NearObstacleRadiusMax);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Debug", EditorStyles.boldLabel);
        m_DebugDraw = EditorGUILayout.Toggle("Debug Draw", m_DebugDraw);
        m_DebugDuration = EditorGUILayout.FloatField("Debug Duration", m_DebugDuration);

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

        EditorGUILayout.Space(8);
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

        int roadsideCount = 0;
        int openFieldCount = 0;
        int nearObstacleCount = 0;

        int sampleSeed = 0;

        QueryTriggerInteraction qti = m_IgnoreTrigger ? QueryTriggerInteraction.Ignore : QueryTriggerInteraction.Collide;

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

                if (!HasEnoughClearance(navPos, qti))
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
                float mainPathDistance = 99999.0f;
                TryGetPathInfo(navPos, out flowDistance, out mainPathDistance);

                float nearestObstacleDistance = GetNearestObstacleDistance(navPos, qti);
                CrystalSeederType seederType = ClassifyType(mainPathDistance, nearestObstacleDistance);
                float radius = EvaluateRadius(seederType, mainPathDistance, nearestObstacleDistance, edgeDistance);

                CreateCrystalSeeder(
                    root,
                    navPos,
                    seederType,
                    radius);

                created++;

                if (seederType == CrystalSeederType.Roadside) roadsideCount++;
                else if (seederType == CrystalSeederType.OpenField) openFieldCount++;
                else nearObstacleCount++;

                if (m_DebugDraw)
                {
                    DebugDrawPoint(navPos, seederType, radius);
                }

                s++;
            }

            i += 3;
        }

        Debug.Log(
            "----------------------------------------\n" +
            "[CrystalSeeder Baker]\n" +
            $"Tested={tested}\n" +
            $"Created={created}\n" +
            $"Roadside={roadsideCount}\n" +
            $"OpenField={openFieldCount}\n" +
            $"NearObstacle={nearObstacleCount}\n" +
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
    private void CreateCrystalSeeder(
        Transform root,
        Vector3 position,
        CrystalSeederType seederType,
        float radius)
    {
        Transform typeRoot = GetOrCreateTypeRoot(root, seederType, m_RegisterUndo);

        GameObject go = new GameObject($"CrystalSeeder_{seederType}_{typeRoot.childCount}");
        if (m_RegisterUndo)
        {
            Undo.RegisterCreatedObjectUndo(go, "Create CrystalSeeder");
        }

        go.transform.SetParent(typeRoot, true);
        go.transform.position = position;
        go.transform.rotation = Quaternion.identity;

        CrystalSeeder seeder = go.AddComponent<CrystalSeeder>();

        Undo.RecordObject(seeder, "Setup CrystalSeeder");

        seeder.SetSeederType(seederType);

        seeder.m_Radius = radius;
        seeder.m_MinCount = m_MinCount;
        seeder.m_MaxCount = m_MaxCount;

        seeder.m_RateLv3 = m_RateLv3;
        seeder.m_RateLv2 = m_RateLv2;
        seeder.m_RateLv1 = m_RateLv1;

        seeder.m_GroundLayers = m_GroundLayers;
        seeder.m_HeightOffset = m_HeightOffset;
        seeder.m_RaycastStartHeight = m_RaycastStartHeight;
        seeder.m_MaxSlopeAngle = m_MaxSlopeAngle;
        seeder.m_MinSpacing = m_MinSpacing;
        seeder.m_MaxTriesPerCrystal = m_MaxTriesPerCrystal;

        EditorUtility.SetDirty(seeder);
    }

    //-----------------------------------
    // Classification
    //-----------------------------------
    private CrystalSeederType ClassifyType(float mainPathDistance, float nearestObstacleDistance)
    {
        if (mainPathDistance <= m_RoadsideDistance)
        {
            return CrystalSeederType.Roadside;
        }

        if (nearestObstacleDistance <= m_NearObstacleDistance)
        {
            return CrystalSeederType.NearObstacle;
        }

        return CrystalSeederType.OpenField;
    }

    //-----------------------------------
    // Radius
    //-----------------------------------
    private float EvaluateRadius(
        CrystalSeederType seederType,
        float mainPathDistance,
        float nearestObstacleDistance,
        float edgeDistance)
    {
        if (seederType == CrystalSeederType.Roadside)
        {
            float pathT = Mathf.Clamp01(mainPathDistance / Mathf.Max(0.01f, m_RoadsideDistance));
            float openT = Mathf.Clamp01(nearestObstacleDistance / Mathf.Max(0.01f, m_ObstacleSearchRadius));
            float edgeT = Mathf.Clamp01(edgeDistance / 4.0f);

            float t = 0.15f + openT * 0.45f + edgeT * 0.25f + pathT * 0.15f;
            t = Mathf.Clamp01(t);

            return Mathf.Lerp(m_RoadsideRadiusMin, m_RoadsideRadiusMax, t);
        }

        if (seederType == CrystalSeederType.NearObstacle)
        {
            float obstacleT = Mathf.Clamp01(nearestObstacleDistance / Mathf.Max(0.01f, m_NearObstacleDistance));
            float edgeT = Mathf.Clamp01(edgeDistance / 3.0f);

            float t = obstacleT * 0.7f + edgeT * 0.3f;
            t = Mathf.Clamp01(t);

            return Mathf.Lerp(m_NearObstacleRadiusMin, m_NearObstacleRadiusMax, t);
        }

        float opennessT = Mathf.Clamp01(nearestObstacleDistance / Mathf.Max(0.01f, m_ObstacleSearchRadius));
        float edgeOpenT = Mathf.Clamp01(edgeDistance / 5.0f);

        float openScore = opennessT * 0.65f + edgeOpenT * 0.35f;
        openScore = Mathf.Clamp01(openScore);

        return Mathf.Lerp(m_OpenFieldRadiusMin, m_OpenFieldRadiusMax, openScore);
    }

    //-----------------------------------
    // Nearest obstacle
    //-----------------------------------
    private float GetNearestObstacleDistance(Vector3 pos, QueryTriggerInteraction qti)
    {
        float searchRadius = Mathf.Max(0.1f, m_ObstacleSearchRadius);
        Collider[] hits = Physics.OverlapSphere(pos, searchRadius, m_ObstacleMask, qti);

        if (hits == null || hits.Length == 0)
        {
            return 99999.0f;
        }

        float best = 99999.0f;

        int i = 0;
        while (i < hits.Length)
        {
            Collider c = hits[i];
            if (c == null)
            {
                i++;
                continue;
            }

            Vector3 cp = c.ClosestPoint(pos);
            float dist = Vector3.Distance(cp, pos);
            if (dist < best)
            {
                best = dist;
            }

            i++;
        }

        return best;
    }

    //-----------------------------------
    // Clearance
    //-----------------------------------
    private bool HasEnoughClearance(Vector3 pos, QueryTriggerInteraction qti)
    {
        float radius = Mathf.Max(0.1f, m_ClearanceRadius);
        float height = Mathf.Max(radius * 2.0f, m_ClearanceHeight);

        Vector3 p0 = pos + Vector3.up * radius;
        Vector3 p1 = pos + Vector3.up * (height - radius);

        bool blocked = Physics.CheckCapsule(p0, p1, radius, m_ObstacleMask, qti);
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
    // Main path info
    //-----------------------------------
    private bool TryGetPathInfo(Vector3 pos, out float flowDistance, out float mainPathDistance)
    {
        flowDistance = 0.0f;
        mainPathDistance = 99999.0f;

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
        mainPathDistance = Mathf.Sqrt(bestDistSqr);
        return true;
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
    // Auto assign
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

        if (m_GroundLayers.value == 0)
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            m_GroundLayers = (1 << groundLayer);
        }

        AutoAssignMainPathPoints(forceRefresh);
        AutoAssignWalkableTestPoints(forceRefresh);

        Repaint();
    }

    private void AutoAssignParent()
    {
        if (m_Parent == null)
        {
            Transform root = FindTransformInLoadedScenesByName("CrystalSeeder");
            if (root != null)
            {
                m_Parent = root;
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

        int i = 0;
        while (i < splineRoot.childCount)
        {
            Transform child = splineRoot.GetChild(i);
            if (child != null)
            {
                m_MainPathPoints.Add(child);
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
    // Root utils
    //-----------------------------------
    private void ClearRoot()
    {
        if (m_Parent == null)
        {
            return;
        }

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
            Undo.RegisterCreatedObjectUndo(go, "Create CrystalSeeder Root");
        }

        go.transform.SetParent(parent, true);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        return go.transform;
    }

    private static Transform GetOrCreateTypeRoot(Transform root, CrystalSeederType type, bool registerUndo)
    {
        string typeName = type.ToString();
        Transform child = root.Find(typeName);
        if (child != null)
        {
            return child;
        }

        GameObject go = new GameObject(typeName);
        if (registerUndo)
        {
            Undo.RegisterCreatedObjectUndo(go, "Create CrystalSeeder Type Root");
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
    // Scene find utils
    //-----------------------------------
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

    //-----------------------------------
    // Debug
    //-----------------------------------
    private void DebugDrawPoint(Vector3 pos, CrystalSeederType type, float radius)
    {
        Color c = Color.white;

        if (type == CrystalSeederType.Roadside)
        {
            c = new Color(0.25f, 0.9f, 1.0f);
        }
        else if (type == CrystalSeederType.OpenField)
        {
            c = new Color(0.35f, 1.0f, 0.35f);
        }
        else if (type == CrystalSeederType.NearObstacle)
        {
            c = new Color(1.0f, 0.75f, 0.2f);
        }

        Debug.DrawRay(pos + Vector3.up * 0.1f, Vector3.up * 1.0f, c, m_DebugDuration);
#if UNITY_EDITOR
        Handles.color = c;
        Handles.DrawWireDisc(pos, Vector3.up, radius);
#endif
    }

    //-----------------------------------
    // Common utils
    //-----------------------------------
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