using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

//-----------------------------------
// GlobalPostProcessManager
//-----------------------------------
public class LevelPostProcessManager : MonoBehaviour
{
    public static LevelPostProcessManager Instance { get; private set; }

    [Header("Volumes")]
    [SerializeField] private Volume m_BaseGlobal;
    [SerializeField] private Volume m_MenuGlobal;
    [SerializeField] private Volume m_DashGlobal;
    [SerializeField] private Volume m_HPGlobal;
    [SerializeField] private Volume m_AimGlobal;

    [Header("Menu")]
    [SerializeField] private float m_MenuFadeTime = 0.15f;

    private Coroutine m_MenuCo;
    private Coroutine m_DashCo;
    private Coroutine m_AimCo;
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }

    //-----------------------------------
    // Initialize
    //-----------------------------------
    protected void Initialize()
    {
        if (m_MenuGlobal != null) { m_MenuGlobal.weight = 0f; }
        if (m_DashGlobal != null) { m_DashGlobal.weight = 0f; }
        if (m_HPGlobal != null) { m_HPGlobal.weight = 0f; }
        if (m_AimGlobal != null) { m_AimGlobal.weight = 0f; }
    }

    //-----------------------------------
    // SetMenuOpen
    //-----------------------------------
    public void SetMenuOpen(bool open)
    {
        if (m_MenuGlobal == null) { return; }
        if (m_MenuCo != null) { StopCoroutine(m_MenuCo); }
        m_MenuCo = StartCoroutine(FadeVolumeWeight(m_MenuGlobal, open ? 1f : 0f, m_MenuFadeTime, true));
    }

    //-----------------------------------
    // TriggerDash (fade-in / hold / fade-out)
    //-----------------------------------
    public void TriggerDash(float fadeIn, float hold, float fadeOut, float targetWeight = 1f)
    {
        if (m_DashGlobal == null) { return; }

        float w = Mathf.Clamp01(targetWeight);

        if (m_DashCo != null) { StopCoroutine(m_DashCo); }
        m_DashCo = StartCoroutine(DashRoutine(fadeIn, hold, fadeOut, w));
    }
    //-----------------------------------
    // AimVolume - 控制狙击镜的黑色效果
    //-----------------------------------
    public void SetAimVolume(bool active, float fadeTime = 0.5f)
    {
        if (m_AimGlobal == null) { return; }

        float targetWeight = active ? 1f : 0f;

        if (m_AimCo != null) { StopCoroutine(m_AimCo); }
        m_AimCo = StartCoroutine(FadeVolumeWeight(m_AimGlobal, targetWeight, fadeTime, true));
    }
    //-----------------------------------
    // SetHpWeight01 (实时绑定 HP，外部传 0~1)
    //-----------------------------------
    public void SetHpWeight01(float weight01)
    {
        if (m_HPGlobal == null) { return; }
        m_HPGlobal.weight = Mathf.Clamp01(weight01);
    }

    //-----------------------------------
    // DashRoutine
    //-----------------------------------
    private IEnumerator DashRoutine(float fadeIn, float hold, float fadeOut, float targetWeight)
    {
        // 从当前 weight 开始更自然（避免被打断后跳变）
        float startWeight = m_DashGlobal.weight;

        // FadeIn：start -> target
        yield return FadeVolumeWeight(m_DashGlobal, targetWeight, Mathf.Max(0f, fadeIn), false);

        // Hold：保持 target
        if (hold > 0f)
        {
            float t = 0f;
            while (t < hold)
            {
                t += Time.deltaTime;
                m_DashGlobal.weight = targetWeight;
                yield return null;
            }
        }

        // FadeOut：target -> 0
        yield return FadeVolumeWeight(m_DashGlobal, 0f, Mathf.Max(0f, fadeOut), false);

        m_DashGlobal.weight = 0f;
        m_DashCo = null;
    }

    //-----------------------------------
    // FadeVolumeWeight
    //-----------------------------------
    private IEnumerator FadeVolumeWeight(Volume volume, float target, float time, bool unscaled)
    {
        float start = volume.weight;

        if (time <= 0f)
        {
            volume.weight = target;
            yield break;
        }

        float t = 0f;
        while (t < time)
        {
            t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            volume.weight = Mathf.Lerp(start, target, k);
            yield return null;
        }

        volume.weight = target;
    }
}
