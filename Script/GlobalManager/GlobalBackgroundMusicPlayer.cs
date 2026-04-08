using UnityEngine;
using UnityEngine.Audio;

//-----------------------------------
// BGMState：背景音乐状态
// - 枚举名建议与 BGMTrackDatabase 的 key 对应
//-----------------------------------
public enum BGMState
{
    Menu,
    Peaceful,
    Combat,
    Win,
    Loss,
}

//-----------------------------------
// GlobalBackgroundMusicPlayer
// - 独立的背景音乐播放器
// - 职责：
//   1. 按 key / state 播放 BGM
//   2. 双源交叉淡入淡出
//   3. 统一读取全局 BGM 音量
//-----------------------------------
public class GlobalBackgroundMusicPlayer : MonoBehaviour
{
    public static GlobalBackgroundMusicPlayer Instance { get; private set; }

    [Header("Database")]
    [SerializeField] private BGMTrackDatabase m_BGMTrackDatabase;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource m_MusicSourceA;
    [SerializeField] private AudioSource m_MusicSourceB;
    [SerializeField] private AudioMixerGroup m_BGMMixerGroup;

    [Header("Settings")]
    [SerializeField] private float m_DefaultFadeDuration = 1.5f;
    [SerializeField] private bool m_ApplySettingsVolumeOnStart = true;

    private class MusicFadeChannel
    {
        public AudioSource m_Source;
        public float m_VolumeMultiplier = 0.0f;

        public bool m_IsFading = false;
        public float m_FadeStartMultiplier = 0.0f;
        public float m_FadeTargetMultiplier = 0.0f;
        public float m_FadeTimer = 0.0f;
        public float m_FadeDuration = 0.0f;
        public bool m_StopOnComplete = false;
    }

    private MusicFadeChannel m_ChannelA = new MusicFadeChannel();
    private MusicFadeChannel m_ChannelB = new MusicFadeChannel();

    private bool m_UsingA = true;
    private string m_CurrentKey = string.Empty;
    private float m_MusicBaseVolume = 1.0f;

    //-----------------------------------
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        m_ChannelA.m_Source = m_MusicSourceA;
        m_ChannelB.m_Source = m_MusicSourceB;

        ConfigureMusicSource(m_MusicSourceA);
        ConfigureMusicSource(m_MusicSourceB);

        if (m_BGMTrackDatabase != null)
        {
            m_BGMTrackDatabase.Initialize();
        }

        if (m_ApplySettingsVolumeOnStart)
        {
            ApplyVolumesFromSettings();
        }
        else
        {
            m_MusicBaseVolume = 1.0f;
            ApplyCurrentMusicVolumes();
        }
    }

    //-----------------------------------
    private void Update()
    {
        UpdateFadeChannel(m_ChannelA);
        UpdateFadeChannel(m_ChannelB);
        ApplyCurrentMusicVolumes();
    }

    //-----------------------------------
    private void ConfigureMusicSource(AudioSource source)
    {
        if (source == null)
        {
            return;
        }

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0.0f;
        source.pitch = 1.0f;
        source.outputAudioMixerGroup = m_BGMMixerGroup;
    }

    //-----------------------------------
    public void ApplyVolumesFromSettings()
    {
        m_MusicBaseVolume = GetCurrentMusicVolume01();
        ApplyCurrentMusicVolumes();
    }

    //-----------------------------------
    public void SetBaseVolume01(float volume01)
    {
        m_MusicBaseVolume = Mathf.Clamp01(volume01);
        ApplyCurrentMusicVolumes();
    }

    //-----------------------------------
    public void PlayState(BGMState state, bool bImmediately = false)
    {
        PlayByKey(state.ToString(), bImmediately);
    }

    //-----------------------------------
    public void PlayByKey(string key, bool bImmediately = false)
    {
        if (m_BGMTrackDatabase == null)
        {
            Debug.LogWarning("GlobalBackgroundMusicPlayer: BGMTrackDatabase is null.");
            return;
        }

        BGMTrackEntry track = m_BGMTrackDatabase.GetTrack(key);
        if (track == null || track.m_Clip == null)
        {
            Debug.LogWarning("BGM track not found: " + key);
            return;
        }

        AudioSource activeSource = GetActiveMusicSource();
        if (m_CurrentKey == key && activeSource != null && activeSource.isPlaying)
        {
            return;
        }

        CrossfadeToTrack(track, bImmediately);
        m_CurrentKey = key;
    }

    //-----------------------------------
    public void StopMusic(bool fadeOut = true)
    {
        float fadeDuration = fadeOut ? m_DefaultFadeDuration : 0.0f;

        StopChannel(m_ChannelA, fadeDuration);
        StopChannel(m_ChannelB, fadeDuration);

        m_CurrentKey = string.Empty;
    }

    //-----------------------------------
    public void PauseMusic()
    {
        if (m_ChannelA.m_Source != null)
        {
            m_ChannelA.m_Source.Pause();
        }

        if (m_ChannelB.m_Source != null)
        {
            m_ChannelB.m_Source.Pause();
        }
    }

    //-----------------------------------
    public void ResumeMusic()
    {
        if (m_ChannelA.m_Source != null && m_ChannelA.m_Source.clip != null)
        {
            m_ChannelA.m_Source.UnPause();
        }

        if (m_ChannelB.m_Source != null && m_ChannelB.m_Source.clip != null)
        {
            m_ChannelB.m_Source.UnPause();
        }
    }

    //-----------------------------------
    public bool IsPlayingKey(string key)
    {
        return m_CurrentKey == key;
    }

    //-----------------------------------
    public string GetCurrentKey()
    {
        return m_CurrentKey;
    }

    //-----------------------------------
    private void StopChannel(MusicFadeChannel channel, float fadeDuration)
    {
        if (channel == null || channel.m_Source == null)
        {
            return;
        }

        KillFade(channel);

        if (fadeDuration > 0.0f)
        {
            StartFade(channel, 0.0f, fadeDuration, true);
        }
        else
        {
            channel.m_VolumeMultiplier = 0.0f;
            ApplyChannelVolume(channel);
            channel.m_Source.Stop();
        }
    }

    //-----------------------------------
    private void CrossfadeToTrack(BGMTrackEntry track, bool bImmediately)
    {
        MusicFadeChannel activeChannel = GetActiveMusicChannel();
        MusicFadeChannel nextChannel = GetNextMusicChannel();

        AudioSource activeSource = activeChannel != null ? activeChannel.m_Source : null;
        AudioSource nextSource = nextChannel != null ? nextChannel.m_Source : null;

        if (nextSource == null)
        {
            return;
        }

        float fadeDuration = bImmediately ? 0.0f : m_DefaultFadeDuration;

        if (activeChannel != null)
        {
            KillFade(activeChannel);
        }

        if (nextChannel != null)
        {
            KillFade(nextChannel);
        }

        nextSource.clip = track.m_Clip;
        nextSource.loop = true;
        nextSource.pitch = 1.0f;

        if (bImmediately)
        {
            nextChannel.m_VolumeMultiplier = 1.0f;
            ApplyChannelVolume(nextChannel);
            nextSource.Play();

            if (activeSource != null)
            {
                activeSource.Stop();
            }

            if (activeChannel != null)
            {
                activeChannel.m_VolumeMultiplier = 0.0f;
                ApplyChannelVolume(activeChannel);
            }
        }
        else
        {
            nextChannel.m_VolumeMultiplier = 0.0f;
            ApplyChannelVolume(nextChannel);
            nextSource.Play();

            if (activeChannel != null && activeSource != null && activeSource.isPlaying)
            {
                StartFade(activeChannel, 0.0f, fadeDuration, true);
            }
            else if (activeChannel != null)
            {
                activeChannel.m_VolumeMultiplier = 0.0f;
                ApplyChannelVolume(activeChannel);
            }

            StartFade(nextChannel, 1.0f, fadeDuration, false);
        }

        m_UsingA = !m_UsingA;
    }

    //-----------------------------------
    private void UpdateFadeChannel(MusicFadeChannel channel)
    {
        if (channel == null || !channel.m_IsFading)
        {
            return;
        }

        channel.m_FadeTimer += Time.deltaTime;

        float t = 1.0f;
        if (channel.m_FadeDuration > 0.0f)
        {
            t = Mathf.Clamp01(channel.m_FadeTimer / channel.m_FadeDuration);
        }

        channel.m_VolumeMultiplier = Mathf.Lerp(
            channel.m_FadeStartMultiplier,
            channel.m_FadeTargetMultiplier,
            t);

        if (t >= 1.0f)
        {
            channel.m_IsFading = false;
            channel.m_VolumeMultiplier = channel.m_FadeTargetMultiplier;

            bool stopOnComplete = channel.m_StopOnComplete;
            channel.m_StopOnComplete = false;

            if (stopOnComplete && channel.m_Source != null)
            {
                channel.m_Source.Stop();
            }
        }
    }

    //-----------------------------------
    private void StartFade(
        MusicFadeChannel channel,
        float targetMultiplier,
        float duration,
        bool stopOnComplete)
    {
        if (channel == null)
        {
            return;
        }

        if (duration <= 0.0f)
        {
            channel.m_IsFading = false;
            channel.m_StopOnComplete = false;
            channel.m_VolumeMultiplier = targetMultiplier;

            if (stopOnComplete && channel.m_Source != null)
            {
                channel.m_Source.Stop();
            }

            ApplyChannelVolume(channel);
            return;
        }

        channel.m_IsFading = true;
        channel.m_FadeStartMultiplier = channel.m_VolumeMultiplier;
        channel.m_FadeTargetMultiplier = targetMultiplier;
        channel.m_FadeTimer = 0.0f;
        channel.m_FadeDuration = duration;
        channel.m_StopOnComplete = stopOnComplete;
    }

    //-----------------------------------
    private void KillFade(MusicFadeChannel channel)
    {
        if (channel == null)
        {
            return;
        }

        channel.m_IsFading = false;
        channel.m_StopOnComplete = false;
        channel.m_FadeTimer = 0.0f;
    }

    //-----------------------------------
    private void ApplyCurrentMusicVolumes()
    {
        ApplyChannelVolume(m_ChannelA);
        ApplyChannelVolume(m_ChannelB);
    }

    //-----------------------------------
    private void ApplyChannelVolume(MusicFadeChannel channel)
    {
        if (channel == null || channel.m_Source == null)
        {
            return;
        }

        channel.m_Source.volume = m_MusicBaseVolume * Mathf.Clamp01(channel.m_VolumeMultiplier);
    }

    //-----------------------------------
    private AudioSource GetActiveMusicSource()
    {
        return m_UsingA ? m_MusicSourceA : m_MusicSourceB;
    }

    //-----------------------------------
    private MusicFadeChannel GetActiveMusicChannel()
    {
        return m_UsingA ? m_ChannelA : m_ChannelB;
    }

    //-----------------------------------
    private MusicFadeChannel GetNextMusicChannel()
    {
        return m_UsingA ? m_ChannelB : m_ChannelA;
    }

    //-----------------------------------
    private float GetCurrentMusicVolume01()
    {
        if (GlobalSettingsManager.Instance == null)
        {
            return 1.0f;
        }

        float master = Mathf.Clamp01(GlobalSettingsManager.Instance.m_MasterVolume);
        float bgm = Mathf.Clamp01(GlobalSettingsManager.Instance.m_BGMVolume);
        return master * bgm;
    }
}