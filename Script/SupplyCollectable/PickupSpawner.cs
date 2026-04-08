using UnityEngine;
//---------------------------------------------
// 通用拾取物生成器：用于周期性生成可拾取的对象（如弹药、补给、水晶等）
//---------------------------------------------
public class PickupSpawner : EntityBase
{
    [Header("生成设置")]
    [SerializeField] private GameObject m_PickupPrefab;
    [SerializeField] private Transform m_SpawnPoint;
    [SerializeField] private float m_CooldownTime = 20f;
    [SerializeField] private bool m_AutoSpawnOnStart = true;
    [SerializeField]
    private FeedbackPlayer m_GeneratingFeedback;
    [SerializeField]
    private FeedbackPlayer m_SpawningFeedback;
    [SerializeField]
    private FeedbackPlayer m_WaitCollectFeedback;

    private GameObject m_CurrentPickupInstance;
    private float m_CooldownTimer;
    private bool m_IsOnCooldown = false;

    [SerializeField]
    private RingProgress m_RingProgress; // Drag the RingProgress component here in Inspector

    protected override void Awake()
    {
        base.Awake();
        m_Capability = EntityCapability.Grid;
    }

    public override int GetUsageID()
    {
        return (int)GameConstants.EntityGameUsage.PickupSpawner;
    }
    private void Start()
    {
        //if (m_Renderer)
        //{
        //    m_ProgressMaterial = m_Renderer.material;
        //}
        if (m_AutoSpawnOnStart)
        {
            SpawnPickup();
        }
    }

    protected override void Update()
    {
        base.Update();
        if (m_CurrentPickupInstance == null && !m_IsOnCooldown)
        {
            m_IsOnCooldown = true;
            m_CooldownTimer = m_CooldownTime;
            m_GeneratingFeedback?.PlayFeedback(new FeedbackParam());
        }

        if (m_IsOnCooldown)
        {
            m_CooldownTimer -= Time.deltaTime;
            if (m_CooldownTimer <= 0f)
            {
                SpawnPickup();
                m_IsOnCooldown = false;
            }
        }

        if (m_IsOnCooldown && m_RingProgress != null)
        {
            float progress = (m_CooldownTime - m_CooldownTimer) / m_CooldownTime;
            m_RingProgress.SetProgress(progress);
        }
        // Update the shader's Progress value
        //m_ProgressMaterial?.SetFloat("_Progress", Mathf.Clamp01((m_CooldownTime - m_CooldownTimer) / m_CooldownTime));
    }

    private void SpawnPickup()
    {
        Vector3 spawnPosition = m_SpawnPoint ? m_SpawnPoint.position : transform.position;
        Quaternion spawnRotation = m_SpawnPoint ? m_SpawnPoint.rotation : Quaternion.identity;

        m_CurrentPickupInstance = Instantiate(m_PickupPrefab, spawnPosition, spawnRotation);
        m_SpawningFeedback?.PlayFeedback(new FeedbackParam());
        m_WaitCollectFeedback?.PlayFeedback(new FeedbackParam());
        // 若生成物体带有通知功能，则建立回调
        CollectableItemBase pickup = m_CurrentPickupInstance.GetComponent<CollectableItemBase>();
        pickup.SetOnCollectedCallback(OnPickupCollected);

    }

    public void OnPickupCollected(CollectableItemBase item)
    {
        m_CurrentPickupInstance = null;
        m_IsOnCooldown = true;
        m_CooldownTimer = m_CooldownTime;

    }
}
