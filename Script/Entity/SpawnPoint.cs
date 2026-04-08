using UnityEditor;
using UnityEngine;

//-----------------------------------
// 生成点类别
//-----------------------------------
public enum SpawnPointRole
{
    Front = 0,
    Flank = 2,
    Fallback = 3,
}

//-----------------------------------
// 静态敌人生成点
//-----------------------------------
public class SpawnPoint : MonoBehaviour, IStaticSpatialObject
{
    [Header("Static Spatial")]
    [SerializeField] private float m_QueryRadius = 1.0f;

    [Header("Baked Data")]
    [SerializeField] private SpawnPointRole m_Role = SpawnPointRole.Front;
    [SerializeField] private float m_FlowDistance = 0.0f;
    [SerializeField] private float m_MainPathDistance = 0.0f;
    [SerializeField] private float m_NavEdgeDistance = 0.0f;
    [SerializeField, Range(0.0f, 1.0f)] private float m_OcclusionScore = 0.0f;

    [Header("Runtime")]
    [SerializeField] private float m_NextAvailableTime = 0.0f;
    [SerializeField] private float m_NextWanderAvailableTime = 0.0f;    // 新增

    public Vector2Int? CurrentCell { get; set; }

    protected void OnEnable()
    {
        if (SpawnPointManager.Instance != null)
        {
            SpawnPointManager.Instance.RegisterObject(this);
        }
        else
        {
            Debug.LogWarning(name + " not found SpawnPointManager.");
        }
    }

    protected void OnDisable()
    {
        if (SpawnPointManager.Instance != null)
        {
            SpawnPointManager.Instance.UnregisterObject(this);
        }

        CurrentCell = null;
    }

    public Vector3 GetSpatialPosition()
    {
        return transform.position;
    }

    public float GetQueryRadius()
    {
        return m_QueryRadius;
    }

    public SpawnPointRole GetRole()
    {
        return m_Role;
    }

    public float GetFlowDistance()
    {
        return m_FlowDistance;
    }

    public float GetMainPathDistance()
    {
        return m_MainPathDistance;
    }

    public float GetNavEdgeDistance()
    {
        return m_NavEdgeDistance;
    }

    public float GetOcclusionScore()
    {
        return m_OcclusionScore;
    }

    public bool IsAvailableForThreat(SpawnThreatKind threatKind)
    {
        if (threatKind == SpawnThreatKind.Wanderers)
        {
            return Time.time >= m_NextWanderAvailableTime;
        }

        return Time.time >= m_NextAvailableTime;
    }

    public void MarkUsedForThreat(SpawnThreatKind threatKind, float cooldownSeconds)
    {
        float nextTime = Time.time + Mathf.Max(0.0f, cooldownSeconds);

        if (threatKind == SpawnThreatKind.Wanderers)
        {
            m_NextWanderAvailableTime = nextTime;
            return;
        }

        m_NextAvailableTime = nextTime;
    }

    public void ApplyBakedData(
        SpawnPointRole role,
        float flowDistance,
        float mainPathDistance,
        float navEdgeDistance,
        float occlusionScore,
        float queryRadius)
    {
        m_Role = role;
        m_FlowDistance = flowDistance;
        m_MainPathDistance = mainPathDistance;
        m_NavEdgeDistance = navEdgeDistance;
        m_OcclusionScore = Mathf.Clamp01(occlusionScore);
        m_QueryRadius = Mathf.Max(0.1f, queryRadius);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Vector3 basePos = transform.position + Vector3.up * 0.25f;

        Color c = GetRoleColor(m_Role);
        Gizmos.color = c;
        Gizmos.DrawSphere(basePos, 2.00f);

        DrawCooldownLabels(basePos);
    }

    private void DrawCooldownLabels(Vector3 basePos)
    {
        float handleSize = HandleUtility.GetHandleSize(basePos);
        Vector3 labelPos = basePos + Vector3.up * (handleSize * 1.2f);

        GUIStyle style = new GUIStyle(EditorStyles.boldLabel);
        style.alignment = TextAnchor.MiddleLeft;
        style.fontSize = 12;
        style.normal.textColor = Color.white;

        string labelText = BuildCooldownLabelText();
        Handles.Label(labelPos, labelText, style);
    }

    private string BuildCooldownLabelText()
    {
        if (!Application.isPlaying)
        {
            return "N: -\nW: -";
        }

        float normalRemain = GetRemainSeconds(m_NextAvailableTime);
        float wanderRemain = GetRemainSeconds(m_NextWanderAvailableTime);

        return "N: " + FormatRemainSeconds(normalRemain) + "\n"
             + "W: " + FormatRemainSeconds(wanderRemain);
    }

    private float GetRemainSeconds(float nextAvailableTime)
    {
        return Mathf.Max(0.0f, nextAvailableTime - Time.time);
    }

    private string FormatRemainSeconds(float seconds)
    {
        if (seconds <= 0.0f)
        {
            return "Ready";
        }

        return seconds.ToString("F1") + "s";
    }

    private static Color GetRoleColor(SpawnPointRole role)
    {
        if (role == SpawnPointRole.Front) return new Color(0.25f, 0.85f, 1.0f);
        if (role == SpawnPointRole.Flank) return new Color(0.4f, 1.0f, 0.35f);
        return new Color(1.0f, 0.35f, 0.35f);
    }
#endif
}