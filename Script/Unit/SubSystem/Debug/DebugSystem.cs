using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

// ==================================================
// 单单位开发期调试 UI（轻量、低 GC）
// 世界空间 UI：跟随单位锚点、自动 billboard 面向摄像机
// 可控刷新频率、距离可见、全局/本地开关
// 注意：
// 1. 当前版本“隐藏 UI”只影响显示，不影响文本内容更新
// 2. 即使当前不可见，AddLine / SetKV / AddText 仍会写入 m_Text
// ==================================================
public class DebugSystem : UnitSystemBase
{
    [Header("Prefab/Binding")]
    [SerializeField]
    private string m_DebugUIPrefabName = "DebugUI";

    [SerializeField]
    private string m_TextComponentPath = "";

    [Header("Placement")]
    [SerializeField]
    private Vector3 m_LocalOffset = Vector3.zero;

    [SerializeField]
    private bool m_BillboardToCamera = true;

    [SerializeField]
    private bool m_AlwaysUpright = true;

    [Header("Visibility")]
    [SerializeField]
    private bool m_EnabledByDefault = true;

    //[SerializeField]
    //private float m_MaxVisibleDistance = 80.0f;

    [SerializeField]
    private float m_UpdateInterval = 0.05f;

    [Header("Text Style")]
    [SerializeField]
    private Color m_TextColor = Color.white;

    // ==================================================
    // 运行时组件/状态
    // ==================================================

    private GameObject m_UIInstance = null;
    private TextMeshProUGUI m_Text = null;
    private Transform m_Anchor = null;
    private Camera m_MainCam = null;

    private StringBuilder m_Buffer = new StringBuilder(256);
    private float m_NextTickTime = 0.0f;
    private bool m_IsVisible = false;
    private bool m_LocalEnabled = false;
    private bool m_GlobalEnabledCached = true;

    // ==================================================
    // 生命周期
    // ==================================================

    protected override void OnUnitSystemAwake()
    {
        // 1) 全局开关
        if (GameConstants.Instance != null)
        {
            m_GlobalEnabledCached = GameConstants.Instance.m_UnitDebugUI;
        }

        // 2) 绑定锚点：优先可视节点；否则创建临时锚点
        Transform eye = m_UnitCore.GetAttachment().m_VisualNode;
        if (eye != null)
        {
            m_Anchor = eye;
        }
        else
        {
            GameObject tempAnchor = new GameObject("DebugAnchor");
            tempAnchor.transform.SetParent(m_UnitCore.transform, false);
            tempAnchor.transform.localPosition = new Vector3(0.0f, 5.0f, 0.0f);
            m_Anchor = tempAnchor.transform;
        }

        // 3) 实例化 UI
        if (PrefabManager.Instance != null)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab(PrefabGroup.Common, m_DebugUIPrefabName);
            if (prefab != null)
            {
                m_UIInstance = GameObject.Instantiate(
                    prefab,
                    Vector3.zero,
                    Quaternion.identity,
                    m_UnitCore.transform);
            }
        }

        if (m_UIInstance == null)
        {
            Debug.LogWarning("DebugSystem: DebugUI prefab not found or PrefabManager missing.");
            return;
        }

        // 4) 定位/朝向与文本组件
        m_UIInstance.transform.localRotation = Quaternion.identity;
        m_UIInstance.transform.position = m_Anchor.position + m_LocalOffset;

        if (!string.IsNullOrEmpty(m_TextComponentPath))
        {
            Transform found = m_UIInstance.transform.Find(m_TextComponentPath);
            if (found != null)
            {
                m_Text = found.GetComponent<TextMeshProUGUI>();
            }
        }

        if (m_Text == null)
        {
            m_Text = m_UIInstance.GetComponentInChildren<TextMeshProUGUI>();
        }

        // 5) 文本样式
        if (m_Text != null)
        {
            m_Text.color = m_TextColor;
            m_Text.text = string.Empty;
        }

        // 6) 摄像机 & 显隐初始化
        m_MainCam = Camera.main;
        m_LocalEnabled = m_EnabledByDefault;
    }

    protected override void OnInitialize()
    {
        m_Buffer.Length = 0;
        m_NextTickTime = 0.0f;

        if (m_UIInstance != null)
        {
            m_UIInstance.SetActive(true);
        }
    }

    protected override void OnUninitialize()
    {
        m_Buffer.Length = 0;
    }

    protected override void OnUnitSystemUpdate()
    {
        if (Time.time < m_NextTickTime)
        {
            return;
        }

        m_NextTickTime = Time.time + Mathf.Max(0.01f, m_UpdateInterval);

        // 注意：
        // 这里不再因为不可见就 return
        // 隐藏只影响显示，不影响位置同步和后续文本写入
        if (m_UIInstance != null && m_Anchor != null)
        {
            m_UIInstance.transform.position = m_Anchor.position + m_LocalOffset;
        }
    }

    protected override void OnUnitSystemLateUpdate()
    {
        // billboard 仍然只在可见时更新即可
        if (m_IsVisible && m_UIInstance != null && m_BillboardToCamera)
        {
            if (m_MainCam == null)
            {
                m_MainCam = Camera.main;
            }

            if (m_MainCam != null)
            {
                if (m_AlwaysUpright)
                {
                    Vector3 toCam = m_UIInstance.transform.position - m_MainCam.transform.position;
                    toCam.y = 0.0f;
                    if (toCam.sqrMagnitude > 0.0001f)
                    {
                        m_UIInstance.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                    }
                }
                else
                {
                    m_UIInstance.transform.rotation = Quaternion.LookRotation(
                        m_UIInstance.transform.position - m_MainCam.transform.position);
                }
            }
        }

        // 一帧一清，下一帧重新写
        m_Buffer.Length = 0;
    }

    // ==================================================
    // 文本写入 API
    // ==================================================

    /// <summary>
    /// 添加原样文本（不自动换行）
    /// </summary>
    public void AddText(string raw)
    {
        if (raw == null)
        {
            return;
        }

        m_Buffer.Append(raw);
        FlushIfPossible();
    }

    /// <summary>
    /// 添加一行文本（自动换行）
    /// </summary>
    public void AddLine(string line)
    {
        if (line == null)
        {
            return;
        }

        m_Buffer.AppendLine(line);
        FlushIfPossible();
    }

    /// <summary>
    /// 添加 key:value 行（可选颜色）
    /// </summary>
    public void SetKV(string key, string value, string hexColor = null)
    {
        if (string.IsNullOrEmpty(key))
        {
            return;
        }

        if (!string.IsNullOrEmpty(hexColor))
        {
            m_Buffer.Append("<color=#").Append(hexColor).Append(">");
        }

        m_Buffer.Append(key).Append(": ").Append(value);

        if (!string.IsNullOrEmpty(hexColor))
        {
            m_Buffer.Append("</color>");
        }

        m_Buffer.AppendLine();
        FlushIfPossible();
    }

    /// <summary>
    /// 立即将缓存写入 TextMeshPro
    /// </summary>
    public void Flush()
    {
        if (m_Text != null)
        {
            m_Text.text = m_Buffer.ToString();
        }
    }

    /// <summary>
    /// 清空当前文本内容与缓存
    /// </summary>
    public void Clear()
    {
        m_Buffer.Length = 0;

        if (m_Text != null)
        {
            m_Text.text = string.Empty;
        }
    }

    /// <summary>
    /// 设置世界位置的局部偏移
    /// </summary>
    public void SetWorldOffset(Vector3 localOffset)
    {
        m_LocalOffset = localOffset;

        if (m_UIInstance != null && m_Anchor != null)
        {
            m_UIInstance.transform.position = m_Anchor.position + m_LocalOffset;
        }
    }

    /// <summary>
    /// 设置刷新间隔（秒）
    /// </summary>
    public void SetUpdateInterval(float seconds)
    {
        m_UpdateInterval = Mathf.Max(0.0f, seconds);
    }

    /// <summary>
    /// 设置文本颜色
    /// </summary>
    public void SetStyle(Color color, int fontSize)
    {
        m_TextColor = color;

        if (m_Text != null)
        {
            m_Text.color = m_TextColor;
        }
    }

    // ==================================================
    // 可选扩展接口
    // ==================================================

    public void DrawDestLine(Vector3 destination)
    {
    }

    public void DrawPath(NavMeshPath path)
    {
    }

    public void DrawVisiblePositions(List<Vector3> positions)
    {
    }

#if UNITY_EDITOR
    // private void OnDrawGizmos()
    // {
    // }
#endif

    private void FlushIfPossible()
    {
        // 这里刻意不再检查 m_IsVisible
        // 即使当前 UI 被隐藏，也持续把最新内容写入 Text
        if (m_Text != null)
        {
            m_Text.text = m_Buffer.ToString();
        }
    }
}