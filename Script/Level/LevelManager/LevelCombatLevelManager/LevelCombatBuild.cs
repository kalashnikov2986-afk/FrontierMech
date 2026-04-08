using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LevelCombatBuild
//-----------------------------------
public class LevelCombatBuild
{
    public enum CreatePodType 
    { 
        Instant,
        DropPod, 
        Smoke,
    }
    private readonly LevelCombatLevelManager m_Manager;

   

    public LevelCombatBuild(LevelCombatLevelManager manager)
    {
        m_Manager = manager;
    }
    public UnitCore CreateTrain(TacticalSlot slot, CreatePodType creationPod)
    {
        InventoryDataInstance inv = GlobalProfileManager.Instance.ActiveProfile.m_Train;
        if (inv == null)
            return null;
        LootDataInstance loot = inv.GetItemAt(0);
        if (loot == null)
        {
            Debug.LogError("无法创建列车，机甲数据为空！");
            return null;
        }
        UnitCore uc = CreatePlayerUnitWithPod(loot, slot, slot.m_SpawnParent, creationPod);
        LevelUnitManager.Instance.SetHoverTrain(uc);
        return uc;
    }
    public UnitCore CreateMech(TacticalSlot slot, CreatePodType creationPod)
    {
        InventoryDataInstance inv = GlobalProfileManager.Instance.ActiveProfile.m_Mech;
        if (inv == null)
            return null;
        LootDataInstance loot = inv.GetItemAt(0);
        if(loot == null)
        {
            Debug.LogError("无法创建机甲，机甲数据为空！");
            return null;
        }
        UnitCore uc = CreatePlayerUnitWithPod(loot, slot, slot.m_SpawnParent, creationPod);
        LevelUnitManager.Instance.SetWanderMech(uc);
        return uc;
    }
    public UnitCore CreateTurret(TacticalSlot slot, CreatePodType creationPod)
    {
        if (GlobalProfileManager.Instance.ActiveProfile.m_Turrets == null)
            return null;
        LootDataInstance loot = GlobalProfileManager.Instance.ActiveProfile.m_Turrets.GetItemAt(slot.GetTrainSlotIndex());
        if (loot == null)
        {
            //Debug.LogError("无法创建机甲，机甲数据为空！");
            return null;
        }
        UnitCore uc = CreatePlayerUnitWithPod(loot, slot, slot.m_SpawnParent, creationPod);
        uc.GetBasicSystem().SetProxyUnitCore(LevelUnitManager.Instance.GetHoverTrain());
        LevelUnitManager.Instance.SetTurret(slot.GetTrainSlotIndex(), uc);
        return uc;
    }

    private UnitCore CreatePlayerUnitWithPod(LootDataInstance lootDataInstance, TacticalSlot slot, Transform spawnParent, CreatePodType creationPod)
    {
        UnitCore uc = CreatePlayerUnit(lootDataInstance, slot, spawnParent);
        if (uc != null)
        {
            if(creationPod != CreatePodType.Instant)
                uc.gameObject.SetActive(false);
            GameObject obj = null;
            if (creationPod == CreatePodType.Instant) obj = LevelCombatLevelManager.Instance.m_DropPodNoEffect;
            else if (creationPod == CreatePodType.Smoke) obj = LevelCombatLevelManager.Instance.m_DropPodSmoke;
            else if(creationPod == CreatePodType.DropPod) obj = LevelCombatLevelManager.Instance.m_DropPodPrefab;

            if (obj != null)
            {
                m_Manager.m_LevelCombatSpawn.SpawnTeamWithDropPod
                (
                    obj, slot.transform.position, Vector3.down,
                    () => 
                    { 
                        uc.gameObject.SetActive(true);

                        if(slot.m_AcceptSlotType != TacticalSlot.SlotType.TrainSlot)
                        {
                            AITeam team = LevelTeamManager.Instance.CreateTeam(GameConstants.Side.SideA, true);
                            team.AddMember(uc.GetPawnAISystem());
                            team.SetTeamData(LevelCombatLevelManager.Instance.m_PlayerTeamDataTemplate);
                            ITeamLongTermTaskParam iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(uc.transform.position, uc.transform.forward, 50.0f));
                            team.RequestAssignTeamTask(iTask);
                        }
                        
                    }
                );
            }
            else
            {
                uc.gameObject.SetActive(true);
            }
        }
        return uc;
    }

    private UnitCore CreatePlayerUnit(LootDataInstance lootDataInstance, TacticalSlot slot, Transform spawnParent)
    {
        UnitCore uc = slot.GetDeployedUnitCore();
        if (uc)
        {
            slot.SetDeployedUnitCore(null);
            uc.GetBasicSystem().Dead(false, true);
        }

        DataAssetUnit unitData = GlobalStaticDataManager.Instance.m_GlobalUnitDatabase.GetByGuid(lootDataInstance.GetStaticData().AssetGuid);
        GameObject obj = UnityEngine.Object.Instantiate(unitData.m_ModelPrefab,
                                                        slot.transform.position, slot.transform.rotation);
        uc = obj.GetComponent<UnitCore>();
        Transform ispawnParent = (spawnParent != null) ? spawnParent : LevelUnitManager.Instance.GetRootNode();
        uc.transform.SetParent(ispawnParent);
        LootBindSystem lbs = uc.GetLootBindSystem();
        if (lbs != null)
            lbs.SetBindLoot(lootDataInstance);
        uc.Initialize(GameConstants.Side.SideA);
        slot.SetDeployedUnitCore(uc);
        return uc;
    }

    /*
            if (slot.m_AcceptSlotType == TacticalSlot.SlotType.MechSlot)
        {
            LevelUnitManager.Instance.SetWanderMech(uc);
        }

    if (slot.GetTrainSlotIndex() >= 0)
        {
            LevelUnitManager.Instance.SetTower(slot.GetTrainSlotIndex(), null);
        }
     */
    /*
    //-----------------------------------
    // 建塔（带投放仓演出）/ 纯建塔
    //-----------------------------------
    public UnitCore BuildTowerWithPod(TowerBuildConfig config, int level, TacticalSlot slot, Transform spawnParent, CreatePodType creationPod)
    {
        UnitCore uc = BuildTower(config, level, slot, spawnParent);
        if (uc != null)
        {
            uc.gameObject.SetActive(false);
            GameObject obj = null;
            if (creationPod == CreatePodType.DropPod) obj = m_DropPodPrefab;
            else if (creationPod == CreatePodType.Smoke) obj = m_DropPodSmoke;

            if (obj != null)
            {
                m_Manager.m_LevelCombatSpawn.SpawnTeamWithDropPod(
                    obj, slot.transform.position, Vector3.down,
                    () => { uc.gameObject.SetActive(true); });
            }
            else
            {
                uc.gameObject.SetActive(true);
            }
        }
        return uc;
    }

    public UnitCore BuildTower(TowerBuildConfig config, int level, TacticalSlot slot, Transform spawnParent)
    {
        TowerTypeData data = GetTowerData(config.m_TowerTypeId);
        if (!m_Manager.m_LevelCombatEconomy.CanBuildTower(config.m_TowerTypeId, level))
        {
            Debug.Log("资源不足，无法建造！");
            return null;
        }

        Transform buildTransform = (spawnParent ? spawnParent : slot.transform);

        GameObject obj = null;
        TowerTypeData towerData = GlobalStaticDataManager.Instance.GetTowerTypeData(config.m_TowerTypeId);
        TowerLevelUpData towerLevelUpData = towerData.GetLevelUpData(level);
        if (towerLevelUpData.m_DefaultUnitPrefab != null)
        {
            obj = UnityEngine.Object.Instantiate(towerLevelUpData.m_DefaultUnitPrefab,
                                                 buildTransform.position, buildTransform.rotation);
        }

        UnitCore tower = obj.GetComponent<UnitCore>();
        if (tower == null)
        {
            Debug.LogError("模型缺少 TowerPawn 组件！");
            UnityEngine.Object.Destroy(obj);
            return null;
        }

        if (slot.GetTrainSlotIndex() >= 0)
        {
            LevelUnitManager.Instance.SetTower(slot.GetTrainSlotIndex(), tower);
        }

        Transform parent = (spawnParent != null) ? spawnParent : LevelUnitManager.Instance.GetRootNode();
        tower.transform.SetParent(parent);
        tower.Initialize(GameConstants.Side.SideA);

        TowerSystem towerSys = tower.GetTowerSystem();
        if (towerSys != null)
        {
            towerSys.InitFromConfig(config, level);
        }

        BasicSystem basicSys = tower.GetBasicSystem();
        if (basicSys != null)
        {
            basicSys.SetTowerBuildConfig(config);
            basicSys.ReloadForTower();
        }

        if (towerSys != null)
        {
            towerSys.OnTowerBuilt();
            towerSys.SetSlot(slot);
            m_Manager.m_BuildTowers.Add(towerSys); // 添加到列表（保持原逻辑）
        }

        slot.SetDeployedUnitCore(tower);
        LevelUIManager.Instance.m_TacticalUI.RefreshWeightDisplay();
        LevelUIManager.Instance.m_CombatUI.m_GameUnitListPanel.UpdateIcon();

        return tower;
    }

    //-----------------------------------
    // 升级（带投放仓演出）/ 纯升级（实为“销后重建”）
    //-----------------------------------
    public UnitCore TryUpgradeTowerWithPod(UnitCore tower, TacticalSlot slot, Transform spawnParent, out int lv, CreatePodType creationPod)
    {
        UnitCore uc = TryUpgradeTower(tower, slot, spawnParent, out lv);
        if (uc)
        {
            uc.gameObject.SetActive(false);
            GameObject obj = null;
            if (creationPod == CreatePodType.DropPod) obj = m_DropPodPrefab;
            else if (creationPod == CreatePodType.Smoke) obj = m_DropPodSmoke;

            if (obj != null)
            {
                m_Manager.m_LevelCombatSpawn.SpawnTeamWithDropPod(
                    obj, slot.transform.position, Vector3.down,
                    () => { uc.gameObject.SetActive(true); });
            }
            else
            {
                uc.gameObject.SetActive(true);
            }
        }
        return uc;
    }

    public UnitCore TryUpgradeTower(UnitCore tower, TacticalSlot slot, Transform spawnParent, out int lv)
    {
        if (tower == null || tower.GetUnitCoreType() != GameConstants.UnitCoreType.UnitCoreTypeControllableUpgrade)
        {
            Debug.LogWarning("尝试升级的单位不是塔类型");
            lv = -1;
            return null;
        }
        TowerSystem towerSys = tower.GetTowerSystem();
        if (towerSys == null)
        {
            Debug.LogWarning("TowerSystem 未找到");
            lv = -1;
            return null;
        }
        BasicSystem basicSys = tower.GetBasicSystem();
        if (basicSys == null)
        {
            Debug.LogWarning("BasicSystem 未找到");
            lv = -1;
            return null;
        }

        int currentLevel = towerSys.GetLevel();
        TowerBuildConfig config = towerSys.GetConfig();
        TowerTypeData data = GetTowerData(config.m_TowerTypeId);
        TowerLevelUpData upgradeData = data.m_LevelUpData.Find(x => x.m_Level == currentLevel + 1);
        if (upgradeData == null)
        {
            Debug.Log("已达最大等级");
            lv = currentLevel;
            return null;
        }
        if (!m_Manager.m_LevelCombatEconomy.CanBuildTower(data.m_TypeId, currentLevel + 1))
        {
            Debug.Log("资源不足，无法升级！");
            lv = currentLevel;
            return null;
        }

        // 销后重建
        towerSys.Recycle(); // 逻辑卸载
        m_Manager.m_BuildTowers.Remove(towerSys);
        tower.GetBasicSystem().Dead(false, true);
        UnityEngine.Object.Destroy(tower.gameObject);

        if (slot.GetTrainSlotIndex() >= 0)
        {
            LevelUnitManager.Instance.SetTower(slot.GetTrainSlotIndex(), null);
        }

        UnitCore uc = BuildTower(config, currentLevel + 1, slot, spawnParent);
        lv = currentLevel + 1;
        return uc;
    }

    //-----------------------------------
    // 回收：按阶段返还比例计算并刷新 UI
    //-----------------------------------
    public void RecycleTower(TacticalSlot slot, UnitCore tower)
    {
        if (tower == null || tower.GetUnitCoreType() != GameConstants.UnitCoreType.UnitCoreTypeControllableUpgrade)
            return;

        TowerSystem towerSys = tower.GetTowerSystem();
        if (towerSys == null) return;

        slot.SetUnitCore(null);

        TowerBuildConfig config = towerSys.GetConfig();
        TowerTypeData data = towerSys.GetStaticData();

        float rate = 1.0f;
        int refund = Mathf.FloorToInt(GetTotalTowerCost(data.m_TypeId, towerSys.GetLevel()) * rate);
        m_Manager.m_LevelCombatEconomy.AddCombatResource(refund);

        towerSys.Recycle(); // 逻辑卸载
        m_Manager.m_BuildTowers.Remove(towerSys);
        tower.GetBasicSystem().Dead(false, true);
        UnityEngine.Object.Destroy(tower.gameObject);

        if (slot.GetTrainSlotIndex() >= 0)
        {
            LevelUnitManager.Instance.SetTower(slot.GetTrainSlotIndex(), null);
        }

        LevelUIManager.Instance.m_CombatUI.m_GameUnitListPanel.UpdateIcon();
        LevelUIManager.Instance.m_TacticalUI.RefreshWeightDisplay();
    }

    //-----------------------------------
    // 统计某等级塔的累计购置成本（用于回收/展示）
    //-----------------------------------
    public int GetTotalTowerCost(TowerTypeId towerId, int lv)
    {
        TowerTypeData data = GetTowerData(towerId);
        if (data == null)
        {
            Debug.LogError($"无法找到塔类型 {towerId} 的数据！");
            return 0;
        }
        int totalCost = 0;
        for (int i = 0; i <= lv; ++i)
        {
            totalCost += data.m_LevelUpData[i].m_PurchaseResource;
        }
        return totalCost;
    }

    //-----------------------------------
    // 机甲/塔的直接生成（用于战术部署或剧情触发）
    //-----------------------------------
    public UnitCore BuildMechByType(MechTypeId mechTypeID, Vector3 pos, Quaternion rot)
    {
        MechBuildConfig config = GlobalPlayerProfileManager.Instance.GetCurrentProfile().GetDeployedMech();
        MechTypeData mechData = GlobalStaticDataManager.Instance.GetMechTypeData(mechTypeID);

        GameObject obj = UnityEngine.Object.Instantiate(mechData.m_ModelPrefab, pos, rot);
        UnitCore uc = obj.GetComponent<UnitCore>();
        Transform spawnParent = LevelUnitManager.Instance.GetRootNode();
        uc.transform.SetParent(spawnParent);
        uc.Initialize(GameConstants.Side.SideA);

        MechSystem mechSys = uc.GetMechSystem();
        if (mechSys != null) mechSys.InitFromConfig(config);

        BasicSystem basicSys = uc.GetBasicSystem();
        if (basicSys != null) basicSys.SetMechBuildConfig(config);
        basicSys.ReloadForMech();

        AITeam team = uc.GetPawnAISystem().GetTeam();
        if (team == null)
        {
            team = LevelTeamManager.Instance.CreateTeam(GameConstants.Side.SideA, true);
            team.AddMember(uc.GetPawnAISystem());
            team.SetTeamData(m_Manager.m_PlayerTeamDataTemplate);
            ITeamLongTermTaskParam iTask =
                TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(
                    TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(pos, Vector3.forward, 100.0f));
            team.RequestAssignTeamTask(iTask);
        }
        return uc;
    }

    public UnitCore BuildTowerOnSlot(TowerTypeId towerTypeID, int lv, TacticalSlot slot)
    {
        TowerBuildConfig config = GlobalPlayerProfileManager.Instance.GetCurrentProfile().GetTower(towerTypeID);
        UnitCore uc = BuildTower(config, lv, slot, null);

        AITeam team = uc.GetPawnAISystem().GetTeam();
        if (team == null)
        {
            team = LevelTeamManager.Instance.CreateTeam(GameConstants.Side.SideA, true);
            team.AddMember(uc.GetPawnAISystem());
            team.SetTeamData(m_Manager.m_PlayerTeamDataTemplate);
            ITeamLongTermTaskParam iTask =
                TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(
                    TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(slot.transform.position, slot.transform.forward, 100.0f));
            team.RequestAssignTeamTask(iTask);
        }
        return uc;
    }

    public UnitCore BuildTowerByType(TowerTypeId towerTypeID, int lv, Vector3 pos, Quaternion rot, bool bDestryoOnDead = true)
    {
        TowerBuildConfig config = GlobalPlayerProfileManager.Instance.GetCurrentProfile().GetTower(towerTypeID);
        TowerTypeData towerData = GlobalStaticDataManager.Instance.GetTowerTypeData(towerTypeID);
        TowerLevelUpData towerLevelUpData = towerData.GetLevelUpData(lv);

        GameObject obj = null;
        if (towerLevelUpData.m_DefaultUnitPrefab != null)
        {
            obj = UnityEngine.Object.Instantiate(towerLevelUpData.m_DefaultUnitPrefab, pos, rot);
        }

        UnitCore tower = obj.GetComponent<UnitCore>();
        if (tower == null)
        {
            Debug.LogError("模型缺少 TowerPawn 组件！");
            UnityEngine.Object.Destroy(obj);
            return null;
        }

        Transform parent = LevelUnitManager.Instance.GetRootNode();
        tower.transform.SetParent(parent);
        tower.Initialize(GameConstants.Side.SideA);

        TowerSystem towerSys = tower.GetTowerSystem();
        if (towerSys != null) towerSys.InitFromConfig(config, lv);

        BasicSystem basicSys = tower.GetBasicSystem();
        if (basicSys != null)
        {
            basicSys.SetTowerBuildConfig(config);
            basicSys.ReloadForTower();
        }

        if (towerSys != null)
        {
            towerSys.OnTowerBuilt();
            towerSys.SetSlot(null);
            m_Manager.m_BuildTowers.Add(towerSys); // 添加到列表（保持原逻辑）
        }

        AITeam team = tower.GetPawnAISystem().GetTeam();
        if (team == null)
        {
            team = LevelTeamManager.Instance.CreateTeam(GameConstants.Side.SideA, true);
            team.AddMember(tower.GetPawnAISystem());
            team.SetTeamData(m_Manager.m_PlayerTeamDataTemplate);
            ITeamLongTermTaskParam iTask =
                TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(
                    TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(pos, Vector3.forward, 100.0f));
            team.RequestAssignTeamTask(iTask);
        }

        LevelUIManager.Instance.m_TacticalUI.RefreshWeightDisplay();
        return tower;
    }

    //-----------------------------------
    // 战术槽：选择部署机甲（替换原有单位）
    //-----------------------------------
    public UnitCore SelectDeployMechItem(MechBuildConfig config, TacticalSlot slot, Transform spawnParent)
    {
        if (slot.m_AcceptSlotType == TacticalSlot.SlotType.MechSlot)
        {
            UnitCore uc = slot.GetDeployedUnitCore();
            if (uc)
            {
                slot.SetDeployedUnitCore(null);
                uc.GetBasicSystem().Dead(false, true);
            }

            MechTypeData mechData = GlobalStaticDataManager.Instance.GetMechTypeData(config.m_MechTypeId);
            GameObject obj = UnityEngine.Object.Instantiate(mechData.m_ModelPrefab,
                                                            slot.transform.position, slot.transform.rotation);
            uc = obj.GetComponent<UnitCore>();
            Transform ispawnParent = (spawnParent != null) ? spawnParent : LevelUnitManager.Instance.GetRootNode();
            uc.transform.SetParent(ispawnParent);
            uc.Initialize(GameConstants.Side.SideA);

            MechSystem mechSys = uc.GetMechSystem();
            if (mechSys != null) mechSys.InitFromConfig(config);

            BasicSystem basicSys = uc.GetBasicSystem();
            if (basicSys != null) basicSys.SetMechBuildConfig(config);
            basicSys.ReloadForMech();

            slot.SetDeployedUnitCore(uc);
            return uc;
        }
        return null;
    }

    //-----------------------------------
    // 塔数据/可建槽查询（保持原接口语义）
    //-----------------------------------
    public TowerTypeData GetTowerData(TowerTypeId towerId)
    {
        return GlobalStaticDataManager.Instance.GetTowerTypeData(towerId);
    }

    public List<TacticalSlot> GetBuildingSlots()
    {
        // 按原逻辑：从 Manager 持有的 m_TacticalSlots 里筛 AttackTowerSlot
        List<TacticalSlot> ret = new List<TacticalSlot>();
        for (int i = 0; i < m_Manager.m_TacticalSlots.Count; ++i)
        {
            if (m_Manager.m_TacticalSlots[i].m_AcceptSlotType == TacticalSlot.SlotType.AttackTowerSlot)
            {
                ret.Add(m_Manager.m_TacticalSlots[i]);
            }
        }
        return ret;
    }
    */
}
