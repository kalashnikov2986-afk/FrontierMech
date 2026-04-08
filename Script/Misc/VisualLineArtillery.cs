//-----------------------------------
// ArtilleryTrajectory
// - 使用 LineRenderer 显示炮弹轨迹预测（考虑初速度 + 自定义重力 +障碍检测）
// - 做法：在 Update 计算一系列模拟点，射线检测第一个碰撞并放置 decal
//-----------------------------------
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class VisualLineArtillery : MonoBehaviour
{
    [SerializeField] private WeaponCommon m_WeaponCommon;
    public Transform m_FirePoint;              // 发射点
    public float m_LaunchForce = 10f;          // 发射初速度
    private Vector3 m_CustomGravity = new Vector3(0, -9.81f, 0); // 自定义重力向量
    public int m_Resolution = 50;              // 轨迹点数量
    public float m_TimeStep = 0.1f;            // 模拟时间步长
    public float m_MaxSimulationTime = 5f;     // 模拟最大时长

    public LayerMask m_ObstacleLayer;          // 用于障碍检测的 LayerMask
    public GameObject m_DecalPrefab;           // 碰撞点放置的 decal 预制件
    public float m_DecalSpawnOffset = 0.01f;   // decal 偏移防止贴地穿透

    private LineRenderer m_LineRenderer;

    //-----------------------------------
    // Start：缓存 LineRenderer 组件
    //-----------------------------------
    void Start()
    {
        m_LineRenderer = GetComponent<LineRenderer>();
    }

    //-----------------------------------
    // Update：读取武器参数、计算初速度、渲染轨迹
    //-----------------------------------
    void Update()
    {
        if (m_LineRenderer == null)
        {
            m_LineRenderer = GetComponent<LineRenderer>();
            
        }
        m_LaunchForce = m_WeaponCommon.m_WeaponData.m_FiringSpeed;
        m_CustomGravity.y = m_WeaponCommon.m_WeaponData.m_CustomGravity;
        Vector3 initialVelocity = m_FirePoint.forward * m_LaunchForce;
        RenderTrajectory(initialVelocity);
    }

    //-----------------------------------
    // RenderTrajectory：按照时间步长模拟轨迹、检测障碍、绘制 LineRenderer
    //-----------------------------------
    void RenderTrajectory(Vector3 initialVelocity)
    {
        Vector3[] trajectoryPoints = new Vector3[m_Resolution];
        bool decalPlaced = false;

        for (int i = 0; i < m_Resolution; i++)
        {
            float t = i * m_TimeStep;
            if (t > m_MaxSimulationTime) break;

            Vector3 pos = CalculateTrajectoryPoint(m_FirePoint.position, initialVelocity, t);
            trajectoryPoints[i] = pos;

            if (i > 0 && !decalPlaced)
            {
                if (RaycastForCollision(trajectoryPoints[i - 1], trajectoryPoints[i]))
                {
                    decalPlaced = true;
                }
            }
        }

        m_LineRenderer.positionCount = trajectoryPoints.Length;
        m_LineRenderer.SetPositions(trajectoryPoints);
        m_LineRenderer.startWidth = 0.1f;
        m_LineRenderer.endWidth = 0.1f;
    }

    //-----------------------------------
    // CalculateTrajectoryPoint：根据起始位置、速度、时间和自定义重力计算位置
    //-----------------------------------
    Vector3 CalculateTrajectoryPoint(Vector3 startPosition, Vector3 initialVelocity, float t)
    {
        return startPosition + initialVelocity * t + 0.5f * m_CustomGravity * t * t;
    }

    //-----------------------------------
    // RaycastForCollision：在两轨迹点间做射线检测，第一个碰撞处放置 decal
    //-----------------------------------
    bool RaycastForCollision(Vector3 fromPoint, Vector3 toPoint)
    {
        RaycastHit hitInfo;

        if (Physics.Raycast(fromPoint, (toPoint - fromPoint).normalized, out hitInfo,
            Vector3.Distance(fromPoint, toPoint), m_ObstacleLayer))
        {
            PlaceDecal(hitInfo.point, hitInfo.normal);
            LevelCameraManager.Instance.SetTrajectoryPt(hitInfo.point);
            return true;
        }

        return false;
    }

    //-----------------------------------
    // PlaceDecal：在碰撞点放置 decal（带偏移、防穿透）
    //-----------------------------------
    void PlaceDecal(Vector3 hitPoint, Vector3 hitNormal)
    {
        Vector3 spawnPos = hitPoint + Vector3.up * m_DecalSpawnOffset;
        m_DecalPrefab.transform.position = spawnPos;
        m_DecalPrefab.transform.rotation = Quaternion.LookRotation(-hitNormal);
    }
}
