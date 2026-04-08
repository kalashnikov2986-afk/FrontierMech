using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static UnityEngine.Rendering.VirtualTexturing.Debugging;

//-----------------------------------
// SkillWeaponTargetSpawn
// - 用途：在目标点生成一个对象（NPC/陷阱/装置/物体）
// - 不走 ProjectileBase
//-----------------------------------
public class SkillWeaponTargetSpawn : SkillWeaponBase
{
    public SkillWeaponTargetSpawn(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
        : base(skillSys, skill, weaponSlot)
    {
    }

    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponTargetSpawn;
    }

    //-----------------------------------
    // 计算生成点（类似 VerticalStrike 的落点逻辑）
    //-----------------------------------
    public override void GetFiringSrcPos(Vector3 targetPosition, int index, FiringTime firingTime, out Vector3 firingSrcPos)
    {
        m_SkillSys.SetAimAdjustmentAngle(0);

        // 1) 固定偏移（相对射手水平前/右）
        targetPosition = GetGroundOffsetTarget(targetPosition, m_WeaponSlot.m_MuzzleTransform, firingTime, index);

        // 2) 随机偏移（水平圆盘）
        Vector3 randOffset = GetGroundOffsetRandomizedTarget(
            targetPosition,
            m_WeaponSlot.m_MuzzleTransform,
            m_SkillRuntime.GetSkillData().m_MuzzleRandomness);
        targetPosition += randOffset;

        // 3) 精度偏移（水平散布）
        targetPosition = GetAccuracyGroundOffsetDeviationTarget(
            targetPosition,
            m_SkillRuntime.GetSkillData().m_Accuracy,
            100f);

        // 4) 贴地
        targetPosition = Utility.GetGroundPosRaycast(targetPosition, targetPosition);

        // 5) 高度偏移（优先用 SpawnData 的；没有就用 SkillData 的）
        float h = 0f;
        SkillData sd = m_SkillRuntime.GetSkillData();
        //if (sd.m_TargetSpawnData != null)
        //    h = sd.m_TargetSpawnData.m_SpawnHeightOffset;
        //else
        //    h = sd.m_SpawnHeightOffset;
        h = sd.m_SpawnHeightOffset;
        firingSrcPos = targetPosition + new Vector3(0f, h, 0f);
    }

    //-----------------------------------
    // 生成对象
    //-----------------------------------
    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        SkillData sd = m_SkillRuntime.GetSkillData();
        if (sd.m_TargetSpawnData == null)
        {
            Debug.LogError("SkillWeaponTargetSpawn: SkillData.m_TargetSpawnData is null.");
            return;
        }

        //-----------------------------------
        // 旋转：默认朝向“生成点 -> 目标点”（或朝向枪口方向也行）
        //-----------------------------------
        Vector3 forward = (targetPosition - firingSrcPos);
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f)
            forward = m_WeaponSlot != null && m_WeaponSlot.m_MuzzleTransform != null
                ? m_WeaponSlot.m_MuzzleTransform.forward
                : Vector3.forward;

        Quaternion rot = Quaternion.LookRotation(forward.normalized);
        /*
                // 贴地法线（可选）
                if (sd.m_TargetSpawnData.m_bAlignToGround)
                {
                    RaycastHit hit;
                    if (Physics.Raycast(firingSrcPos + Vector3.up * 2.0f, Vector3.down, out hit, 10.0f, GameConstants.ObstacleLayerMask))
                    {
                        Quaternion align = Quaternion.FromToRotation(Vector3.up, hit.normal);
                        rot = align * rot;
                    }
                }
        */
        /*
                // 额外欧拉旋转
                if (sd.m_TargetSpawnData.m_SpawnEuler != Vector3.zero)
                {
                    rot = rot * Quaternion.Euler(sd.m_TargetSpawnData.m_SpawnEuler);
                }
        */
        if(sd.m_TargetSpawnData.m_TeamData != null)
        {
            DynamicSpawner.SpawnTeamDrop(sd.m_TargetSpawnData.m_TeamData, LevelCombatLevelManager.Instance.m_DropPodNoEffect, targetPosition, forward, (aiTeam) =>
            {
                ITeamLongTermTaskParam iTask = null;
                UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
                if (player != null)
                {
                    TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateIdleTask();
                    iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
                }
                aiTeam.ImmeidiateAssignTeamTask(iTask);

                aiTeam.GetAllMembers().ForEach(member =>
                {
                    UnitCore uc = member.GetUnitCore().GetComponent<UnitCore>();
                    GenericObjectHandle handle = uc.GetComponent<GenericObjectHandle>();
                    //-----------------------------------
                    // 可选：自动回收（如果你想）
                    //-----------------------------------
                    if (sd.m_TargetSpawnData.m_LifeTime >= 0f)
                    {
                        GenericHandleAutoRecycleAfterTime auto = uc.gameObject.GetComponent<GenericHandleAutoRecycleAfterTime>();
                        if (auto == null)
                            auto = uc.gameObject.AddComponent<GenericHandleAutoRecycleAfterTime>();
                        auto.Begin(handle, sd.m_TargetSpawnData.m_LifeTime);
                    }
                });
                
               
            });
        }
        if (!string.IsNullOrEmpty(sd.m_TargetSpawnData.m_SpawnResName) && sd.m_TargetSpawnData.m_SpawnResName != "None")
        {
            //-----------------------------------
            // 从对象池取出（这里先用 Projectile 池位；你也可以加一个 Spawnable 池类型）
            //-----------------------------------

            GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(
                m_SkillRuntime.GetSkillData().m_TargetSpawnData.m_GenericPoolingCategory,
                sd.m_TargetSpawnData.m_SpawnResName);

            if (handle == null)
            {
                Debug.LogError("SkillWeaponTargetSpawn: spawn prefab not found in pool: " + sd.m_TargetSpawnData.m_SpawnResName);
                return;
            }

            handle.transform.position = targetPosition;
            handle.transform.rotation = rot;
            handle.transform.localScale = Vector3.one;
            handle.SetActive(true);

            //-----------------------------------
            // 如果是 NavMeshAgent（NPC），建议 Warp 到位（别直接改 transform）
            //-----------------------------------
            NavMeshAgent agent = handle.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.Warp(targetPosition); // Unity 推荐的瞬移定位 API :contentReference[oaicite:2]{index=2}
            }

            //-----------------------------------
            // 可选：把“是谁生成的/技能/目标”等信息塞给生成物
            //-----------------------------------
            SkillSpawnable spawnable = handle.GetComponent<SkillSpawnable>();
            if (spawnable != null)
            {
                UnitCore dealer = m_SkillSys.GetUnitCore();
                GameConstants.Side side = dealer != null ? dealer.GetBasicSystem().GetSide() : GameConstants.Side.Neutral;

                spawnable.InitializeSpawn(
                    dealer,
                    side,
                    sd,
                    m_SkillRuntime.m_TargetUnit,
                    m_SkillRuntime.m_bUsePos ? m_SkillRuntime.m_Pos : targetPosition,
                    m_SkillRuntime.m_bUsePos);
            }

            //-----------------------------------
            // 可选：自动回收（如果你想）
            //-----------------------------------
            if (sd.m_TargetSpawnData.m_LifeTime >= 0f)
            {
                GenericHandleAutoRecycleAfterTime auto = handle.GetComponent<GenericHandleAutoRecycleAfterTime>();
                if (auto == null)
                    auto = handle.gameObject.AddComponent<GenericHandleAutoRecycleAfterTime>();
                auto.Begin(handle, sd.m_TargetSpawnData.m_LifeTime);
            }
        }

        
    }
}
