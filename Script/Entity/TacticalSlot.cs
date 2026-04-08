using System;
using UnityEngine;
//-----------------------------------
//  生成栏位
//----------------------------------
public class TacticalSlot : EntityBase
{
    [System.Flags]
    public enum SlotType
    {
        None = 0,
        MechSlot = 1 << 0,
        AttackTowerSlot = 1 << 1,
        TrainSlot = 1 << 2,
    }
    public SlotType m_AcceptSlotType;
    public Transform m_SpawnParent;
    public int m_Value;
    [Header("列车的栏位索引")]
    [SerializeField]
    private int m_TrainSlotIndex = -1;
    protected override void Awake()
    {
        base.Awake();
        m_Capability = EntityCapability.Selectable;
    }
    public override int GetUsageID()
    {
        return (int)GameConstants.EntityGameUsage.TacticalSlot;
    }
    //-------------------------------------------
    // 选择插槽
    //-------------------------------------------
    public void SetDeployedUnitCore(UnitCore uc)
    {
        m_UnitCore = uc;
    }
    public UnitCore GetDeployedUnitCore()
    {
        return m_UnitCore;
    }
    public void SetDeployedIndex(int value)
    {
        m_Value = value;
    }
    public int GetDeployedIndex()
    {
        return m_Value;
    }
  
    public int GetTrainSlotIndex(){return m_TrainSlotIndex;}
    public void CreateTrain()
    {
        if (m_AcceptSlotType == SlotType.TrainSlot)
        {
            UnitCore uc = GetUnitCore();
            if (uc != null)
            {
                MovementSystemBase moveSys = uc.GetAIMovementSystem();
                moveSys.SetPosition(transform.position);
            }
            //单位创建
            else
            {
                uc = LevelCombatLevelManager.Instance.m_LevelCombatBuild.CreateTrain(this, LevelCombatBuild.CreatePodType.Instant);
            }
        }
    }
    public void CreateUnit()
    {
        if (m_AcceptSlotType == SlotType.MechSlot)
        {
            UnitCore uc = GetUnitCore();
            if (uc != null)
            {
                MovementSystemBase moveSys = uc.GetAIMovementSystem();
                moveSys.SetPosition(transform.position);
            }
            //单位创建
            else
            {
                //InventoryDataInstance inv = GlobalProfileManager.Instance.ActiveProfile.m_Mech;
                uc = LevelCombatLevelManager.Instance.m_LevelCombatBuild.CreateMech(this, LevelCombatBuild.CreatePodType.Instant);
            }
            if (GameMain.Instance.m_bInitialEnterVehicle)
            {
                UnitCore pilot = LevelUnitManager.Instance.GetPlayerPilot();
                if (GameMain.Instance.m_bInitialEnterVehicle)
                    pilot.GetPilotSystem().TryEnter(uc);
            }
            if(GameMain.Instance.m_bInitialDeactiveTrain)
            {
                LevelUnitManager.Instance.GetHoverTrain().gameObject.SetActive(false);
            }
        }
        else if(m_AcceptSlotType == SlotType.AttackTowerSlot)
        {
            UnitCore uc = GetUnitCore();
            if (uc == null)
            {
                uc = LevelCombatLevelManager.Instance.m_LevelCombatBuild.CreateTurret(this, LevelCombatBuild.CreatePodType.Instant);
            }
        }
    }

}
