//-----------------------------------
// TurretRotationAudio
// - 根据炮塔旋转速度播放/停止“转动音”
// - 要求：炮塔本身不在移动，否则忽略旋转检测
//-----------------------------------
using UnityEngine;

public class TurretRotationAudio : MonoBehaviour
{
    [Header("Threshold & Smoothing")]
    [SerializeField] private float m_RotationSpeedThreshold = 5f; // 超过此角速度才算“在转”
    [SerializeField] private float m_SmoothSpeed = 0.1f;          // 平滑系数（避免抖动导致频繁启停）

    [Header("Audio")]
    [SerializeField] private AudioClip m_RotateAudioClip;
    [SerializeField] private float m_Volume = 1f;
    [SerializeField] private AudioSource m_AudioSource;

    private float m_LastRotationY = 0f;
    private float m_RotationSpeed = 0f;
    private float m_SmoothedSpeed = 0f;
    private Vector3 m_LastPos;

    //-----------------------------------
    // Start：设置音源片段与初始位置缓存
    //-----------------------------------
    private void Start()
    {
        if (m_RotateAudioClip)
            m_AudioSource.clip = m_RotateAudioClip;

        m_LastPos = transform.position;
    }

    //-----------------------------------
    // Update：
    // 1) 若炮塔位置在移动 → 认为列车/塔身整体在动 → 不做旋转音
    // 2) 否则检测自身绕Y轴角速度并平滑 → 决定是否播放音
    //-----------------------------------
    private void Update()
    {
        // 位置变化量判断“整个底座在动”
        Vector3 delta = (transform.position - m_LastPos) / Time.deltaTime;
        delta.y = 0;

        if (transform.parent != null && delta.magnitude < 0.01f)
        {
            float curRotY = transform.eulerAngles.y;

            // 即时角速度
            m_RotationSpeed = Mathf.Abs(curRotY - m_LastRotationY) / Time.deltaTime;
            // 平滑，避免 jitter 导致频繁启停
            m_SmoothedSpeed = Mathf.Lerp(m_SmoothedSpeed, m_RotationSpeed, m_SmoothSpeed * Time.deltaTime);

            if (m_SmoothedSpeed >= m_RotationSpeedThreshold)
            {
                if (!m_AudioSource.isPlaying)
                {
                    m_AudioSource.loop = true;
                    m_AudioSource.volume = m_Volume;
                    m_AudioSource.Play();
                }
            }
            else
            {
                if (m_AudioSource.isPlaying)
                    m_AudioSource.Stop();
            }

            m_LastRotationY = curRotY;
        }
        else
        {
            // 炮塔底座在移动 → 禁止播放转动音
            if (m_AudioSource.isPlaying)
                m_AudioSource.Stop();
        }

        m_LastPos = transform.position;
    }
}
//以下是改进版本，未验证
/*
using UnityEngine;

public class TurretRotationAudio : MonoBehaviour
{
    [Header("Threshold & Smoothing")]
    [SerializeField] private float m_RotationSpeedThreshold = 5f;
    [SerializeField] private float m_SmoothSpeed = 0.1f;

    [Header("Audio")]
    [SerializeField] private AudioClip m_RotateAudioClip;
    [SerializeField] private float m_TargetVolume = 1f;
    [SerializeField] private float m_FadeSpeed = 4f; // 渐入/渐出速度
    [SerializeField] private AudioSource m_AudioSource;

    private float m_LastRotationY;
    private float m_SmoothedSpeed;
    private Vector3 m_LastPos;

    private void Start()
    {
        if (m_RotateAudioClip)
            m_AudioSource.clip = m_RotateAudioClip;

        // 初始声音为 0，先不听见
        m_AudioSource.volume = 0f;
        m_LastPos = transform.position;
    }

    private void Update()
    {
        Vector3 delta = (transform.position - m_LastPos) / Time.deltaTime;
        delta.y = 0;

        bool shouldPlay = false;

        if (transform.parent != null && delta.magnitude < 0.01f)
        {
            float curRotY = transform.eulerAngles.y;
            float instantSpeed = Mathf.Abs(curRotY - m_LastRotationY) / Time.deltaTime;
            m_SmoothedSpeed = Mathf.Lerp(m_SmoothedSpeed, instantSpeed, m_SmoothSpeed * Time.deltaTime);

            shouldPlay = (m_SmoothedSpeed >= m_RotationSpeedThreshold);
            m_LastRotationY = curRotY;
        }
        else
        {
            shouldPlay = false;
        }

        // --- 渐入/渐出逻辑 ---
        if (shouldPlay)
        {
            if (!m_AudioSource.isPlaying)
            {
                m_AudioSource.loop = true;
                m_AudioSource.Play();
            }
            m_AudioSource.volume = Mathf.MoveTowards(m_AudioSource.volume, m_TargetVolume, m_FadeSpeed * Time.deltaTime);
        }
        else
        {
            if (m_AudioSource.isPlaying)
            {
                m_AudioSource.volume = Mathf.MoveTowards(m_AudioSource.volume, 0f, m_FadeSpeed * Time.deltaTime);
                if (m_AudioSource.volume <= 0.01f)
                    m_AudioSource.Stop(); // 完全淡出后再停
            }
        }

        m_LastPos = transform.position;
    }
}
*/