using UnityEngine;
using UnityEngine.UI;

//-----------------------------------
// HitIndicator
// - 单个“受击方向指示器”的可复用组件
// - 负责：旋转、显隐、淡出（无 Update，外部调用 Tick）
// - 仅表现层，不做对象池与冷却管理
//-----------------------------------
public class ScreenDamageHitIndicator : MonoBehaviour
{
    //-----------------------------------
    // 绑定
    //-----------------------------------
    [SerializeField] private RectTransform m_RectTransform;     // 自己或子节点的 RectTransform（Z 轴旋转）
    [SerializeField] private Image m_Image;                     // 可见 Image（alpha 淡出）
    [SerializeField] private bool m_RaycastBlock = false;       // 是否阻挡射线（默认 false）

    //-----------------------------------
    // 参数
    //-----------------------------------
    [Header("Fade")]
    [SerializeField, Range(0.05f, 5f)] private float m_DefaultDuration = 1.0f;   // 未传参时的默认时长
    [SerializeField] private AnimationCurve m_AlphaCurve = AnimationCurve.Linear(0, 1, 1, 0); // t∈[0,1] → alpha

    //-----------------------------------
    // 运行时
    //-----------------------------------
    private float m_Timer = 0f;
    private float m_Duration = 0f;
    private bool m_Active = false;

    public bool IsActive => m_Active;

    //-----------------------------------
    // 生命周期
    //-----------------------------------
    private void Reset()
    {
        m_RectTransform = GetComponent<RectTransform>();
        if (m_Image == null) m_Image = GetComponentInChildren<Image>(true);
    }

    private void Awake()
    {
        if (m_Image != null) m_Image.raycastTarget = m_RaycastBlock;
        HideImmediate();
    }

    //-----------------------------------
    // 外部：激活（角度：度；时长可选）
    //-----------------------------------
    public void Activate(float angleDegree, float duration = -1f)
    {
        if (m_RectTransform == null || m_Image == null) return;

        // Z 轴局部旋转（UI 下一般用 localRotation）
        m_RectTransform.localRotation = Quaternion.Euler(0f, 0f, -angleDegree);

        // 立即显示
        Color c = m_Image.color;
        c.a = 1f;
        m_Image.color = c;
        m_Image.enabled = true;

        m_Duration = (duration > 0f) ? duration : m_DefaultDuration;
        m_Timer = 0f;
        m_Active = true;
    }

    //-----------------------------------
    // 外部：强制重启（用于池满回收）
    //-----------------------------------
    public void ForceRestart(float angleDegree, float duration = -1f)
    {
        Activate(angleDegree, duration);
    }

    //-----------------------------------
    // 外部：逐帧淡出（由管理器传入 dt）
    //-----------------------------------
    public void Tick(float dt)
    {
        if (!m_Active) return;

        m_Timer += dt;
        float t = (m_Duration <= 0f) ? 1f : Mathf.Clamp01(m_Timer / m_Duration);

        // 曲线控制 alpha（0→1 时间，1→0 透明）
        float alpha = Mathf.Clamp01(m_AlphaCurve.Evaluate(t));

        Color c = m_Image.color;
        c.a = alpha;
        m_Image.color = c;

        if (t >= 1f)
        {
            HideImmediate();
        }
    }

    //-----------------------------------
    // 私有：立刻隐藏
    //-----------------------------------
    private void HideImmediate()
    {
        if (m_Image != null)
        {
            m_Image.enabled = false;
        }
        m_Active = false;
        m_Timer = 0f;
        m_Duration = 0f;
    }
}
