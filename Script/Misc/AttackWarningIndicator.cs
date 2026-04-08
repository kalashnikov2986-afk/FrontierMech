using UnityEngine;

//-----------------------------------
// AttackWarningIndicator
// - 目的：目的地预警圈（外圈旋转 + 内圈按时间线性收缩）
// - 使用场景：FXPoolingManager 播放后可获取该组件并调用 SetWarning(duration, radius)
// - 回收策略：当前实现使用 gameObject.SetActive(false) 关闭（可替换为池回收接口）
//-----------------------------------
public class AttackWarningIndicator : MonoBehaviour
{
    [Header("Warning Settings")]
    [SerializeField] private float m_WarningDuration = 3f;            // 默认持续时间（可被 SetWarning 覆盖）
    //[SerializeField] private float m_Radius = 2f;

    [Header("Visual Parts")]
    [SerializeField] private Transform m_OuterRing;                  // 外圈（旋转）
    [SerializeField] private Transform m_CountdownRing;              // 倒计时圈（缩放）

    [Header("Rotation Settings")]
    [SerializeField] private float m_RotationSpeed = 90f;            // 外圈旋转速度（度/秒）

    private float m_Timer;                                           // 剩余时间计时器

    private Vector3 m_InitialScale;                                  // 初始缩放基准（用于倒计时缩放）

    //-----------------------------------
    // OnEnable：当对象被激活（池弹出或首次启用）时复位
    //-----------------------------------
    private void OnEnable()
    {
        m_Timer = m_WarningDuration;

        // BUG/问题点：这里强制把初始缩放设为 Vector3.one，
        // 但如果 m_CountdownRing 在 Prefab 中被设置为非 (1,1,1) 或者需要按给定半径初始化，
        // 这个写法会丢失原始缩放信息（导致半径不一致）。
        m_InitialScale = Vector3.one;

        // 注释掉的代码显示你曾想以 m_Radius 初始化缩放，但现在没有执行。
        // 如果需要在启用时遵循某个默认半径，应读取 m_CountdownRing.localScale 而不是硬编码 Vector3.one。
        //if (m_CountdownRing != null)
        //m_InitialScale = new Vector3(m_Radius, 1f, m_Radius);

        //if (m_OuterRing != null)
        //    m_OuterRing.localScale = new Vector3(m_Radius, 1f, m_Radius);

        if (m_CountdownRing != null)
            m_CountdownRing.localScale = m_InitialScale; // 这里使用上面硬编码的 Vector3.one
    }

    //-----------------------------------
    // Update：每帧旋转外圈、更新倒计时圈缩放、时间到回收
    //-----------------------------------
    private void Update()
    {
        float deltaTime = Time.deltaTime;

        // 外圈旋转：若 m_OuterRing 为 null 则跳过
        if (m_OuterRing != null)
        {
            m_OuterRing.Rotate(Vector3.up, m_RotationSpeed * deltaTime, Space.Self);
        }

        // 更新计时器
        m_Timer -= deltaTime;

        // 倒计时圈按比例缩放：t = remain / total
        if (m_CountdownRing != null && m_WarningDuration > 0)
        {
            float t = Mathf.Clamp01(m_Timer / m_WarningDuration);
            // 这里用 m_InitialScale.x/z * t，当 m_InitialScale 未正确保存原始缩放时会出现问题
            m_CountdownRing.localScale = new Vector3(m_InitialScale.x * t, 1f, m_InitialScale.z * t);
        }

        // 时间到：回收（关闭游戏物体）
        if (m_Timer <= 0f)
        {
            Recycle();
        }
    }

    //-----------------------------------
    // SetWarning：外部调用以设定时长与半径
    // - 目前仅赋 m_WarningDuration 与 m_Timer；并未把 radius 应用到 m_CountdownRing/m_OuterRing（存在缺陷）
    //-----------------------------------
    public void SetWarning(float duration, float radius)
    {
        m_WarningDuration = duration;
        //m_Radius = radius;
        m_Timer = m_WarningDuration;
    }

    //-----------------------------------
    // Recycle：回收/禁用（当前实现直接 SetActive(false)）
    // - 注意：若你使用的池管理器要求调用特定回收接口，这里需要替换
    //-----------------------------------
    private void Recycle()
    {
        // You can replace this with your object pooling manager call
        gameObject.SetActive(false);
    }
}
