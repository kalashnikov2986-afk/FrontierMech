using System;
using UnityEngine;
using UnityEngine.Events;

//-----------------------------------
// InventoryGameObject
// - 场景中的容器实例（箱子、尸体、列车舱、玩家背包绑定对象等）
//-----------------------------------
public class InventoryGameObject : MonoBehaviour
{
    private InventoryDataInstance m_InventoryDataInstance;
    
    [Header("Interact")]
    [SerializeField] private EntityInteractable m_Interactable; // 可选：你的交互组件

    // 事件
    [Header("Events")]
    public Action<InventoryGameObject> OnInventoryOpened;

    public FeedbackPlayer m_OpenFeedback;
    public FeedbackPlayer m_FirstOpenFeedback;
    private void Awake()
    {
        // 如果有交互组件，可以在这里注册回调，触发打开UI
        if (m_Interactable != null)
        {
            m_Interactable.m_InteractCB += OnOpened;
        }
    }
    public void BindData(InventoryDataInstance data)
    {
        m_InventoryDataInstance = data;
        if (m_InventoryDataInstance.HasWorldPlacement())
        {
            transform.position = m_InventoryDataInstance.GetWorldPosition();
            transform.rotation = Quaternion.Euler(m_InventoryDataInstance.GetWorldEulerAngles());
        }
    }
    public InventoryDataInstance GetData() { return m_InventoryDataInstance; }
    // 对外访问
    public DataAssetInventory GetStaticData() { return m_InventoryDataInstance.GetStaticData(); }
    public InventoryDataInstance GetInstanceData() { return m_InventoryDataInstance; }

    // 被交互时（例如玩家按键），打开UI
    private void OnOpened(UnitCore uc)
    {
        if (m_InventoryDataInstance == null)
            return;
        if (m_InventoryDataInstance.IsLocked())
        {
            // 播放锁定提示，检查钥匙等
            return;
        }
        Debug.Log("OnInteract inventory");
        OnInventoryOpened?.Invoke(this);

        LevelCombatLevelManager.Instance.m_LevelCombatLoot.OpenInventoryGameObject(this);

        if(m_Interactable.GetMarkerDotType() == 0)
        {
            if (m_FirstOpenFeedback != null)
                m_FirstOpenFeedback.PlayFeedback(new FeedbackParam());
        }
        else
        {
            if (m_OpenFeedback != null)
                m_OpenFeedback.PlayFeedback(new FeedbackParam(), () => 
                { 

                });
        }
        if (m_Interactable)
            m_Interactable.SetMarkerDotType(1);
    }
}
