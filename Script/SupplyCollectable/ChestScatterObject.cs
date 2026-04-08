using System.Collections;
using UnityEngine;
//-----------------------------------
// 宝箱被打碎后的散落奖励物体抛物线(每个奖励物的脚本)
//-----------------------------------
public class ChestScatterObject : MonoBehaviour
{
    [Header("Target & Arc")]
    [SerializeField] private float m_TargetRadius = 1.2f;     // 水平散射半径
    [SerializeField] private float m_ArcHeight = 0.8f;        // 抛物线最高点
    [SerializeField] private float m_Duration = 0.65f;        // 抛射时长

    [Header("Offsets & Randomness")]
    [SerializeField] private float m_SpawnHeightOffset = 0.2f;             // 初始上抬，避免穿插
    [SerializeField] private Vector2 m_RandomDelayRange = new Vector2(0f, 0.05f); // 轻度错峰

    [Header("Ground Snap")]
    [SerializeField] private bool m_SnapToGround = true;      // 是否贴地
    [SerializeField] private float m_EndGroundYOffset = 0.02f;// 终点与地面微小离地，避免Z-fight

    private Coroutine m_PlayingRoutine;
    private Quaternion m_InitialRotation;

    //-----------------------------------
    // Pooling 安全：启用/禁用
    //-----------------------------------
    private void OnEnable()
    {
        StopPlayingIfAny();
        m_InitialRotation = transform.rotation;
    }

    private void OnDisable()
    {
        StopPlayingIfAny();
        transform.rotation = m_InitialRotation;
    }

    //-----------------------------------
    // 外部触发
    //-----------------------------------
    public void ScatterSelf()
    {
        if (m_PlayingRoutine != null) return;
        m_PlayingRoutine = StartCoroutine(PlayScatter());
    }
    //-----------------------------------
    // 核心动画：抛物线 + 贴地落点
    //-----------------------------------
    private IEnumerator PlayScatter()
    {
        // 随机极短延迟
        float delay = Mathf.Clamp(Random.Range(m_RandomDelayRange.x, m_RandomDelayRange.y), 0f, 1f);
        if (delay > 0f) yield return new WaitForSeconds(delay);
        // 起点：轻微抬高
        Vector3 startPos = transform.position + Vector3.up * m_SpawnHeightOffset;
        // 随机水平目标
        Vector2 rand2D = Random.insideUnitCircle * m_TargetRadius;
        Vector3 endPos = new Vector3(startPos.x + rand2D.x, startPos.y, startPos.z + rand2D.y);
        if (m_SnapToGround)
        {
            // 先尝试复合检测（Raycast → Ground → NavMesh）
            Vector3 snapped = Utility.GetGroundPosCompound(endPos, endPos);
            endPos = snapped;
            endPos.y += m_EndGroundYOffset; // 离地一点点，避免与地面Z-fight
        }
        // 计时与初始姿态
        float t = 0f;
        float invDur = (m_Duration <= 1e-4f) ? 0f : 1f / m_Duration;
        Quaternion rot0 = transform.rotation;
        while (t < m_Duration)
        {
            float u = (m_Duration <= 1e-4f) ? 1f : Mathf.Clamp01(t * invDur);
            Vector3 pos = Vector3.Lerp(startPos, endPos, u);
            float h = 4f * m_ArcHeight * u * (1f - u);
            pos.y = Mathf.Max(pos.y, Mathf.Lerp(startPos.y, endPos.y, u) + h);
            transform.position = pos;
            t += Time.deltaTime;
            yield return null;
        }
        // 对齐到终点（含地面贴合）
        transform.position = endPos;
        m_PlayingRoutine = null;
    }
    //-----------------------------------
    // 调试：右键触发
    //-----------------------------------
    [ContextMenu("Scatter Now")]
    private void ScatterNow() => ScatterSelf();

    //-----------------------------------
    // 安全停止
    //-----------------------------------
    private void StopPlayingIfAny()
    {
        if (m_PlayingRoutine != null)
        {
            StopCoroutine(m_PlayingRoutine);
            m_PlayingRoutine = null;
        }
    }
    //-----------------------------------
    // 选中可视化
    //-----------------------------------
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 basePos = Application.isPlaying ? transform.position : transform.position + Vector3.up * m_SpawnHeightOffset;

        // 圆形散射范围示意
        const int seg = 32;
        for (int i = 0; i < seg; i++)
        {
            float a0 = (float)i / seg * Mathf.PI * 2f;
            float a1 = (float)(i + 1) / seg * Mathf.PI * 2f;
            Vector3 p0 = basePos + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * m_TargetRadius;
            Vector3 p1 = basePos + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * m_TargetRadius;
            Gizmos.DrawLine(p0, p1);
        }
    }
}
