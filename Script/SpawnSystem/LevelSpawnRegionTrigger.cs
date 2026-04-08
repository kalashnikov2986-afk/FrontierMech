using UnityEngine;

//-----------------------------------
// LevelSpawnRegionTrigger
// 负责感知进入/离开区域，并通知 LevelSpawnManager
//-----------------------------------
[RequireComponent(typeof(Collider))]
public class LevelSpawnRegionTrigger : MonoBehaviour
{
    [Header("Region Reference")]
    [SerializeField] private LevelSpawnRegion m_Region;
    [SerializeField] private Collider m_Collider;

    //[Header("Activator Filter")]
    [Tooltip("只有带这个 Tag 的物体才能触发区域，例如 HoverTrain / Player")]
    //[SerializeField] private string m_ActivatorTag = "PlayerSide";

    [Header("Activator Filter (LayerMask)")]
    [SerializeField] private LayerMask m_ActivatorLayers;
    private void Awake()
    {
        m_Collider.enabled = false;
    }
    public void ActiveTrigger()
    {
        m_Collider.enabled = true;
    }
    private void Reset()
    {
        // 默认尝试自动抓同物体上的 LevelSpawnRegion
        if (m_Region == null)
        {
            m_Region = GetComponent<LevelSpawnRegion>();
        }

        // 默认尝试把 collider 设置为 trigger
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsActivator(other))
        {
            return;
        }

        if (m_Region == null)
        {
            m_Region = GetComponent<LevelSpawnRegion>();
            if (m_Region == null)
            {
                return;
            }
        }
        if (m_Region.Triggered)
            return;
        if (LevelSpawnManager.Instance != null)
        {
            LevelSpawnManager.Instance.OnRegionEntered(m_Region);
            m_Region.Triggered = true;
        }
        //Spawn
    }

    private void OnTriggerExit(Collider other)
    {
        /*
        if (!IsActivator(other))
        {
            return;
        }

        if (m_Region == null)
        {
            m_Region = GetComponent<LevelSpawnRegion>();
            if (m_Region == null)
            {
                return;
            }
        }
        */
        //if (LevelSpawnManager.Instance != null)
        //{
        //    LevelSpawnManager.Instance.UnregisterActiveRegion(m_Region);
        //}
    }

    //-----------------------------------
    // 激活体过滤：根据 Tag（你也可以改成 LayerMask）
    //-----------------------------------
    /*
    private bool IsActivator(Collider other)
    {
        if (string.IsNullOrEmpty(m_ActivatorTag))
        {
            // 没设 Tag 就默认全部通过
            return true;
        }

        if (other == null)
        {
            return false;
        }

        if (other.CompareTag(m_ActivatorTag))
        {
            return true;
        }

        // 也可以往上找父节点 Tag（例如碰撞体在子节点上）
        Transform t = other.transform.parent;
        while (t != null)
        {
            if (t.CompareTag(m_ActivatorTag))
            {
                return true;
            }
            t = t.parent;
        }

        return false;
    }
    */
    private bool IsActivator(Collider other)
    {
        if (other == null)
            return false;

        // 检查 collider 本身的 layer
        if ((m_ActivatorLayers.value & (1 << other.gameObject.layer)) != 0)
            return true;

        // 递归检查父节点（因为 collider 常常挂在子物体上）
        Transform t = other.transform.parent;
        while (t != null)
        {
            if ((m_ActivatorLayers.value & (1 << t.gameObject.layer)) != 0)
                return true;

            t = t.parent;
        }

        return false;
    }
}
