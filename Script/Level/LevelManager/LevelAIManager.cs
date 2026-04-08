using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LevelAIManager
// - 分批调度AI的Update，平滑分摊到多帧执行，减少卡顿
// - 维护AI注册表与“本轮待更新列表”，按时间片推进更新进度
//-----------------------------------
public class LevelAIManager : MonoBehaviour
{
    public static LevelAIManager Instance { get; private set; }

    // batch ai update
    [SerializeField] private float m_UpdateInterval = 0.5f; // 每个批次的时间片（秒）

    private List<PawnAISystem> m_AISystems = new List<PawnAISystem>();          // 已注册AI
    private List<PawnAISystem> m_BatchAISystems = new List<PawnAISystem>();     // 当前批次待更新的快照
    private float m_TimeSinceLastUpdate = 0.0f;                                  // 距离上次批次的时间
    private int m_NextFrameIndex = 0;                                            // 本批次的推进下标

    //-----------------------------------
    // Awake
    // - 单例初始化；重复对象直接销毁，避免多次Initialize叠加
    //-----------------------------------
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }

    //-----------------------------------
    // Initialize
    // - 清空并重置内部状态
    //-----------------------------------
    protected void Initialize()
    {
        m_AISystems.Clear();
        m_BatchAISystems.Clear();
        m_TimeSinceLastUpdate = 0.0f;
        m_NextFrameIndex = 0;
        // m_UpdateInterval 由序列化字段决定，默认0.5s
    }

    //-----------------------------------
    // RegisterAI
    // - 注册AI到管理器
    //-----------------------------------
    public void RegisterAI(PawnAISystem aiSystem)
    {
        if (aiSystem == null)
        {
            return;
        }

        if (!m_AISystems.Contains(aiSystem))
        {
            m_AISystems.Add(aiSystem);
            // 本轮批次的快照下帧会重建，这里无需立即改动 m_BatchAISystems
        }
    }

    //-----------------------------------
    // UnregisterAI
    // - 反注册AI，清理两个列表中的引用
    //-----------------------------------
    public void UnregisterAI(PawnAISystem aiSystem)
    {
        if (aiSystem == null)
        {
            return;
        }

        m_AISystems.Remove(aiSystem);

        // BUGFIX: 同步从当前批次列表移除，避免下标越界
        int idx = m_BatchAISystems.IndexOf(aiSystem);
        if (idx >= 0)
        {
            m_BatchAISystems.RemoveAt(idx);
            // 若移除位置在推进下标之前，回退推进下标
            if (idx < m_NextFrameIndex)
            {
                m_NextFrameIndex = Mathf.Max(0, m_NextFrameIndex - 1);
            }
        }
    }

    //-----------------------------------
    // Update
    // - 驱动分批更新：到达时间片末尾时收尾上一批并刷新下一批快照；
    //   在时间片内按比例推进本批次的更新下标
    //-----------------------------------
    private void Update()
    {
        if (GameMain.Instance != null && GameMain.Instance.IsPauseGame())
        {
            return;
        }
        if (LevelCombatLevelManager.Instance != null &&
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != CombatLevelPhase.Phase.GamePlayPhase)
        {
            return;
        }

        m_TimeSinceLastUpdate += Time.deltaTime;

        // 到达或超过一个完整时间片：先把上一批剩余的尾巴补完，然后开始新一批
        if (m_TimeSinceLastUpdate >= m_UpdateInterval && m_UpdateInterval > 0.0f)
        {
            // 收尾：把上一批未更新的AI补完
            if (m_BatchAISystems.Count > 0)
            {
                // BUGFIX: 边界保护
                m_NextFrameIndex = Mathf.Clamp(m_NextFrameIndex, 0, m_BatchAISystems.Count);
                for (int i = m_NextFrameIndex; i < m_BatchAISystems.Count; ++i)
                {
                    PawnAISystem ai = m_BatchAISystems[i];
                    if (ai != null && ai.IsEnableSubSystem())
                    {
                        ai.UpdateAI();
                    }
                }
            }

            // 归一化时间：保留超出的余量（等价于取模）
            m_TimeSinceLastUpdate %= m_UpdateInterval;

            // 刷新新一批快照
            m_BatchAISystems.Clear();
            if (m_AISystems.Count > 0)
            {
                m_BatchAISystems.AddRange(m_AISystems);
            }
            m_NextFrameIndex = 0;
        }

        // 在当前时间片内部，按比例推进到 EndIndex
        if (m_BatchAISystems.Count > 0 && m_UpdateInterval > 0.0f)
        {
            // BUGFIX: 边界保护
            m_NextFrameIndex = Mathf.Clamp(m_NextFrameIndex, 0, m_BatchAISystems.Count);

            int endIndex = (int)((m_TimeSinceLastUpdate / m_UpdateInterval) * m_BatchAISystems.Count);
            endIndex = Mathf.Clamp(endIndex, 0, m_BatchAISystems.Count);

            for (int i = m_NextFrameIndex; i < endIndex; ++i)
            {
                PawnAISystem ai = m_BatchAISystems[i];
                if (ai != null && ai.IsEnableSubSystem())
                {
                    ai.UpdateAI();
                }
            }
            m_NextFrameIndex = endIndex;
        }
    }

    //-----------------------------------
    // IsTargetVisible (UnitCore版)
    // - 判断观测者是否能看见目标：距离、视角夹角、射线遮挡
    //-----------------------------------
    public bool IsTargetVisible(UnitCore spotter, UnitCore target, float viewDistance, Vector3 spotterForward, float viewAngle)
    {
        return IsTargetVisible(
            spotter.transform.position, spotter.GetLocalVisual().y,
            target.transform.position, target.GetLocalCenter().y,
            viewDistance, spotterForward, viewAngle
        );
    }

    //-----------------------------------
    // IsTargetVisible (原始参数版)
    // - 输入观测者/目标位置与“眼高”，FOV与最大距离；用射线检测是否被障碍层遮挡
    //-----------------------------------
    public bool IsTargetVisible(
        Vector3 spotterPos, float spotterHeight,
        Vector3 targetPos, float targetHeight,
        float viewDistance, Vector3 spotterForward, float viewAngle)
    {
        Vector3 spotterEye = spotterPos + new Vector3(0.0f, spotterHeight, 0.0f);
        Vector3 targetEye = targetPos + new Vector3(0.0f, targetHeight, 0.0f);

        Vector3 directionToTarget = (targetEye - spotterEye).normalized;
        float distanceToTarget = Vector3.Distance(spotterEye, targetEye);

        if (viewDistance > 0.0f && distanceToTarget > viewDistance)
        {
            return false;
        }

        // 有视角限制：需同时满足夹角与无遮挡
        if (viewAngle > 0.0f)
        {
            bool inView = Vector3.Angle(spotterForward, directionToTarget) < (viewAngle * 0.5f);
            if (inView && !Physics.Raycast(spotterEye, directionToTarget, distanceToTarget, GameConstants.ObstacleLayerMask))
            {
                return true;
            }
        }
        else
        {
            // 无视角限制：仅检测遮挡
            if (!Physics.Raycast(spotterEye, directionToTarget, distanceToTarget, GameConstants.ObstacleLayerMask))
            {
                return true;
            }
        }

        return false;
    }
}
