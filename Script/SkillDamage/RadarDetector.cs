using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RadarDetector : MonoBehaviour
{
    public enum LockState
    {
        None,
        FirstEnter,
        Locking,
        Locked,
    }
    public class LockInfo
    {
        //public float m_Time;
        public DamageTarget m_DamageTarget;
        //public LockState m_LockState;
        public float m_LockTimer;
        //public int m_LockTimes;
        public LockInfo(DamageTarget damageTarget)
        {
            m_DamageTarget = damageTarget;
            m_LockTimer = 0;
            //m_LockState = LockState.FirstEnter;
            //m_LockTimes = 0;
        }
    }
    private int m_MaxLock = 6;
    public float m_LockTime = 0.1f;
    private float m_LockIntervalMax = 0.1f; // Duration to lock the target
    private float m_CurLockInterval = 0;
    //private float m_LockIntervalMax_Default = 0.1f;
    //private float m_LockTime_Default = 0.1f;
    private List<LockInfo> m_PotentialTargets = new List<LockInfo>();
    public List<LockInfo> m_LockingTargets = new List<LockInfo>();
    public List<LockInfo> m_LockedTargets = new List<LockInfo>();
    [SerializeField]
    private AudioClip m_LockSoundClip;

    public float m_Weight_nearest = 0.5f;  // Weight of the distance factor
    public float m_Weight_forward = 0.5f;  // Weight of the forward alignment factor
    public float m_WeightMultipleLock = -0.2f;
    public bool m_bEnableLock = false;
    public UnitCore m_UnitCore;

    private DamageTarget m_AutoAimTarget;
    private DamageTarget m_CommanderFocusTarget;
    private void Awake()
    {

    }
    void Update()
    {
        m_AutoAimTarget = null;
        m_CommanderFocusTarget = null;
        Camera cam = LevelCameraManager.Instance.GetCamera();
        //Camera cam = VRManager.Instance.GetVRCamera();
        if (cam != null)
        {
            transform.position = cam.transform.position;
            transform.rotation = cam.transform.rotation;
        }
        UpdateTargetLocks();
        //Debug.Log("time:" + Time.timeScale);

        if(m_UnitCore)
        {
            BuffSystem buffSys = m_UnitCore.GetBuffSystem();
            BuffRuntimeBase buff = null;
            if (buffSys != null)
            {
                buff = buffSys.GetBuff(GameConstants.BuffType.AutoAim);
            }
            if (buff != null)
            {
                List<LockInfo> infos = GetMostValuableTargets(1, true, GameConstants.Side.All);
                if (infos.Count > 0)
                {
                    //LevelUIManager.Instance.m_CombatUI.MoveCrosshairToTarget(m_AutoAimTarget);
                    m_AutoAimTarget = infos[0].m_DamageTarget;
                }
            }
            else if (GameConstants.Instance.m_EnableAimAssitant/* && LevelUnitManager.Instance.GetCurrentControl() != LevelUnitManager.Instance.GetWanderMech()*/)
            {
                List<LockInfo> infos = GetMostValuableTargets(1, true, GameConstants.Side.All, 4.0f);
                if (infos.Count > 0)
                {
                    //LevelUIManager.Instance.m_CombatUI.MoveCrosshairToTarget(m_AutoAimTarget);
                    m_AutoAimTarget = infos[0].m_DamageTarget;
                }
            }
            if (GlobalInputManager.Instance.m_RightMouseButtonValue)
            {
                List<LockInfo> infos = GetMostValuableTargets(1, true, GameConstants.Side.All, 12.0f);
                if (infos.Count > 0)
                {
                    //LevelUIManager.Instance.m_CombatUI.MoveCrosshairToTarget(m_AutoAimTarget);
                    m_CommanderFocusTarget = infos[0].m_DamageTarget;
                }
            }
        }
        LevelUIManager.Instance.m_CombatUI.m_CrosshairPanel.MoveCrosshairToTarget(m_AutoAimTarget);
    }

    public DamageTarget GetAutoAimTarget()
    {
        return m_AutoAimTarget;
    }
    public DamageTarget GetCommanderFocusTarget()
    {
        return m_CommanderFocusTarget;
    }
    protected bool CanLock(DamageTarget dt)
    {
        if (dt == null)
            return false;
        if(!dt.m_bLockable)
            return false;
        if (dt.GetUnitCore() != null && m_UnitCore != null && dt.m_bLockable)
        {
            if ((dt.GetUnitCore().GetBasicSystem().GetSide() == GameConstants.Side.SideA
                 && m_UnitCore.GetBasicSystem().GetSide() == GameConstants.Side.SideA)
                 ||
                 (dt.GetUnitCore().GetBasicSystem().GetSide() == GameConstants.Side.SideB
                 && m_UnitCore.GetBasicSystem().GetSide() == GameConstants.Side.SideB
                 )
                 || (dt.GetUnitCore().GetBasicSystem().GetSide() == GameConstants.Side.SideC
                 && m_UnitCore.GetBasicSystem().GetSide() == GameConstants.Side.SideC
                 ))
            {
                return false;
            }
        }
        return true;
    }
    void OnTriggerEnter(Collider other)
    {
        DamageTarget dt = other.GetComponent<DamageTarget>();
        if (dt != null)
        {
            if (dt.GetUnitCore() == LevelUnitManager.Instance.GetCurrentControl())
                return;
            /*
            if(dt.GetUnitCore() != null)
            {
                if(!CanLock(dt))
                    return;
            }
            */
            //if (dt.m_TargetType != DamageTarget.DamageTargetType.BodyPart)
            //    return;
            for (int i = 0; i < m_PotentialTargets.Count; i++)
            {
                if (m_PotentialTargets[i].m_DamageTarget == dt)
                    return;
            }
            m_PotentialTargets.Add(new LockInfo(dt));
            //Debug.Log("Add Potential:" + other.gameObject.name);
            //Debug.Log("Add Potential:   Potential: " + m_PotentialTargets.Count + " / Locked: " + m_LockedTargets.Count + " / Locking: " + m_LockingTargets.Count);
        }
    }

    void OnTriggerExit(Collider other)
    {
        DamageTarget dt = other.GetComponent<DamageTarget>();
        if (dt != null)
        {
            //if (dt.m_TargetType != DamageTarget.DamageTargetType.BodyPart)
            //    return;
            for (int i = 0; i < m_PotentialTargets.Count; i++)
            {
                if (m_PotentialTargets[i].m_DamageTarget == dt)
                {
                    DamageTarget s = m_PotentialTargets[i].m_DamageTarget;
                    //Debug.Log("Remove Potential:" + other.gameObject.name);
                    m_PotentialTargets.RemoveAt(i);
                    //Debug.Log("Remove Potential: Potential: " + m_PotentialTargets.Count + " / Locked: " + m_LockedTargets.Count + " / Locking: " + m_LockingTargets.Count);
                    break;
                }
            }
            for (int i = 0; i < m_LockingTargets.Count; i++)
            {
                if (m_LockingTargets[i].m_DamageTarget == dt)
                {
                    DamageTarget s = m_LockingTargets[i].m_DamageTarget;
                    m_LockingTargets.RemoveAt(i);
                    //Debug.Log("Remove Locking: Potential: " + m_PotentialTargets.Count + " / Locked: " + m_LockedTargets.Count + " / Locking: " + m_LockingTargets.Count);
                    break;
                }
            }
        }
    }
    /*
    public LockInfo GetBestFocus(GameConstants.Side side)
    {
        LockInfo bestTarget = null;
        float bestScore = -Mathf.Infinity;  // Use negative infinity to ensure any real score is higher

        // Iterate over all potential targets
        foreach (LockInfo lockInfo in m_PotentialTargets)
        {
            if (lockInfo.m_DamageTarget != null && lockInfo.m_DamageTarget.GetUnitCore() != LevelUnitManager.Instance.GetPlayerVehicle())
            {
                Vector3 src = transform.position + LevelCameraManager.Instance.GetCameraForwardOffset();
                Vector3 toTarget = lockInfo.m_DamageTarget.transform.position - src;
                float distance = toTarget.magnitude;

                if(side == GameConstants.Side.SideA && lockInfo.m_DamageTarget.GetUnitCore().GetSide() != GameConstants.Side.SideA)
                {
                    continue;
                }
                if (side == GameConstants.Side.SideB && lockInfo.m_DamageTarget.GetUnitCore().GetSide() != GameConstants.Side.SideB)
                {
                    continue;
                }
                // Raycast to ensure no obstacles are blocking the view
                RaycastHit hit;
                if (Physics.Raycast(src, toTarget, out hit, distance, GameConstants.RadarDetectorLayerMask))
                {
                    DamageTarget dt = hit.collider.gameObject.GetComponent<DamageTarget>();
                    DamageTargetLink dtl = hit.collider.gameObject.GetComponent<DamageTargetLink>();
                    if ((dt != null && dt == lockInfo.m_DamageTarget) || (dtl != null && dtl.m_DamageTarget == lockInfo.m_DamageTarget))
                    {
                        // Calculate the distance score (closer is better)
                        float distanceScore = 1 / (1 + distance);  // Normalized inverse distance score

                        // Calculate alignment with the center ray (higher is better)
                        float forwardAlignment = Vector3.Dot(transform.forward, toTarget.normalized);
                        float forwardScore = (forwardAlignment + 1) / 2;  // Normalize dot product to [0,1]

                        // Combine the scores with weights
                        float score = (m_Weight_nearest * distanceScore) + (m_Weight_forward * forwardScore);

                        // Check if this score is better than the currently known best
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestTarget = lockInfo;
                        }
                    }
                }
            }
        }

        return bestTarget;  // Return the best target based on the combined score
    }
    */
    public List<LockInfo> GetMostValuableTargets(int number, bool bLockable, GameConstants.Side side, float allowedAngle = 45.0f)
    {
        List<LockInfo> validTargets = new List<LockInfo>();

        foreach (LockInfo lockInfo in m_PotentialTargets)
        {
            if(bLockable)
            {
                if (!CanLock(lockInfo.m_DamageTarget) || lockInfo.m_DamageTarget == null)
                    continue;
            }
            
            if (side == GameConstants.Side.SideA && lockInfo.m_DamageTarget.GetUnitCore().GetBasicSystem().GetSide() != GameConstants.Side.SideA)
            {
                continue;
            }
            if (side == GameConstants.Side.SideB && lockInfo.m_DamageTarget.GetUnitCore().GetBasicSystem().GetSide() != GameConstants.Side.SideB)
            {
                continue;
            }
            Vector3 src = transform.position;
            Vector3 toTarget = lockInfo.m_DamageTarget.transform.position - src;

            //角度过滤
            if (Vector3.Angle(transform.forward, toTarget) > allowedAngle)
                continue;

            float distance = toTarget.magnitude;
            if (Physics.Raycast(src, toTarget, out RaycastHit hit, distance, GameConstants.ObstacleLayerMask))
                continue;

            validTargets.Add(lockInfo);
            /*
            var dt = hit.collider.GetComponent<DamageTarget>();
            var dtl = hit.collider.GetComponent<DamageTargetLink>();
            if ((dt != null && dt == lockInfo.m_DamageTarget) ||
                (dtl != null && dtl.m_DamageTarget == lockInfo.m_DamageTarget))
            {
                validTargets.Add(lockInfo);
            }
            */
        }

        //按距离和前向权重排序（可自行微调）
        validTargets = validTargets
            .OrderBy(t =>
            {
                Vector3 toT = t.m_DamageTarget.transform.position - transform.position;
                float distScore = (toT.sqrMagnitude);                       // 越小越好
                float forwardScore = -Vector3.Dot(transform.forward, toT.normalized); // 越大(负)越好
                return distScore + forwardScore * 0.5f;   // 简单权重
            })
            .ToList();
        List<LockInfo> selected = new List<LockInfo>();

        if (validTargets.Count > 0)
        {
            // Step 3: Fill the return list, looping if needed
            while (selected.Count < number)
            {
                foreach (LockInfo lockInfo in validTargets)
                {
                    if (selected.Count >= number)
                        break;
                    selected.Add(lockInfo);
                }
            }
        }

        //填充返回列表（与旧实现保持一致）
        /*

        foreach (var t in validTargets)
        {
            if (selected.Count >= number) break;
            selected.Add(t);
        }
        return selected;
        */
        return selected;
    }
    /*
    public LockInfo GetMostValueableWithoutLock()
    {
        LockInfo mostVal = null;
        float bestScore = -Mathf.Infinity;  // Use negative infinity to ensure any real score is higher

        // Iterate over all potential targets
        foreach (LockInfo lockInfo in m_PotentialTargets)
        {
            if (!CanLock(lockInfo.m_DamageTarget))
                continue;
            if (lockInfo.m_DamageTarget != null)
            {
                Vector3 src = transform.position + LevelCameraManager.Instance.GetCameraForwardOffset();
                Vector3 direction = lockInfo.m_DamageTarget.transform.position - src;
                float distance = direction.magnitude;
                RaycastHit hit;
                if (Physics.Raycast(new Ray(src, direction), out hit, distance, GameConstants.RadarDetectorLayerMask))
                {
                    DamageTarget dt = hit.collider.gameObject.GetComponent<DamageTarget>();
                    DamageTargetLink dtl = hit.collider.gameObject.GetComponent<DamageTargetLink>();
                    if ((dt != null && dt == lockInfo.m_DamageTarget) || (dtl != null && dtl.m_DamageTarget == lockInfo.m_DamageTarget))
                    {
                        Vector3 toTarget = lockInfo.m_DamageTarget.transform.position - transform.position;
                        float distanceSqr = toTarget.sqrMagnitude;
                        float distanceScore = 1 / (1 + distanceSqr);  // Normalized inverse distance score

                        float forwardAlignment = Vector3.Dot(transform.forward, toTarget.normalized);
                        float forwardScore = (forwardAlignment + 1) / 2;  // Normalize dot product to [0,1]

                        // Calculate the combined score based on weights
                        float score = (m_Weight_nearest * distanceScore) + (m_Weight_forward * forwardScore);

                        // Check if this score is better than the currently known best
                        if (score > bestScore)
                        {
                            bestScore = score;
                            mostVal = lockInfo;
                        }
                    }
                }
            }
        }
        return mostVal;
    }
    */
    LockInfo GetMostValueableForLock()
    {
        // Iterate over all potential targets
        LockInfo mostVal = null;
        float bestScore = -Mathf.Infinity;  // Use negative infinity to ensure any real score is higher

        // Iterate over all potential targets
        foreach (LockInfo lockInfo in m_PotentialTargets)
        {
            if (!CanLock(lockInfo.m_DamageTarget))
                continue;
            if(lockInfo.m_DamageTarget != null)
            {
                //if (lockInfo.m_DamageTarget.m_TargetType != DamageTarget.DamageTargetType.BodyPart)
                //    continue;
                Vector3 src = transform.position + LevelCameraManager.Instance.GetCameraForwardOffset();
                Vector3 direction = lockInfo.m_DamageTarget.transform.position - src;
                float distance = direction.magnitude;
                RaycastHit hit;
                if (Physics.Raycast(new Ray(src, direction), out hit, distance, GameConstants.ObstacleLayerMask))
                {
                    continue;
                }
                DamageTarget dt = lockInfo.m_DamageTarget;
                //DamageTarget dt = hit.collider.gameObject.GetComponent<DamageTarget>();
                //DamageTargetLink dtl = hit.collider.gameObject.GetComponent<DamageTargetLink>();
                //if ((dt != null && dt == lockInfo.m_DamageTarget) || (dtl != null && dtl.m_DamageTarget == lockInfo.m_DamageTarget))
                //if(dt.m_TargetType == DamageTarget.DamageTargetType.BodyPart)
                int lockTimes = 0;
                // Count how many times this target is currently being locked or locked
                lockTimes += m_LockingTargets.Count(t => t.m_DamageTarget == lockInfo.m_DamageTarget);
                lockTimes += m_LockedTargets.Count(t => t.m_DamageTarget == lockInfo.m_DamageTarget);

                // Calculate a penalty for multiple locks on the same target
                // The more times a target is locked, the greater the penalty
                float multipleLockScore = m_WeightMultipleLock * lockTimes;

                Vector3 toTarget = lockInfo.m_DamageTarget.transform.position - transform.position;
                float distanceSqr = toTarget.sqrMagnitude;
                float distanceScore = 1 / (1 + distanceSqr);  // Normalized inverse distance score

                float forwardAlignment = Vector3.Dot(transform.forward, toTarget.normalized);
                float forwardScore = (forwardAlignment + 1) / 2;  // Normalize dot product to [0,1]

                // Calculate the combined score based on weights
                float score = (m_Weight_nearest * distanceScore) + (m_Weight_forward * forwardScore) + multipleLockScore;

                // Check if this score is better than the currently known best
                if (score > bestScore)
                {
                    bestScore = score;
                    mostVal = lockInfo;
                }
            }
        }
        // Return the target with the highest score
        return mostVal;
    }
    void UpdateTargetLocks()
    {
        for (int i = 0; i < m_LockedTargets.Count;)
        {
            if (m_LockedTargets[i].m_DamageTarget == null
                || m_LockedTargets[i].m_DamageTarget.GetUnitCore() == null
                || !m_LockedTargets[i].m_DamageTarget.GetUnitCore().GetBasicSystem().CanBeTarget()
                || !m_LockedTargets[i].m_DamageTarget.gameObject.activeInHierarchy)
            {

                DamageTarget s = m_LockedTargets[i].m_DamageTarget;
                m_LockedTargets.RemoveAt(i);

                //Debug.Log("Remove Locked:   Potential: " + m_PotentialTargets.Count + " / Locked: " + m_LockedTargets.Count + " / Locking: " + m_LockingTargets.Count);

            }
            else
            {
                ++i;
            }
        }
        for (int i = 0; i < m_PotentialTargets.Count;)
        {
            if (m_PotentialTargets[i].m_DamageTarget == null
                //|| m_PotentialTargets[i].m_DamageTarget.GetUnitCore() == null
                //|| !m_PotentialTargets[i].m_DamageTarget.GetUnitCore().CanBeTarget()
                || !m_PotentialTargets[i].m_DamageTarget.gameObject.activeInHierarchy)
            {
                DamageTarget s = m_PotentialTargets[i].m_DamageTarget;
                m_PotentialTargets.RemoveAt(i);
                //Debug.Log("Remove Potential " + s.transform.name);

                //Debug.Log("Remove Potential: Potential:   Locked: " + m_LockedTargets.Count + " / Locking: " + m_LockingTargets.Count);

            }
            else
            {
                ++i;
            }
        }
        for (int i = 0; i < m_LockingTargets.Count;)
        {
            if (m_LockingTargets[i].m_DamageTarget == null
                || m_LockingTargets[i].m_DamageTarget.GetUnitCore() == null
                || !m_LockingTargets[i].m_DamageTarget.GetUnitCore().GetBasicSystem().CanBeTarget()
                || !m_LockingTargets[i].m_DamageTarget.gameObject.activeInHierarchy)
            {
                DamageTarget s = m_LockingTargets[i].m_DamageTarget;
                m_LockingTargets.RemoveAt(i);
                //Debug.Log("Remove Locking:   Potential: " + m_PotentialTargets.Count + " / Locked: " + m_LockedTargets.Count + " / Locking: " + m_LockingTargets.Count);

            }
            else
            {
                ++i;
            }
        }
        
        if (!m_bEnableLock)
            return;
        m_CurLockInterval += Time.deltaTime;
        int CanLockCount = m_MaxLock - m_LockedTargets.Count - m_LockingTargets.Count;
        if (CanLockCount > 0)
        {
            if (m_CurLockInterval > m_LockIntervalMax)
            {
                LockInfo mostVal = GetMostValueableForLock();
                if (mostVal != null)
                {
                    if(mostVal.m_DamageTarget.GetUnitCore() != null 
                        && mostVal.m_DamageTarget.GetUnitCore().GetActionAbilitySystem().IsAllowed((int)ActionAbilitySystem.AbilityAction.Lock))
                    {
                        m_LockingTargets.Add(new LockInfo(mostVal.m_DamageTarget));

                    }

                    //Debug.Log("Add Locking: Potential: " + m_PotentialTargets.Count + " / Locked: " + m_LockedTargets.Count + " / Locking: " + m_LockingTargets.Count);

                    //Debug.Log("Locking " + mostVal.m_DamageTarget.name + " / " + m_LockingTargets.Count);
                }
                m_CurLockInterval = 0;
            }
        }

        for (int i = 0; i < m_LockingTargets.Count;)
        {
            m_LockingTargets[i].m_LockTimer += Time.deltaTime;
            if (m_LockingTargets[i].m_LockTimer > m_LockTime)
            {
                m_LockedTargets.Add(new LockInfo(m_LockingTargets[i].m_DamageTarget));
                PlaySFX();
                DamageTarget s = m_LockingTargets[i].m_DamageTarget;
                m_LockingTargets.RemoveAt(i);

                //Debug.Log("Add Locked:   Potential: " + m_PotentialTargets.Count + " / Locked: " + m_LockedTargets.Count + " / Locking: " + m_LockingTargets.Count);
            }
            else
            {
                ++i;
            }
        }
    }

    public void ClearAll()
    {
        m_LockedTargets.Clear();

        m_LockingTargets.Clear();

        //Debug.Log("Clear Locked m_Locking:   Potential: " + m_PotentialTargets.Count + " / Locked: " + m_LockedTargets.Count + " / Locking: " + m_LockingTargets.Count);

        m_CurLockInterval = 0;
    }

    public void EnableLock(bool b)
    {
        //Debug.Log("EnableLock " + b);
        m_bEnableLock = b;
        m_CurLockInterval = m_LockIntervalMax;
    }

    public void SetMaxLock(int num)
    {
        m_MaxLock = num;
    }

    public List<LockInfo> GetLockedTargets()
    {
        //Debug.Log("GetLockedTargets "+ m_LockedTargets.Count);
        return m_LockedTargets;
    }

    private void PlaySFX()
    {
        GlobalAudioManager.Instance.PlayAudioByName("LockSFX");
    }

    public List<LockInfo> GetLockingTargets()
    {
        return m_LockingTargets;
    }
    //-----------------------------------
    // 锁定是否完成（达到数量 或 超时由外部判断）
    //-----------------------------------
    public int GetLockedCount()
    {
        return m_LockedTargets != null ? m_LockedTargets.Count : 0;
    }

    public void CopyLockedTargetsTo(List<LockInfo> outList)
    {
        if (outList == null)
            return;

        outList.Clear();
        if (m_LockedTargets == null)
            return;

        for (int i = 0; i < m_LockedTargets.Count; i++)
        {
            outList.Add(m_LockedTargets[i]);
        }
    }
}
