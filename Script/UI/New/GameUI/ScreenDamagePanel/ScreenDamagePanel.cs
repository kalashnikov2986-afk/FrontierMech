using UnityEngine;
using System.Collections.Generic;

//-----------------------------------
// ScreenDamagePanel
// - 统一管理：
//   1. 方向受击指示器
//   2. 3路闪烁效果（护盾破损 / 生命减少 / 生命增加）
//   3. 敌人靠近提示器（另一套 prefab + pooling）
// - 敌人靠近提示器不负责搜集敌人，只负责显示
//-----------------------------------
public class ScreenDamagePanel : GenericPanelBase
{
    //-----------------------------------
    // 常量
    //-----------------------------------
    private const float k_Epsilon = 0.0001f;

    //-----------------------------------
    // 闪烁（Flasher）
    //-----------------------------------
    [Header("Flashers")]
    [SerializeField] private List<ScreenDamageFlasher> m_ShieldBreakFlashers;
    [SerializeField] private List<ScreenDamageFlasher> m_HpDecreaseFlashers;
    [SerializeField] private List<ScreenDamageFlasher> m_HpIncreaseFlashers;
    [SerializeField] private bool m_UseUnscaledTime = true;

    //-----------------------------------
    // 方向受击指示器
    //-----------------------------------
    [Header("Hit Indicator")]
    [SerializeField] private RectTransform m_HitIndicatorContainer;
    [SerializeField] private GameObject m_HitIndicatorPrefab;
    [SerializeField, Range(1, 32)] private int m_IndicatorPoolSize = 8;
    [SerializeField, Range(0.1f, 5f)] private float m_IndicatorFadeDuration = 1.0f;
    [SerializeField] private bool m_RecycleOldestWhenPoolFull = true;

    private readonly List<ScreenDamageHitIndicator> m_IndicatorPool = new List<ScreenDamageHitIndicator>();
    private int m_LastActivatedIndex = -1;

    //-----------------------------------
    // 敌人靠近提示器
    //-----------------------------------
    [Header("Enemy Proximity Indicator")]
    [SerializeField] private RectTransform m_EnemyProximityIndicatorContainer;
    [SerializeField] private GameObject m_EnemyProximityIndicatorPrefab;
    [SerializeField, Range(1, 64)] private int m_EnemyProximityPoolSize = 16;
    [SerializeField] private bool m_RecycleOldestEnemyWhenPoolFull = true;

    [Header("Enemy Proximity Alpha By Distance")]
    [SerializeField, Min(0.01f)] private float m_EnemyNearDistance = 3.0f;   // 小于等于此距离时，alpha 接近最大
    [SerializeField, Min(0.01f)] private float m_EnemyFarDistance = 20.0f;   // 大于等于此距离时，alpha 接近最小或隐藏
    [SerializeField, Range(0f, 1f)] private float m_EnemyNearAlpha = 1.0f;
    [SerializeField, Range(0f, 1f)] private float m_EnemyFarAlpha = 0.15f;
    [SerializeField] private bool m_HideEnemyIndicatorWhenTooFar = true;

    private readonly List<ScreenEnemyProximityIndicator> m_EnemyProximityPool = new List<ScreenEnemyProximityIndicator>();
    private int m_EnemyBatchCursor = 0;
    private int m_LastEnemyActivatedIndex = -1;
    private bool m_EnemyBatchActive = false;

    //-----------------------------------
    // 冷却设置
    //-----------------------------------
    [Header("Cooldown")]
    [SerializeField, Range(0f, 5f)] private float m_HPCooldown = 0.5f;
    [SerializeField, Range(0f, 5f)] private float m_ShieldCooldown = 0.5f;
    [SerializeField, Range(0f, 5f)] private float m_HpDecCooldown = 0.2f;
    [SerializeField, Range(0f, 5f)] private float m_HpIncCooldown = 0.2f;

    [SerializeField] private float m_CurHPCooldown = 0f;
    [SerializeField] private float m_CurShieldCooldown = 0f;
    [SerializeField] private float m_CurHpDecCooldown = 0f;
    [SerializeField] private float m_CurHpIncCooldown = 0f;

    //-----------------------------------
    // 生命周期
    //-----------------------------------
    protected override void Awake()
    {
        base.Awake();

        for (int i = 0; i < m_ShieldBreakFlashers.Count; ++i)
        {
            m_ShieldBreakFlashers[i].SetUnscaled(m_UseUnscaledTime);
        }
        for (int i = 0; i < m_HpDecreaseFlashers.Count; ++i)
        {
            m_HpDecreaseFlashers[i].SetUnscaled(m_UseUnscaledTime);
        }
        for (int i = 0; i < m_HpIncreaseFlashers.Count; ++i)
        {
            m_HpIncreaseFlashers[i].SetUnscaled(m_UseUnscaledTime);
        }

        if (m_HitIndicatorContainer == null)
        {
            Debug.LogWarning("[ScreenDamagePanel] m_HitIndicatorContainer 未设置，将无法实例化受击方向指示器。", this);
        }
        if (m_HitIndicatorPrefab == null)
        {
            Debug.LogWarning("[ScreenDamagePanel] m_HitIndicatorPrefab 未设置，将无法实例化受击方向指示器。", this);
        }

        if (m_EnemyProximityIndicatorContainer == null)
        {
            Debug.LogWarning("[ScreenDamagePanel] m_EnemyProximityIndicatorContainer 未设置，将无法实例化敌人靠近提示器。", this);
        }
        if (m_EnemyProximityIndicatorPrefab == null)
        {
            Debug.LogWarning("[ScreenDamagePanel] m_EnemyProximityIndicatorPrefab 未设置，将无法实例化敌人靠近提示器。", this);
        }

        InitHitIndicatorPool();
        InitEnemyProximityPool();
    }

    private void Update()
    {
        float dt = m_UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        if (m_CurShieldCooldown > 0f) m_CurShieldCooldown = Mathf.Max(0f, m_CurShieldCooldown - dt);
        if (m_CurHPCooldown > 0f) m_CurHPCooldown = Mathf.Max(0f, m_CurHPCooldown - dt);
        if (m_CurHpDecCooldown > 0f) m_CurHpDecCooldown = Mathf.Max(0f, m_CurHpDecCooldown - dt);
        if (m_CurHpIncCooldown > 0f) m_CurHpIncCooldown = Mathf.Max(0f, m_CurHpIncCooldown - dt);

        for (int i = 0; i < m_IndicatorPool.Count; i++)
        {
            m_IndicatorPool[i].Tick(dt);
        }
    }

    //-----------------------------------
    // 外部接口：护盾破损闪烁
    //-----------------------------------
    public void PlayShieldBreak()
    {
        if (GlobalInputManager.Instance != null)
        {
            GlobalInputManager.Instance.Vibrate(0.2f, 0.3f, 0.15f);
        }

        if (m_CurShieldCooldown <= 0f)
        {
            m_CurShieldCooldown = m_ShieldCooldown;

            for (int i = 0; i < m_ShieldBreakFlashers.Count; i++)
            {
                m_ShieldBreakFlashers[i].PlayFlash();
            }

            if (GlobalAudioManager.Instance != null)
            {
                GlobalAudioManager.Instance.PlayAudioByName("ShieldBreak");
            }
        }
    }

    //-----------------------------------
    // 外部接口：生命值减少闪烁
    //-----------------------------------
    public void PlayHpDecrease()
    {
        if (m_CurHpDecCooldown <= 0f)
        {
            m_CurHpDecCooldown = m_HpDecCooldown;

            for (int i = 0; i < m_HpDecreaseFlashers.Count; i++)
            {
                m_HpDecreaseFlashers[i].PlayFlash();
            }
        }
    }

    //-----------------------------------
    // 外部接口：生命值增加闪烁
    //-----------------------------------
    public void PlayHpIncrease()
    {
        if (m_CurHpIncCooldown <= 0f)
        {
            m_CurHpIncCooldown = m_HpIncCooldown;

            for (int i = 0; i < m_HpIncreaseFlashers.Count; i++)
            {
                m_HpIncreaseFlashers[i].PlayFlash();
            }
        }
    }

    //-----------------------------------
    // 外部接口：根据“世界位置”播放受击方向指示
    //-----------------------------------
    public void PlayHit(Vector3 attackerWorldPos, Vector3 playerWorldPos, Vector3 playerForward)
    {
        if (GlobalInputManager.Instance != null)
        {
            GlobalInputManager.Instance.Vibrate(0.7f, 0.6f, 0.4f);
        }

        if (m_CurHPCooldown <= 0f)
        {
            m_CurHPCooldown = m_HPCooldown;

            Vector3 dir = attackerWorldPos - playerWorldPos;
            dir.y = 0f;

            float angle = 0f;
            if (dir.sqrMagnitude > k_Epsilon)
            {
                dir.Normalize();
                angle = Vector3.SignedAngle(playerForward, dir, Vector3.up);
            }

            ActivateOneIndicator(angle);
        }
    }

    //-----------------------------------
    // 外部接口（重载）：直接给角度
    //-----------------------------------
    public void PlayHitAngle(float angleDegree)
    {
        if (GlobalInputManager.Instance != null)
        {
            GlobalInputManager.Instance.Vibrate(0.7f, 0.6f, 0.4f);
        }

        if (m_CurHPCooldown <= 0f)
        {
            m_CurHPCooldown = m_HPCooldown;
            ActivateOneIndicator(angleDegree);
        }
    }

    //-----------------------------------
    // 敌人靠近提示：批次开始
    // - 建议外部每帧调用一次 Begin，再 Push 多个敌人，最后 End
    //-----------------------------------
    public void BeginEnemyProximityBatch()
    {
        m_EnemyBatchCursor = 0;
        m_EnemyBatchActive = true;
    }

    //-----------------------------------
    // 敌人靠近提示：推入一个敌人（世界坐标）
    //-----------------------------------
    public void PushEnemyProximity(Vector3 enemyWorldPos, Vector3 playerWorldPos, Vector3 playerForward)
    {
        if (!m_EnemyBatchActive)
        {
            BeginEnemyProximityBatch();
        }

        Vector3 dir = enemyWorldPos - playerWorldPos;
        dir.y = 0f;

        float sqrDist = dir.sqrMagnitude;
        if (sqrDist <= k_Epsilon)
        {
            return;
        }

        float distance = Mathf.Sqrt(sqrDist);
        float alpha = EvaluateEnemyProximityAlpha(distance);

        if (alpha <= 0f)
        {
            return;
        }

        dir.Normalize();
        float angle = Vector3.SignedAngle(playerForward, dir, Vector3.up);

        PushEnemyProximityAngleAlpha(angle, alpha);
    }

    //-----------------------------------
    // 敌人靠近提示：直接推入角度 + 距离
    //-----------------------------------
    public void PushEnemyProximityAngleDistance(float angleDegree, float distance)
    {
        if (!m_EnemyBatchActive)
        {
            BeginEnemyProximityBatch();
        }

        float alpha = EvaluateEnemyProximityAlpha(distance);
        if (alpha <= 0f)
        {
            return;
        }

        PushEnemyProximityAngleAlpha(angleDegree, alpha);
    }

    //-----------------------------------
    // 敌人靠近提示：直接推入角度 + alpha
    //-----------------------------------
    public void PushEnemyProximityAngleAlpha(float angleDegree, float alpha)
    {
        ScreenEnemyProximityIndicator indicator = AcquireEnemyProximityIndicator();
        if (indicator == null)
        {
            return;
        }

        indicator.Show(angleDegree, alpha);
    }

    //-----------------------------------
    // 敌人靠近提示：批次结束
    // - 隐藏本帧未使用的剩余池对象
    //-----------------------------------
    public void EndEnemyProximityBatch()
    {
        for (int i = m_EnemyBatchCursor; i < m_EnemyProximityPool.Count; i++)
        {
            m_EnemyProximityPool[i].HideImmediate();
        }

        m_EnemyBatchActive = false;
    }

    //-----------------------------------
    // 敌人靠近提示：清空全部
    //-----------------------------------
    public void ClearEnemyProximityIndicators()
    {
        for (int i = 0; i < m_EnemyProximityPool.Count; i++)
        {
            m_EnemyProximityPool[i].HideImmediate();
        }

        m_EnemyBatchCursor = 0;
        m_EnemyBatchActive = false;
    }

    //-----------------------------------
    // 私有：初始化受击方向指示器池
    //-----------------------------------
    private void InitHitIndicatorPool()
    {
        if (m_HitIndicatorContainer == null || m_HitIndicatorPrefab == null)
        {
            return;
        }

        m_IndicatorPool.Clear();

        for (int i = 0; i < m_IndicatorPoolSize; i++)
        {
            GameObject obj = Instantiate(m_HitIndicatorPrefab, m_HitIndicatorContainer);
            ScreenDamageHitIndicator indicator = obj.GetComponent<ScreenDamageHitIndicator>();

            if (indicator == null)
            {
                Debug.LogWarning("[ScreenDamagePanel] 预制体未挂 ScreenDamageHitIndicator 组件。", this);
                continue;
            }

            m_IndicatorPool.Add(indicator);
        }

        m_LastActivatedIndex = -1;
    }

    //-----------------------------------
    // 私有：初始化敌人靠近提示器池
    //-----------------------------------
    private void InitEnemyProximityPool()
    {
        if (m_EnemyProximityIndicatorContainer == null || m_EnemyProximityIndicatorPrefab == null)
        {
            return;
        }

        m_EnemyProximityPool.Clear();

        for (int i = 0; i < m_EnemyProximityPoolSize; i++)
        {
            GameObject obj = Instantiate(m_EnemyProximityIndicatorPrefab, m_EnemyProximityIndicatorContainer);
            ScreenEnemyProximityIndicator indicator = obj.GetComponent<ScreenEnemyProximityIndicator>();

            if (indicator == null)
            {
                Debug.LogWarning("[ScreenDamagePanel] 预制体未挂 ScreenEnemyProximityIndicator 组件。", this);
                continue;
            }

            m_EnemyProximityPool.Add(indicator);
        }

        m_EnemyBatchCursor = 0;
        m_LastEnemyActivatedIndex = -1;
        m_EnemyBatchActive = false;
    }

    //-----------------------------------
    // 私有：激活一个受击方向指示器
    //-----------------------------------
    private void ActivateOneIndicator(float angle)
    {
        if (m_IndicatorPool.Count == 0)
        {
            return;
        }

        for (int i = 0; i < m_IndicatorPool.Count; i++)
        {
            if (!m_IndicatorPool[i].IsActive)
            {
                m_IndicatorPool[i].Activate(angle, m_IndicatorFadeDuration);
                m_LastActivatedIndex = i;
                return;
            }
        }

        if (m_RecycleOldestWhenPoolFull)
        {
            int idx = (m_LastActivatedIndex + 1) % m_IndicatorPool.Count;
            m_IndicatorPool[idx].ForceRestart(angle, m_IndicatorFadeDuration);
            m_LastActivatedIndex = idx;
        }
    }

    //-----------------------------------
    // 私有：获取一个敌人靠近提示器
    // - 批次内按顺序复用
    // - 若超池上限，可回收最旧项
    //-----------------------------------
    private ScreenEnemyProximityIndicator AcquireEnemyProximityIndicator()
    {
        if (m_EnemyProximityPool.Count == 0)
        {
            return null;
        }

        if (m_EnemyBatchCursor < m_EnemyProximityPool.Count)
        {
            int index = m_EnemyBatchCursor;
            m_EnemyBatchCursor++;
            m_LastEnemyActivatedIndex = index;
            return m_EnemyProximityPool[index];
        }

        if (m_RecycleOldestEnemyWhenPoolFull)
        {
            int index = (m_LastEnemyActivatedIndex + 1) % m_EnemyProximityPool.Count;
            m_LastEnemyActivatedIndex = index;
            return m_EnemyProximityPool[index];
        }

        return null;
    }

    //-----------------------------------
    // 私有：距离 -> alpha
    // - 越近越亮
    // - 超过 FarDistance 可隐藏或保持 FarAlpha
    //-----------------------------------
    private float EvaluateEnemyProximityAlpha(float distance)
    {
        if (m_EnemyNearDistance >= m_EnemyFarDistance)
        {
            return Mathf.Clamp01(m_EnemyNearAlpha);
        }

        if (m_HideEnemyIndicatorWhenTooFar && distance >= m_EnemyFarDistance)
        {
            return 0f;
        }

        float t = Mathf.InverseLerp(m_EnemyFarDistance, m_EnemyNearDistance, distance);
        float alpha = Mathf.Lerp(m_EnemyFarAlpha, m_EnemyNearAlpha, t);
        return Mathf.Clamp01(alpha);
    }
}