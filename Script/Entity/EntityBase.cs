using HighlightPlus;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

//-----------------------------------
//  实体基类（含 Selectable 四状态：Hover/UnHover/Select/Deselect）
//-----------------------------------
public abstract class EntityBase : MonoBehaviour
{
    //-----------------------------------
    // 实体能力（bitmask）
    //-----------------------------------
    [Flags]
    public enum EntityCapability
    {
        None = 0,
        Selectable = 1 << 0,
        Grid = 1 << 1,
        Interactable = 1 << 2,
    }

    //---------------------------------
    //基础属性
    public string m_EntityName;
    protected UnitCore m_UnitCore;

    [Header("内部组ID")]
    public int m_GroupID;

    [Header("基础能力位（Capabilities）")]
    [SerializeField]
    protected EntityCapability m_Capability = EntityCapability.None;
    public EntityCapability GetEntityCapability() { return m_Capability; }

    protected Vector3 m_PreviousPosition;
    protected Vector3 m_CurrentVelocity;
    [Header("图标显示位")]
    public GameConstants.EntityVisualMarkerMask m_VisualMakerMask;
    public bool IsVisualMarker(GameConstants.EntityVisualMarkerMask bitmask)
    {
        return (((int)m_VisualMakerMask & (int)bitmask) != 0);
    }
    [Header("图标枚举")]
    public GameConstants.IconIndex m_IconIndex = GameConstants.IconIndex.None;
    [Header("图标是否旋转")]
    public bool m_IconFollowWorldYaw = false;
    [Header("图标颜色")]
    public Color m_ColorIcon = Color.white;
    [Header("图标大小(Minimap)")]
    public float m_Scale = 1.0f;

    [Header("OnHUD最小缩放(0=不限制)")]
    public float m_OnHUDMin = 0.0f;

    [Header("OnHUD最大缩放(0=不限制)")]
    public float m_OnHUDMax = 0.0f;

    private int m_MarkerDotType = 0;
    [SerializeField]
    private float m_MarkerHeightOffset = 0.0f;
    // Grid
    public Vector2Int? CurrentCell { get; set; }
    private MarkerUIItem m_MarkerUI;
    //---------------------------------


    //---------------------------------
    public enum InteractState
    {
        NotInteracted,
        Interacted,
    }
    //交互属性
    protected UnitCore m_Interactor;
    protected float m_CurInteractTime;
    [SerializeField]
    protected float m_TotalInteractTime = 0.5f;
    [SerializeField]
    protected InteractState m_InteractState = InteractState.NotInteracted;
    private Coroutine m_ResetInteractRoutine;
    [SerializeField]
    protected FeedbackPlayer m_InteractFeedback;
    [SerializeField]
    protected FeedbackPlayer m_ResetInteractFeedback;
    [SerializeField]
    protected ProcessFeedbackPlayer m_InteractingFeedbackPlayer;
    protected bool m_FirstInteracted = false;
    [SerializeField]
    protected bool m_FirstInteractFeedbackOnly = true;
    //预交互回调
    public event Func<UnitCore, bool> m_CheckInteractCB;
    //交互回调
    public UnityEvent m_InteractTrigger;
    public event Action<UnitCore> m_InteractCB;
    [SerializeField]
    protected float m_AutoResetTime = -1;
    [SerializeField]
    private bool m_bEnableInteract = true;
    private bool m_bFirstShowMarker = true;
    //--------------------------------------------

    //--------------------------------------------
    //鼠标/GamePad 选择参数
    [Header("Selectable开关/权重")]
    [SerializeField] private bool m_bEnableSelected = true;
    [SerializeField] private int m_SelectionPriority = 0;

    [Header("Scoring Weights (Gamepad)")]
    [Tooltip("方向相似性阈值（与输入方向点积<该阈值的目标被忽略）")]
    [Range(0.0f, 1.0f)]
    [SerializeField] private float m_DirectionThreshold = 0.5f;

    [Tooltip("距离衰减权重；综合评分=dot - distance*weight")]
    [SerializeField] private float m_DistanceWeight = 0.01f;

    [Header("Highlight (Optional)")]
    [SerializeField] protected HighlightEffect m_Highlight;

    [Header("Feedback")]
    [SerializeField] private FeedbackPlayer m_OnHoverFeedback;
    [SerializeField] private FeedbackPlayer m_OnUnHoverFeedback;
    [SerializeField] private FeedbackPlayer m_OnSelectFeedback;
    [SerializeField] private FeedbackPlayer m_OnDeselectFeedback;

    [Header("Collision/Active Feedback (Optional)")]
    [SerializeField] private FeedbackPlayer m_CollideFeedback;
    [SerializeField] private FeedbackPlayer m_ActiveFeedback;
    [SerializeField] private FeedbackPlayer m_DeactiveFeedback;
    //回调
    public event Action<EntityBase> OnHoverEvent;       // 悬停进入
    public event Action<EntityBase> m_OnUnHoverEvent;   // 悬停离开
    public event Action<EntityBase> m_OnSelectEvent;    // 被选中
    public event Action<EntityBase> m_OnDeselectEvent;  // 取消选中

    private bool m_bIsSelected = false;
    private bool m_bIsHovered = false;
    //--------------------------------------------


    protected virtual void Awake()
    {
        m_PreviousPosition = transform.position;
    }

    protected virtual void OnEnable()
    {
        if (LevelEntityManager.Instance)
            LevelEntityManager.Instance.RegisterEntity(this);
        else
            Debug.LogWarning(name + " not found EntityManager.");

        Active(true);
        if(m_ResetInteractRoutine != null)
        {
            StopCoroutine(m_ResetInteractRoutine);
            m_ResetInteractRoutine = null;
        }
        m_InteractState = InteractState.NotInteracted;
    }

    protected virtual void OnDisable()
    {
        if (LevelEntityManager.Instance)
            LevelEntityManager.Instance.UnregisterEntity(this);
        else
            Debug.LogWarning(name + " not found EntityManager.");

        // 组件失活时确保取消悬停与选中态
        if (m_bIsHovered) OnHover(false);
        if (m_bIsSelected) OnSelected(false);

        Active(false);
    }

    protected virtual void Update()
    {
        Vector3 deltaPosition = transform.position - m_PreviousPosition;
        float dt = Mathf.Max(Time.deltaTime, 0.000001f);
        m_CurrentVelocity = deltaPosition / dt;
        m_PreviousPosition = transform.position;
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        if (m_CollideFeedback != null)
        {
            if (collision.gameObject.layer == GameConstants.GroundLayerIndex
                || collision.gameObject.layer == GameConstants.ObstacleLayerIndex)
            {
                if (!m_CollideFeedback.IsPlaying())
                {
                    FeedbackParam param = new FeedbackParam();
                    m_CollideFeedback.PlayFeedback(param);
                }
            }
        }
    }

    //============================== 基础访问器 ==============================
    public int GetGroupID() { return m_GroupID; }
    public Vector3 GetVelocity() { return m_CurrentVelocity; }
    public virtual void SetUnitCore(UnitCore unit) { m_UnitCore = unit; }
    public UnitCore GetUnitCore() { return m_UnitCore; }
    public int GetIconIndex() { return (int)m_IconIndex; }
    public Color GetIconColor() { return m_ColorIcon; }
    public bool GetIconFollowWorldYaw() { return m_IconFollowWorldYaw; }
    public float GetIconScale() { return m_Scale; }
    public float GetOnHUDMin() { return m_OnHUDMin; }
    public float GetOnHUDMax() { return m_OnHUDMax; }
    public abstract int GetUsageID();

    //-----------------------------------
    // 位标志判断
    //-----------------------------------
    public bool IsCapable(EntityCapability bitmask) { return (m_Capability & bitmask) == bitmask; }

    //-----------------------------------
    // 选择属性
    //-----------------------------------
    public bool IsSelectable()
    {
        return IsCapable(EntityCapability.Selectable) && m_bEnableSelected && isActiveAndEnabled;
    }
    public bool IsInteractable()
    {
        return IsCapable(EntityCapability.Interactable) && m_bEnableInteract && isActiveAndEnabled;
    }
    //-----------------------------------
    // 悬停切换（由管理器驱动）
    //-----------------------------------
    public virtual void OnHover(bool v)
    {
        if (!IsSelectable() && v) return;          // 不可选时不允许进入悬停
        if (m_bIsHovered == v) return;
        m_bIsHovered = v;

        // 仅“高亮”不显示选中框
        if (m_Highlight != null)
        {
            m_Highlight.highlighted = v;
            // 不改 isSelected
        }

        if (v)
        {
            if (m_OnHoverFeedback != null) m_OnHoverFeedback.PlayFeedback(new FeedbackParam());
            if (OnHoverEvent != null) OnHoverEvent(this);
        }
        else
        {
            if (m_OnUnHoverFeedback != null) m_OnUnHoverFeedback.PlayFeedback(new FeedbackParam());
            if (m_OnUnHoverEvent != null) m_OnUnHoverEvent(this);
        }
    }

    //-----------------------------------
    // 选中切换（由管理器驱动）
    //-----------------------------------
    public virtual void OnSelected(bool v)
    {
        if (!IsSelectable() && v) return;          // 不可选时不允许选中
        if (m_bIsSelected == v) return;
        m_bIsSelected = v;

        if (m_Highlight != null)
        {
            m_Highlight.isSelected = v;
            // 选中时通常也可保持 highlighted=true，这里交由管理器按需设置
        }

        if (v)
        {
            if (m_OnSelectFeedback != null) m_OnSelectFeedback.PlayFeedback(new FeedbackParam());
            if (m_OnSelectEvent != null) m_OnSelectEvent(this);
        }
        else
        {
            if (m_OnDeselectFeedback != null) m_OnDeselectFeedback.PlayFeedback(new FeedbackParam());
            if (m_OnDeselectEvent != null) m_OnDeselectEvent(this);
        }
    }

    //-----------------------------------
    // Inspector 快速禁用/启用选择能力
    //-----------------------------------
    public void SetEnableSelectable(bool v)
    {
        m_bEnableSelected = v;
        if (!m_bEnableSelected)
        {
            if (m_bIsHovered) OnHover(false);
            if (m_bIsSelected) OnSelected(false);
        }
    }

    //-----------------------------------
    // 选择权重 Getter
    //-----------------------------------
    public int GetSelectionPriority() { return m_SelectionPriority; }
    public float GetDirectionThreshold() { return m_DirectionThreshold; }
    public float GetDistanceWeight() { return m_DistanceWeight; }

    //============================== 工具 ==============================
    protected Vector2Int GetCellXZ(Vector3 position, int gridSize)
    {
        int divisor = Mathf.Max(1, gridSize);
        int x = Mathf.FloorToInt(position.x / divisor);
        int y = Mathf.FloorToInt(position.z / divisor);
        return new Vector2Int(x, y);
    }

    private void Active(bool v)
    {
        if (v)
        {
            if (m_DeactiveFeedback != null) m_DeactiveFeedback.Stop();
            if (m_ActiveFeedback != null) m_ActiveFeedback.PlayFeedback(new FeedbackParam());
        }
        else
        {
            if (m_ActiveFeedback != null) m_ActiveFeedback.Stop();
            if (m_DeactiveFeedback != null) m_DeactiveFeedback.PlayFeedback(new FeedbackParam());
        }
    }

    //----------------------------------------
    //交互属性
    //----------------------------------------
    public virtual bool StartInteract(PlayerInteractionSystem pis, out float time, Action callback) 
    {
        m_Interactor = pis.GetUnitCore();
        time = 0;
        if (m_CheckInteractCB != null)
        {
            bool bCanInteract = m_CheckInteractCB(pis.GetUnitCore());
            if (!bCanInteract)
                return false;
        }
        if (!m_bEnableInteract)
            return false;
        if (m_InteractState == InteractState.Interacted)
        {
            return false;
        }
        m_CurInteractTime = 0;
        if (m_InteractState == InteractState.NotInteracted && pis == LevelUnitManager.Instance.GetCurrentControl().GetPlayerInteractionSystem())
        {
            time = m_TotalInteractTime;

            if (((m_FirstInteractFeedbackOnly && !m_FirstInteracted) || !m_FirstInteractFeedbackOnly) && m_InteractingFeedbackPlayer != null)
            {
                m_InteractingFeedbackPlayer.BeginProcess(new FeedbackParam());
            }

            return true;
        }

        return false;
    }

    public virtual bool UpdateInteract(PlayerInteractionSystem pis, out float rate)
    {
        m_CurInteractTime += Time.deltaTime;
        rate = m_CurInteractTime / m_TotalInteractTime;

        if(((m_FirstInteractFeedbackOnly && !m_FirstInteracted) || !m_FirstInteractFeedbackOnly) && m_InteractingFeedbackPlayer != null)
        {
            m_InteractingFeedbackPlayer.UpdateProcess(rate);
            if (rate >= 1.0f)
            {
                m_InteractingFeedbackPlayer.CompleteProcess();
                m_FirstInteracted = true;
            }
        }
        
        return true;
    }
    public virtual string InteractionPrompt(PlayerInteractionSystem pis)
    {
        if (m_InteractState == InteractState.Interacted || !m_bEnableInteract)
        {
            return null;
        }
        return "Press";
    }

    public virtual void StopInteract(PlayerInteractionSystem playerInteractionSystem)
    {
        m_CurInteractTime = 0;

        if (((m_FirstInteractFeedbackOnly && !m_FirstInteracted) || !m_FirstInteractFeedbackOnly) && m_InteractingFeedbackPlayer != null)
        {
            m_InteractingFeedbackPlayer.CancelProcess();
        }
    }

    public virtual void CompleteInteract(PlayerInteractionSystem playerInteractionSystem)
    {
        m_InteractState = InteractState.Interacted;

        if (m_InteractFeedback)
        {
            m_InteractFeedback.PlayFeedback(new FeedbackParam());
        }
        m_InteractTrigger?.Invoke();
        m_InteractCB?.Invoke(playerInteractionSystem.GetUnitCore());
        if (m_AutoResetTime > 0)
            m_ResetInteractRoutine = StartCoroutine(ResetTrigger(m_AutoResetTime));
        else if(m_AutoResetTime == 0)
            ResetInteract();
    }
    private IEnumerator ResetTrigger(float time)
    {
        yield return new WaitForSeconds(time);
        ResetInteract();
        m_ResetInteractRoutine = null;
    }
    public void ResetInteract()
    {
        m_InteractState = InteractState.NotInteracted;
        if (m_ResetInteractFeedback)
        {
            m_ResetInteractFeedback.PlayFeedback(new FeedbackParam());
        }
    }
    public void ManuallySetInteract()
    {
        m_InteractState = InteractState.Interacted;
        if (m_InteractFeedback)
        {
            m_InteractFeedback.PlayFeedback(new FeedbackParam());
        }
    }
    public virtual void OnHoverInteract(bool v)
    {
        if (v && !IsInteractable())
            return;
        if (m_Highlight)
        {
            if (v)
            {
                m_Highlight.outline = 1.0f;
            }
            else
            {
                m_Highlight.outline = 0;
            }
            m_Highlight.SetHighlighted(false);
            m_Highlight.SetHighlighted(true);
        }
    }

    public int GetMarkerDotType() { return m_MarkerDotType; }
    public void SetMarkerDotType(int type) { m_MarkerDotType = type; }
    public Vector3 GetMarkerOffset()
    {
        return new Vector3(0, m_MarkerHeightOffset, 0);
    }

    public UnitCore GetInteractor()
    {
        return m_Interactor;
    }

    public void SetMarker(MarkerUIItem markerUIItem)
    {
        m_MarkerUI = markerUIItem;
        if(m_bFirstShowMarker)
        {
            m_bFirstShowMarker = false;
            markerUIItem.PlayScaleFx();
            GameMain.Instance.StartDelayedTimeCall(0.28f, () => { markerUIItem.PlayFlashFx(); });
           
        }
    }
    public MarkerUIItem GetMarker()
    {
        return m_MarkerUI;
    }
}
