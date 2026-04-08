//-----------------------------------
// ScreenEffectItem (Multi Images)
//-----------------------------------
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public enum ScreenEffectType
{
    Skill = 0,
    Ultimate = 1,
    PositiveBuff = 2,
    NegativeBuff = 3,
    Bad = 4,
}

public class ScreenEffectItem : MonoBehaviour
{
    //-----------------------------------
    // 目标
    //-----------------------------------
    [SerializeField] private List<Image> m_Images = new List<Image>();

    [Header("Collect")]
    [SerializeField] private bool m_bAutoCollectChildren = false;

    //-----------------------------------
    // 常量
    //-----------------------------------
    private const float k_Epsilon = 0.0001f;

    //-----------------------------------
    // 缓存：初始颜色
    //-----------------------------------
    private struct ImageBase
    {
        public Image m_Image;
        public Color m_BaseColor;
    }

    private List<ImageBase> m_Bases = new List<ImageBase>();
    private bool m_bCached = false;

    //-----------------------------------
    //
    //-----------------------------------
    private void Awake()
    {
        CacheBaseColors();
    }

    private void OnEnable()
    {
        // 如果你有动态替换Image颜色的情况，可改成每次Enable都重缓存
        if (!m_bCached)
            CacheBaseColors();
    }

    //-----------------------------------
    // 缓存初始值
    //-----------------------------------
    private void CacheBaseColors()
    {
        if (m_bAutoCollectChildren)
        {
            m_Images.Clear();
            Image[] images = GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; ++i)
            {
                if (images[i] != null)
                    m_Images.Add(images[i]);
            }
        }

        m_Bases.Clear();

        for (int i = 0; i < m_Images.Count; ++i)
        {
            Image img = m_Images[i];
            if (img == null)
                continue;

            ImageBase ib = new ImageBase();
            ib.m_Image = img;
            ib.m_BaseColor = img.color;

            m_Bases.Add(ib);
        }

        m_bCached = true;
    }

    //-----------------------------------
    // 乘法应用：final = base * mul
    //-----------------------------------
    public void ApplyMul(Color mulColor, float mulAlpha)
    {
        mulAlpha = Mathf.Clamp01(mulAlpha);

        for (int i = 0; i < m_Bases.Count; ++i)
        {
            Image img = m_Bases[i].m_Image;
            if (img == null)
                continue;

            Color baseColor = m_Bases[i].m_BaseColor;

            Color finalColor = new Color(
                baseColor.r * mulColor.r,
                baseColor.g * mulColor.g,
                baseColor.b * mulColor.b,
                baseColor.a * mulColor.a * mulAlpha
            );

            img.color = finalColor;
        }

        bool bVisible = (mulAlpha * mulColor.a) > k_Epsilon;
        if (gameObject.activeSelf != bVisible)
            gameObject.SetActive(bVisible);
    }

    public float GetCurrentMulAlpha()
    {
        // 这是“当前乘法后的alpha”，一般用不到；需要的话可保留
        for (int i = 0; i < m_Bases.Count; ++i)
        {
            Image img = m_Bases[i].m_Image;
            if (img == null)
                continue;

            return img.color.a;
        }
        return 0f;
    }

    public void ResetToBase()
    {
        for (int i = 0; i < m_Bases.Count; ++i)
        {
            Image img = m_Bases[i].m_Image;
            if (img == null)
                continue;

            img.color = m_Bases[i].m_BaseColor;
        }

        // base 是否可见交给你的原始状态；这里不强制 SetActive
    }

    public void ForceHide()
    {
        // 不破坏 base，只是把乘法alpha置0
        ApplyMul(Color.white, 0f);
    }
}