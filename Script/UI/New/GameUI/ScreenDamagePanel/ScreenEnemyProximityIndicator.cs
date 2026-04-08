using UnityEngine;
using UnityEngine.UI;

//-----------------------------------
// ScreenEnemyProximityIndicator
// - 单个“敌人靠近提示器”的可复用组件
// - 负责：旋转、显隐、设置 alpha
// - 无 Update，由外部 Panel 逐帧刷新
//-----------------------------------
public class ScreenEnemyProximityIndicator : MonoBehaviour
{
    //-----------------------------------
    // 绑定
    //-----------------------------------
    [SerializeField] private RectTransform m_RectTransform;
    [SerializeField] private Image m_Image;
    [SerializeField] private bool m_RaycastBlock = false;

    //-----------------------------------
    // 运行时
    //-----------------------------------
    private bool m_Active = false;

    public bool IsActive => m_Active;

    //-----------------------------------
    // 生命周期
    //-----------------------------------
    private void Reset()
    {
        m_RectTransform = GetComponent<RectTransform>();

        if (m_Image == null)
        {
            m_Image = GetComponentInChildren<Image>(true);
        }
    }

    private void Awake()
    {
        if (m_Image != null)
        {
            m_Image.raycastTarget = m_RaycastBlock;
        }

        HideImmediate();
    }

    //-----------------------------------
    // 外部：显示/刷新
    //-----------------------------------
    public void Show(float angleDegree, float alpha)
    {
        if (m_RectTransform == null || m_Image == null)
        {
            return;
        }

        m_RectTransform.localRotation = Quaternion.Euler(0f, 0f, -angleDegree);

        Color color = m_Image.color;
        color.a = Mathf.Clamp01(alpha);
        m_Image.color = color;

        bool visible = color.a > 0.001f;
        m_Image.enabled = visible;
        m_Active = visible;
    }

    //-----------------------------------
    // 外部：立即隐藏
    //-----------------------------------
    public void HideImmediate()
    {
        if (m_Image != null)
        {
            m_Image.enabled = false;
        }

        m_Active = false;
    }
}