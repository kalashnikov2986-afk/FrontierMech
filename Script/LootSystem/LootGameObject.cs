using System;
using TMPro;
using UnityEngine;

//-----------------------------------
// LootGameObject
// - 绑定到场景中的物体:掉落在地上的对象
// - 负责：将静态/动态数据体现在 3D/2D 表现上，并提供拾取/使用接口
//-----------------------------------
public class LootGameObject : MonoBehaviour
{
    // 绑定数据
    private LootDataInstance m_LootDataInstance;

    // 事件
    [Header("Events")]
    public Action<LootGameObject> m_OnPicked;

    [SerializeField]
    private EntityInteractable m_Interactable;
    [SerializeField]
    protected GenericObjectHandle m_Handle;
    [SerializeField]
    protected TextMeshPro m_Text;
    private void Awake()
    {
        // 如果有交互组件，可以在这里注册回调，触发打开UI
        if (m_Interactable != null)
        {
            m_Interactable.m_InteractCB += OnPicked;
        }
    }

    //-----------------------------------
    // 对外接口
    //-----------------------------------
    public DataAssetLoot GetStaticData() { return m_LootDataInstance.GetStaticData(); }
    public LootDataInstance GetInstanceData() { return m_LootDataInstance; }
    public void BindData(LootDataInstance data)
    {
        m_LootDataInstance = data;

        if (m_LootDataInstance.IsInWorld())
        {
            transform.position = m_LootDataInstance.GetWorldPosition();
            transform.rotation = Quaternion.Euler(m_LootDataInstance.GetWorldEulerAngles());
            if(m_Text != null)
                m_Text.text = m_LootDataInstance.GetStaticData().GetDisplayName();
        }
        else
        {
            // 容器内物品一般不该有独立LootGameObject
        }
    }

    private void OnPicked(UnitCore uc)
    {
        // 具体 UI 打开逻辑放在监听里做
        if(LevelCombatLevelManager.Instance.m_LevelCombatLoot.PickLootGameObject(this))
        {
            m_OnPicked?.Invoke(this);
            GenericPoolingManager.Instance.RecycleItem(m_Handle);
        }

        Debug.Log("Pick Loot");
    }

    public void SetPosition(Vector3 pos)
    {
        transform.position = pos;
    }

    public void SetRotation(Quaternion rot)
    {
        transform.rotation = rot;
    }
}
