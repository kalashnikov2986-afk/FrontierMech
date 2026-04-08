using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//-------------------------------
// 游戏阶段实现
//-------------------------------
public class CombatLevelGamePlayPhase : CombatLevelPhase
{
    //private float m_ResourceCollectionTimer = 0f;
    //private float m_ResourceCollectionInterval = 5f; // 每5秒收集一次
    public CombatLevelGamePlayPhase() : base() { }

    public override void EnterPhase(float blackTime, float fadeTime)
    {
        LevelUIManager.Instance.m_CommonUI.m_ScreenFaderPanel.FadeFromBlack(blackTime);
        // 进入游戏阶段
        GameMain.Instance.RequestLockCursor(true, GameMain.LockLevel.GamePhase);
        //GameMain.Instance.LockCursor(true); // 锁定鼠标
        // 初始化玩家和敌人逻辑
        LevelUIManager.Instance.m_CombatUI.gameObject.SetActive(true);
        for (int i = 0; i < LevelCombatLevelManager.Instance.m_TacticalSlots.Count; i++)
        {
            LevelCombatLevelManager.Instance.m_TacticalSlots[i].CreateTrain();
        }
        for (int i = 0; i < LevelCombatLevelManager.Instance.m_TacticalSlots.Count; i++)
        {
            LevelCombatLevelManager.Instance.m_TacticalSlots[i].CreateUnit();
        }
        LevelCombatTimer.Config config = new LevelCombatTimer.Config();
        config.m_CountUp = true;
        config.m_IncludeEndMilestone = false;
        LevelCombatLevelManager.Instance.m_LevelCombatTimer.Set(config);
        LevelCombatLevelManager.Instance.m_LevelCombatTimer.Start();
        /*
        //战术界面
        //LevelUIManager.Instance.m_TacticalUI.Show(false);
        //显示游戏界面
        LevelUIManager.Instance.m_CombatUI.gameObject.SetActive(true);
        
        if (GameMain.Instance.m_bInitialEnterVehicle || GameMain.Instance.m_bInitialCreateMech)
        {
            //单位归位
            for (int i = 0; i < LevelCombatLevelManager.Instance.m_TacticalSlots.Count; i++)
            {
                if (LevelCombatLevelManager.Instance.m_TacticalSlots[i].m_AcceptSlotType == TacticalSlot.SlotType.MechSlot)
                {
                    UnitCore uc = LevelCombatLevelManager.Instance.m_TacticalSlots[i].GetUnitCore();
                    if (uc != null && !uc.GetBasicSystem().IsDead())
                    {
                        MovementSystemBase moveSys = uc.GetAIMovementSystem();
                        moveSys.SetPosition(LevelCombatLevelManager.Instance.m_TacticalSlots[i].transform.position);
                    }
                }
            }
            //单位创建
            for (int i = 0; i < LevelCombatLevelManager.Instance.m_TacticalSlots.Count; i++)
            {
                if (LevelCombatLevelManager.Instance.m_TacticalSlots[i].m_AcceptSlotType == TacticalSlot.SlotType.MechSlot)
                {
                    UnitCore uc = LevelCombatLevelManager.Instance.m_TacticalSlots[i].GetUnitCore();
                    if (uc == null)
                    {
                        MechBuildConfig config = GlobalPlayerProfileManager.Instance.GetCurrentProfile().GetDeployedMech();
                        uc = LevelCombatLevelManager.Instance.m_LevelCombatBuild.SelectDeployMechItem(config, LevelCombatLevelManager.Instance.m_TacticalSlots[i], LevelCombatLevelManager.Instance.m_TacticalSlots[i].m_SpawnParent);
                        LevelUnitManager.Instance.SetWanderMech(uc);
                    }
                }
            }
        }
        //创建组队
        AITeam playerTeam = null;
        for (int i = 0; i < LevelCombatLevelManager.Instance.m_TacticalSlots.Count; i++)
        {
            if(GameMain.Instance.m_bInitialEnterVehicle || GameMain.Instance.m_bInitialCreateMech)
            {
                if (LevelCombatLevelManager.Instance.m_TacticalSlots[i].m_AcceptSlotType == TacticalSlot.SlotType.MechSlot)
                {
                    UnitCore mech = LevelCombatLevelManager.Instance.m_TacticalSlots[i].GetDeployedUnitCore();
                    UnitCore uc = LevelUnitManager.Instance.GetCurrentControl();
                    if (GameMain.Instance.m_bInitialEnterVehicle)
                        uc.GetPilotSystem().TryEnter(mech);
                    playerTeam = mech.GetPawnAISystem().GetTeam();
                    if (mech != null && mech.GetPawnAISystem().GetTeam() == null)
                    {
                        AITeam team = LevelTeamManager.Instance.CreateTeam(GameConstants.Side.SideA, true);
                        team.AddMember(mech.GetPawnAISystem());
                        team.SetTeamData(LevelCombatLevelManager.Instance.m_PlayerTeamDataTemplate);
                        ITeamLongTermTaskParam iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(mech.transform.position, mech.transform.forward, 100.0f));
                        team.RequestAssignTeamTask(iTask);
                        //ITeamLongTermTaskParam iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateIdleTask());
                        //team.RequestAssignTeamTask(iTask);
                        //mech.GetSubSystem<BasicSystem>().PlayHighlight( BasicSystem.HighlightState.false);
                        playerTeam = team;
                    }
                    break;
                }
            }
            
        }
        int followOffsetIndex = 0;
        //创建队伍分配任务
        for (int i = 0; i < LevelCombatLevelManager.Instance.m_TacticalSlots.Count; i++)
        {
            if (LevelCombatLevelManager.Instance.m_TacticalSlots[i].m_AcceptSlotType == TacticalSlot.SlotType.AttackTowerSlot)
            {
                UnitCore mech = LevelCombatLevelManager.Instance.m_TacticalSlots[i].GetDeployedUnitCore();
                if (mech != null && mech.GetPawnAISystem().GetTeam() == null && mech.GetUnitCoreType() == GameConstants.UnitCoreType.UnitCoreTypeControllable)
                {
                    AITeam team = LevelTeamManager.Instance.CreateTeam(GameConstants.Side.SideA, true);
                    team.AddMember(mech.GetPawnAISystem());
                    team.SetTeamData(LevelCombatLevelManager.Instance.m_PlayerTeamDataTemplate);
                    ITeamLongTermTaskParam iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateFollowTask(playerTeam, FormationOffsets.GetOffset((GameConstants.FormationOffset)followOffsetIndex)));
                    ++followOffsetIndex;
                    team.RequestAssignTeamTask(iTask);
                    //mech.GetSubSystem<BasicSystem>().PlayHighlight(false, GameConstants.Instance.m_HighlightBlue);
                }
                else if (mech != null && mech.GetPawnAISystem().GetTeam() == null && mech.GetUnitCoreType() == GameConstants.UnitCoreType.UnitCoreTypeControllableUpgrade)
                {
                    AITeam team = LevelTeamManager.Instance.CreateTeam(GameConstants.Side.SideA, true);
                    team.AddMember(mech.GetPawnAISystem());
                    team.SetTeamData(LevelCombatLevelManager.Instance.m_PlayerTeamDataTemplate);
                    ITeamLongTermTaskParam iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(mech.transform.position, mech.transform.forward, 50.0f));
                    team.RequestAssignTeamTask(iTask);
                    //mech.GetSubSystem<BasicSystem>().PlayHighlight(false, GameConstants.Instance.m_HighlightBlue);
                }
            }
        }
        */


        // 设置战术视角
        LevelCameraManager.Instance.SetCameraView(LevelCameraManager.ViewMode.TPS);
        

    }

    public override void UpdatePhase()
    {
        // 更新游戏阶段逻辑
        /*
        m_ResourceCollectionTimer += Time.deltaTime;
        if (m_ResourceCollectionTimer >= m_ResourceCollectionInterval)
        {
            m_ResourceCollectionTimer = 0f;
            CollectResourceFromResourceTowers();
        }
        */
        // 其他更新逻辑...

        //UpdatePCController();
    }
    //private void UpdatePCController()
    //{

    //}
    /*
    private void CollectResourceFromResourceTowers()
    {
        int totalGain = 0;

        foreach (TowerSystem tower in LevelCombatLevelManager.Instance.m_BuildTowers)
        {
            if (tower == null) continue;

            TowerBuildConfig config = tower.GetConfig();

            int gain = tower.GetResourceGainFromTower();
            totalGain += gain;
        }

        if (totalGain > 0)
        {
            LevelCombatLevelManager.Instance.m_LevelCombatEconomy.AddCombatResource(totalGain);
            Debug.Log($"获得资源塔收益: +{totalGain}");
        }
    }

    */
    public override void ExitPhase()
    {
        //CollectResourceFromResourceTowers();
        // 退出游戏阶段逻辑
    }

    public void ReportCombat()
    {

        GlobalAudioManager.Instance.OnEnemySpotted();
    }
    public void ReportPeace()
    {

        GlobalAudioManager.Instance.OnSituationClear();
    }
    public override Phase GetPhase()
    {
        return Phase.GamePlayPhase;
    }
}
