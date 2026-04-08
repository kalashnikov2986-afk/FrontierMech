using UnityEngine;
using UnityEngine.Audio;

//-----------------------------------
// GlobalAudioFXManager
// - 专门负责全局 SFX 播放
// - 职责：
//   1. 从 AudioFXDatabase 按 key 播放
//   2. 使用一个指定的 AudioSource
//   3. 统一读取全局 SFX 音量
//-----------------------------------
public class GlobalAudioFXManager : MonoBehaviour
{
    public static GlobalAudioFXManager Instance { get; private set; }

    [Header("Database")]
    [SerializeField] private AudioFXDatabase m_AudioFXDatabase;

    [Header("Audio Source")]
    [SerializeField] private AudioSource m_AudioSource;
    [SerializeField] private AudioMixerGroup m_FXMixerGroup;

    private float m_SFXBaseVolume = 1.0f;

    //-----------------------------------
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (m_AudioFXDatabase != null)
        {
            m_AudioFXDatabase.Initialize();
        }

        ConfigureAudioSource();
        ApplyVolumesFromSettings();
    }

    //-----------------------------------
    private void ConfigureAudioSource()
    {
        if (m_AudioSource == null)
        {
            return;
        }

        m_AudioSource.playOnAwake = false;
        m_AudioSource.loop = false;
        m_AudioSource.spatialBlend = 0.0f;
        m_AudioSource.pitch = 1.0f;
        m_AudioSource.outputAudioMixerGroup = m_FXMixerGroup;
        m_AudioSource.clip = null;
    }

    //-----------------------------------
    public void ApplyVolumesFromSettings()
    {
        m_SFXBaseVolume = GetCurrentSFXVolume01();

        if (m_AudioSource != null)
        {
            m_AudioSource.volume = m_SFXBaseVolume;
        }
    }

    //-----------------------------------
    public void SetBaseVolume01(float volume01)
    {
        m_SFXBaseVolume = Mathf.Clamp01(volume01);

        if (m_AudioSource != null)
        {
            m_AudioSource.volume = m_SFXBaseVolume;
        }
    }

    //-----------------------------------
    public void PlayFX(string key)
    {
        if (m_AudioFXDatabase == null)
        {
            Debug.LogWarning("GlobalAudioFXManager: AudioFXDatabase is null.");
            return;
        }

        AudioFXEntry entry = m_AudioFXDatabase.GetEntry(key);
        if (entry == null || entry.m_Clip == null)
        {
            Debug.LogWarning("FX not found: " + key);
            return;
        }

        PlayClip(entry.m_Clip);
    }

    //-----------------------------------
    public void PlayClip(AudioClip clip)
    {
        if (clip == null)
        {
            return;
        }

        if (m_AudioSource == null)
        {
            Debug.LogWarning("GlobalAudioFXManager: AudioSource is null.");
            return;
        }

        m_AudioSource.volume = m_SFXBaseVolume;
        m_AudioSource.PlayOneShot(clip);
    }

    //-----------------------------------
    public void StopAllFX()
    {
        if (m_AudioSource != null)
        {
            m_AudioSource.Stop();
        }
    }

    //-----------------------------------
    public void PauseAllFX()
    {
        if (m_AudioSource != null)
        {
            m_AudioSource.Pause();
        }
    }

    //-----------------------------------
    public void ResumeAllFX()
    {
        if (m_AudioSource != null)
        {
            m_AudioSource.UnPause();
        }
    }

    //-----------------------------------
    private float GetCurrentSFXVolume01()
    {
        if (GlobalSettingsManager.Instance == null)
        {
            return 1.0f;
        }

        float master = Mathf.Clamp01(GlobalSettingsManager.Instance.m_MasterVolume);
        float sfx = Mathf.Clamp01(GlobalSettingsManager.Instance.m_SFXVolume);
        return master * sfx;
    }
}