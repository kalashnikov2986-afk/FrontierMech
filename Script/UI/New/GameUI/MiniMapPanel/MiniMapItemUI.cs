using UnityEngine;
using UnityEngine.UI;

public class MiniMapItemUI : MonoBehaviour
{
    public RectTransform m_RectTransform;
    public Image m_Image;

    [Header("Rotation")]
    [Tooltip("FixedUpright: 图标始终朝屏幕上（抵消地图旋转）")]
    public bool m_KeepUpright = true;

    [Tooltip("是否根据目标水平朝向旋转图标")]
    public bool m_FollowWorldYaw = false;
    private Vector3 m_DefaultScale = Vector3.one;
    public enum FollowYawMode
    {
        WorldAligned,   // 屏幕上指向世界朝向：world - map
        MapAligned      // 跟随地图一起转：world
    }

    [Tooltip("FollowWorldYaw=true 时使用：决定是否要减去 mapYaw")]
    public FollowYawMode m_FollowYawMode = FollowYawMode.MapAligned;

    [Tooltip("贴图朝向修正（例如贴图默认朝右/朝上）")]
    public float m_WorldYawOffsetDeg = 0f;

    private Color m_DefaultColor = Color.white;

    private void Awake()
    {
        if (m_Image != null) m_DefaultColor = m_Image.color;
        if (m_RectTransform != null)
        {
            m_DefaultScale = m_RectTransform.localScale;
        }
    }

    public void SetImage(GameConstants.IconIndex iconIndex)
    {
        if (m_Image == null) return;
        m_Image.sprite = PrefabManager.Instance.m_IconSprites[(int)iconIndex];
    }

    public void SetColor(Color color)
    {
        if (m_Image == null) return;
        m_Image.color = color;
    }
    public void SetScale(float scale)
    {
        if (m_RectTransform == null) return;

        // 防御：避免 0 或负数导致不可见/翻转
        if (scale <= 0.001f) scale = 0.001f;

        Vector3 s = m_DefaultScale * scale;
        m_RectTransform.localScale = s;
    }
    public void ResetVisual()
    {
        if (m_Image == null) return;
        m_Image.color = m_DefaultColor;
        m_Image.rectTransform.localRotation = Quaternion.identity;
        if (m_RectTransform != null)
        {
            m_RectTransform.localScale = m_DefaultScale;
        }

    }

    // mapYawDeg   : 小地图根节点旋转（你的 m_CurrentYawDeg）
    // worldYawDeg : 目标物体水平朝向
    public void ApplyRotation(float mapYawDeg, float worldYawDeg)
    {
        if (m_Image == null) return;

        float z;

        if (!m_FollowWorldYaw)
        {
            // 只做 FixedUpright
            z = m_KeepUpright ? -mapYawDeg : 0f;
        }
        else
        {
            // FollowWorldYaw：必须使用 worldYawDeg
            if (m_FollowYawMode == FollowYawMode.WorldAligned)
            {
                // A) 屏幕上保持世界方向
                z = worldYawDeg - mapYawDeg + m_WorldYawOffsetDeg;
            }
            else
            {
                // B) 跟着地图一起转（你描述更像这个）
                z = -worldYawDeg + m_WorldYawOffsetDeg;
            }

            // 注意：FollowWorldYaw 时一般不再额外叠加 m_KeepUpright，
            // 因为这会让语义混乱（箭头到底想指哪儿）。
        }

        m_Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, z);
    }
}
