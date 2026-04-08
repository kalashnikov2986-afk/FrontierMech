using System;
using UnityEngine;

//-----------------------------------
// LevelSpawnPerception
// - 只做“感知层”
// - 不做策略决策
//-----------------------------------
[Serializable]
public class LevelSpawnPerception
{
    [Header("Runtime Perception")]
    private int m_CurrentAliveEnemy = 0;
    private int m_TotalEnemySpawned = 0;

    [Header("Alive Teams By Threat Kind")]
    private int m_CurrentAliveWandererTeams = 0;
    private int m_CurrentAliveWandererEnemy = 0;
    private int m_CurrentAliveMobTeams = 0;
    private int m_CurrentAliveMobEnemy = 0;
    private int m_CurrentAliveSpecialTeams = 0;
    private int m_CurrentAliveSpecialEnemy = 0;

    [Header("Recent Damage")]
    private float m_RecentDamageToMech = 0.0f;
    private float m_RecentDamageToTrain = 0.0f;

    [Header("Local Threat Counts")]
    private int m_EnemiesNearMech = 0;
    private int m_EnemiesNearTrain = 0;

    [Header("Combat Hot")]
    private float m_LastCombatHotTime = -999.0f;
    //private float m_LastCombatHotMechTime = -999.0f;
    //private float m_LastCombatHotTrainTime = -999.0f;
    private float m_CombatHotHoldSeconds = 8.0f;

    [Header("Severe Events")]
    private float m_RecentMechDownPressure = 0.0f;
    private float m_RecentKillPressure = 0.0f;

    private float m_CurrentMechHp01 = 1.0f;
    private float m_CurrentTrainHp01 = 1.0f;
    //-----------------------------------
    // Reset
    //-----------------------------------
    public void Reset()
    {
        m_CurrentAliveEnemy = 0;
        m_TotalEnemySpawned = 0;

        m_CurrentAliveWandererTeams = 0;
        m_CurrentAliveWandererEnemy = 0;

        m_CurrentAliveMobTeams = 0;
        m_CurrentAliveMobEnemy = 0;

        m_CurrentAliveSpecialTeams = 0;
        m_CurrentAliveSpecialEnemy = 0;

        m_RecentDamageToMech = 0.0f;
        m_RecentDamageToTrain = 0.0f;

        m_EnemiesNearMech = 0;
        m_EnemiesNearTrain = 0;

        m_LastCombatHotTime = -999.0f;
        m_RecentMechDownPressure = 0.0f;
        m_RecentKillPressure = 0.0f;
    }

    //-----------------------------------
    // Spawn / Death
    //-----------------------------------
    public void OnEnemySpawned(SpawnThreatKind kind, int count)
    {
        if (count <= 0)
        {
            return;
        }
        if (kind == SpawnThreatKind.Wanderers)
        {
            m_CurrentAliveWandererEnemy += count;
        }
        else if (kind == SpawnThreatKind.Mobs)
        {
            m_CurrentAliveMobEnemy += count;
        }
        else if (kind == SpawnThreatKind.Specials)
        {
            m_CurrentAliveSpecialEnemy += count;
        }
        m_CurrentAliveEnemy += count;
        m_TotalEnemySpawned += count;
    }

    public void OnEnemyDied(SpawnThreatKind kind, int count)
    {
        if (count <= 0)
        {
            return;
        }

        if (kind == SpawnThreatKind.Wanderers)
        {
            m_CurrentAliveWandererEnemy -= count;
            if (m_CurrentAliveWandererEnemy < 0)
            {
                m_CurrentAliveWandererEnemy = 0;
            }
        }
        else if (kind == SpawnThreatKind.Mobs)
        {
            m_CurrentAliveMobEnemy -= count;
            if (m_CurrentAliveMobEnemy < 0)
            {
                m_CurrentAliveMobEnemy = 0;
            }
        }
        else
        {
            m_CurrentAliveSpecialEnemy -= count;
            if (m_CurrentAliveSpecialEnemy < 0)
            {
                m_CurrentAliveSpecialEnemy = 0;
            }
        }

        m_CurrentAliveEnemy -= count;
        if (m_CurrentAliveEnemy < 0)
        {
            m_CurrentAliveEnemy = 0;
        }
    }

    //-----------------------------------
    // Team Spawn / Clear
    //-----------------------------------
    public void OnThreatTeamSpawned(SpawnThreatKind kind)
    {
        if (kind == SpawnThreatKind.Wanderers)
        {
            m_CurrentAliveWandererTeams += 1;
            return;
        }

        if (kind == SpawnThreatKind.Mobs)
        {
            m_CurrentAliveMobTeams += 1;
            return;
        }

        m_CurrentAliveSpecialTeams += 1;
    }

    public void OnThreatTeamCleared(SpawnThreatKind kind)
    {
        if (kind == SpawnThreatKind.Wanderers)
        {
            m_CurrentAliveWandererTeams -= 1;
            if (m_CurrentAliveWandererTeams < 0)
            {
                m_CurrentAliveWandererTeams = 0;
            }
            return;
        }

        if (kind == SpawnThreatKind.Mobs)
        {
            m_CurrentAliveMobTeams -= 1;
            if (m_CurrentAliveMobTeams < 0)
            {
                m_CurrentAliveMobTeams = 0;
            }
            return;
        }

        m_CurrentAliveSpecialTeams -= 1;
        if (m_CurrentAliveSpecialTeams < 0)
        {
            m_CurrentAliveSpecialTeams = 0;
        }
    }

    //-----------------------------------
    // Spawn Success
    //-----------------------------------
    public void NotifyThreatSpawnSuccess(SpawnThreatKind kind, int spawnedUnitCount)
    {
        if (spawnedUnitCount <= 0)
        {
            return;
        }

        //-----------------------------------
        // 这里先不把“成功刷出敌人”直接作为压力输入
        // 保持 Pressure 更接近玩家真实承压
        //-----------------------------------
    }

    //-----------------------------------
    // Combat Hot
    //-----------------------------------
    public void NotifyCombatHot()
    {
        m_LastCombatHotTime = Time.time;
    }

    public bool IsCombatHot()
    {
        return (Time.time - m_LastCombatHotTime) <= m_CombatHotHoldSeconds;
    }

    //-----------------------------------
    // Damage Feedback
    //-----------------------------------
    public void OnMechDamaged(float damage)
    {
        if (damage >= 0.0f)
        {
            return;
        }

        m_RecentDamageToMech += Mathf.Abs(damage);
        NotifyCombatHot();
    }

    public void OnTrainDamaged(float damage)
    {
        if (damage >= 0.0f)
        {
            return;
        }

        m_RecentDamageToTrain += Mathf.Abs(damage);
        NotifyCombatHot();
    }

    //-----------------------------------
    // Local Threat
    //-----------------------------------
    public void SetLocalThreatCounts(int enemiesNearMech, int enemiesNearTrain)
    {
        if (enemiesNearMech < 0)
        {
            enemiesNearMech = 0;
        }

        if (enemiesNearTrain < 0)
        {
            enemiesNearTrain = 0;
        }

        m_EnemiesNearMech = enemiesNearMech;
        m_EnemiesNearTrain = enemiesNearTrain;
    }

    //-----------------------------------
    // Tick
    //-----------------------------------
    public void FrameTick(float dt)
    {
        m_RecentMechDownPressure = Mathf.MoveTowards(
            m_RecentMechDownPressure,
            0.0f,
            dt * 3.0f);

        m_RecentDamageToMech = Mathf.MoveTowards(
            m_RecentDamageToMech,
            0.0f,
            dt * 8.0f);

        m_RecentDamageToTrain = Mathf.MoveTowards(
            m_RecentDamageToTrain,
            0.0f,
            dt * 8.0f);
        m_RecentKillPressure = Mathf.MoveTowards(
            m_RecentKillPressure,
            0.0f,
            dt * 4.0f);
    }

    public void IntervalTick(float interval)
    {
        // 预留
    }

    public void OnMechDown(float pressure)
    {
        if (pressure <= 0.0f)
        {
            return;
        }

        m_RecentMechDownPressure = Mathf.Max(m_RecentMechDownPressure, pressure);
        NotifyCombatHot();
    }
    public void OnEnemyKilledPressure(float nearestDistance)
    {
        float add = 2.0f;

        if (nearestDistance <= 50.0f)
        {
            add = 10.0f;
        }
        else if (nearestDistance <= 100.0f)
        {
            add = 8.5f;
        }
        else if (nearestDistance <= 150.0f)
        {
            add = 6.5f;
        }

        m_RecentKillPressure += add;
        NotifyCombatHot();
    }

    public float GetRecentKillPressure()
    {
        return m_RecentKillPressure;
    }
    public int GetCurrentAliveEnemy() { return m_CurrentAliveEnemy; }
    public int GetCurrentAliveWandererEnemy() { return m_CurrentAliveWandererEnemy; }
    public int GetCurrentAliveMobEnemy() { return m_CurrentAliveMobEnemy; }
    public int GetCurrentAliveSpecialEnemy() { return m_CurrentAliveSpecialEnemy; }

    public int GetTotalEnemySpawned() { return m_TotalEnemySpawned; }
    public float GetRecentDamageToMech() { return m_RecentDamageToMech; }
    public float GetRecentDamageToTrain() { return m_RecentDamageToTrain; }
    public float GetRecentMechDownPressure() { return m_RecentMechDownPressure; }
    public int GetEnemiesNearMech() { return m_EnemiesNearMech; }
    public int GetEnemiesNearTrain() { return m_EnemiesNearTrain; }
    public int GetCurrentAliveWandererTeams() { return m_CurrentAliveWandererTeams; }
    public int GetCurrentAliveSpecialTeams() { return m_CurrentAliveSpecialTeams; }
    public int GetCurrentAliveMobTeams() { return m_CurrentAliveMobTeams; }
    public void SetHealthState(float mechHp01, float trainHp01)
    {
        m_CurrentMechHp01 = Mathf.Clamp01(mechHp01);
        m_CurrentTrainHp01 = Mathf.Clamp01(trainHp01);
    }
    public float GetCurrentMechHp01() { return m_CurrentMechHp01; }
    public float GetCurrentTrainHp01() { return m_CurrentTrainHp01; }
}