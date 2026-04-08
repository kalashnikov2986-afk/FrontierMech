//-----------------------------------
// PreloadWeaponToUnit
// - 用于“非正常加载流程”——场景中直接摆放带武器的机体时，
//   在开局把这些已有武器注册给 SlotWeaponSystem（跳过数据驱动）
// - 典型用例：关卡里直接拖一个带武器的机甲预制体，不走存档/配置表
//-----------------------------------
using UnityEngine;

public class PreloadWeaponToUnit : MonoBehaviour
{
    //-----------------------------------
    // WeaponSlot
    // - 描述一个用于 Editor 预摆放的武器与其槽位映射
    //-----------------------------------
    [System.Serializable]
    public class WeaponSlot
    {
        public GameConstants.BodyPartIndex slot; // 要装到哪个槽位
        public WeaponBodyPartSelector weapon;         // 已经挂在场景上的武器对象
        public int uiIndex;                           // 给 UI 用的排序标记
    }

    public WeaponSlot[] m_Weapons; // Editor 配置的武器列表（不走数据）

    //-----------------------------------
    // Start
    // - 调用 SlotWeaponSystem 的“已有武器接管”流程
    // - 让这些 Editor 直接摆的武器生效
    //-----------------------------------
    private void Start()
    {
        UnitCore uc = GetComponent<UnitCore>();
        SlotWeaponSystem slotSys = uc.GetSlotWeaponSystem();
        if (slotSys != null)
        {
            slotSys.LoadExistingWeapon();
        }
    }
}
