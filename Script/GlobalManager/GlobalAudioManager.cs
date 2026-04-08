/*
using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// AudioClipList：按 key 管理一组可轮询的 AudioClip
//-----------------------------------
[Serializable]
public class AudioClipList
{
    public string key;
    public List<AudioClip> clips = new List<AudioClip>();
}

//-----------------------------------
// BGMState：背景音乐状态（枚举名需与 AudioClipList 的 key 对应）
//-----------------------------------
public enum BGMState
{
    Menu,
    Peaceful,
    Combat,
    Win,
    Loss,
    // Add more if needed (e.g. Suspense, Boss)
}

//-----------------------------------
// GlobalAudioManager
// - 全局音效/音乐管理（单例）
// - 负责：BGM 双源交叉淡入、通用 SFX 播放、战斗冷却回和平
// - 音量来源：GlobalSettingsManager（Master×BGM / Master×SFX）
//-----------------------------------
public class GlobalAudioManager : MonoBehaviour
{
    public static GlobalAudioManager Instance { get; private set; }

    [Header("Audio Clip Lists")]
    public List<AudioClipList> m_AudioClipLists = new List<AudioClipList>();

    [Header("Audio Sources")]
    [SerializeField] private AudioSource m_MusicSourceA;
    [SerializeField] private AudioSource m_MusicSourceB;
    [SerializeField] private AudioSource m_SFXSource;

    [Header("BGM Transition Settings")]
    public float m_FadeDuration = 2f;
    public float m_CombatCooldown = 10f;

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

    private Dictionary<string, List<AudioClip>> m_AudioClips;
    private BGMState m_CurrentState = BGMState.Menu;
    private float m_CombatTimer = 0f;
    private bool m_bIsCombat = false;
    private bool m_UsingA = true;

    private float m_MusicBaseVolume = 1.0f;
    private float m_SFXBaseVolume = 1.0f;

    private MusicFadeChannel m_ChannelA = new MusicFadeChannel();
    private MusicFadeChannel m_ChannelB = new MusicFadeChannel();

    //-----------------------------------
    // Awake：单例初始化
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

        Initialize();
    }

    //-----------------------------------
    // Initialize：构建字典，应用音量，启动默认 BGM
    //-----------------------------------
    private void Initialize()
    {
        m_AudioClips = new Dictionary<string, List<AudioClip>>();
        for (int i = 0; i < m_AudioClipLists.Count; i++)
        {
            AudioClipList pair = m_AudioClipLists[i];
            if (!m_AudioClips.ContainsKey(pair.key))
            {
                m_AudioClips[pair.key] = pair.clips;
            }
            else
            {
                Debug.LogWarning("Duplicate audio key: " + pair.key);
            }
        }

        m_ChannelA.m_VolumeMultiplier = 0.0f;
        m_ChannelB.m_VolumeMultiplier = 0.0f;

        ApplyVolumesFromSettings();

        PlayBGMState(BGMState.Menu, true);
    }

    //-----------------------------------
    // Update：战斗状态冷却计时 + BGM 淡变推进
    //-----------------------------------
    private void Update()
    {
        if (!m_bIsCombat && m_CurrentState == BGMState.Combat)
        {
            m_CombatTimer -= Time.deltaTime;
            if (m_CombatTimer <= 0f)
            {
                PlayBGMState(BGMState.Peaceful);
            }
        }

        UpdateFadeChannel(m_ChannelA);
        UpdateFadeChannel(m_ChannelB);
        ApplyCurrentMusicVolumes();
    }

    //-----------------------------------
    // 从 GlobalSettingsManager 应用音量（随时可调用）
    //-----------------------------------
    public void ApplyVolumesFromSettings()
    {
        m_MusicBaseVolume = GetCurrentMusicVolume01();
        m_SFXBaseVolume = GetCurrentSFXVolume01();

        ApplyCurrentMusicVolumes();

        if (m_SFXSource != null)
        {
            m_SFXSource.volume = m_SFXBaseVolume;
        }
    }

    // ---------- 供游戏逻辑调用的接口 ----------

    //-----------------------------------
    // 敌人出现：立刻切至战斗 BGM，并标记战斗进行中
    //-----------------------------------
    public void OnEnemySpotted()
    {
        if (m_CurrentState != BGMState.Combat)
        {
            PlayBGMState(BGMState.Combat);
        }

        m_bIsCombat = true;
        m_CombatTimer = m_CombatCooldown;
    }

    //-----------------------------------
    // 情况清除：解除战斗标记，开始倒计时回到和平
    //-----------------------------------
    public void OnSituationClear()
    {
        m_bIsCombat = false;
        m_CombatTimer = m_CombatCooldown;
    }

    // ---------- BGM SYSTEM（双源交叉淡入） ----------

    //-----------------------------------
    // 直接以指定 Clip 播放 BGM（交叉淡入）
    //-----------------------------------
    public void PlayBGMByClip(AudioClip bgmClip)
    {
        if (bgmClip == null)
        {
            Debug.LogWarning("PlayBGMByClip: null clip");
            return;
        }

        CrossfadeToClip(bgmClip, false);
    }

    //-----------------------------------
    // 停止 BGM（可淡出，两源都处理）
    //-----------------------------------
    public void StopBGM(bool fadeOut = true)
    {
        float fade = fadeOut ? m_FadeDuration : 0f;

        if (m_ChannelA.m_Source != null)
        {
            KillFade(m_ChannelA);
            if (fade > 0f)
            {
                StartFade(m_ChannelA, 0f, fade, true);
            }
            else
            {
                m_ChannelA.m_VolumeMultiplier = 0f;
                m_ChannelA.m_Source.Stop();
            }
        }

        if (m_ChannelB.m_Source != null)
        {
            KillFade(m_ChannelB);
            if (fade > 0f)
            {
                StartFade(m_ChannelB, 0f, fade, true);
            }
            else
            {
                m_ChannelB.m_VolumeMultiplier = 0f;
                m_ChannelB.m_Source.Stop();
            }
        }

        m_CurrentState = BGMState.Menu;
        m_bIsCombat = false;
        m_CombatTimer = 0f;

        ApplyCurrentMusicVolumes();
    }

    //-----------------------------------
    // 按状态切 BGM（bImmediately=true 为瞬切，否则交叉淡入）
    //-----------------------------------
    public void PlayBGMState(BGMState state, bool bImmediately = false)
    {
        string key = state.ToString();
        AudioClip clip = GetRandomClip(key);
        if (clip == null)
        {
            Debug.LogWarning("No BGM clips found for state: " + key);
            return;
        }

        AudioSource active = GetActiveMusicSource();
        if (!bImmediately && active != null && active.isPlaying && active.clip == clip)
        {
            m_CurrentState = state;
            return;
        }

        CrossfadeToClip(clip, bImmediately);
        m_CurrentState = state;
    }

    // ---------- 通用音效 ----------

    //-----------------------------------
    // 通过 key 播放音频：isMusic=true 作为 BGM，否则 SFX OneShot
    //-----------------------------------
    public void PlayAudioByName(string audioName, bool isMusic = false)
    {
        AudioClip clip = GetRandomClip(audioName);
        if (clip != null)
        {
            if (isMusic)
            {
                PlayBGMByClip(clip);
            }
            else
            {
                if (m_SFXSource != null)
                {
                    m_SFXBaseVolume = GetCurrentSFXVolume01();
                    m_SFXSource.volume = m_SFXBaseVolume;
                    m_SFXSource.PlayOneShot(clip);
                }
            }
        }
        else
        {
            Debug.LogWarning("Audio clip with name " + audioName + " not found.");
        }
    }

    //-----------------------------------
    public void StopClip(bool isMusic = false)
    {
        AudioSource source = isMusic ? GetActiveMusicSource() : m_SFXSource;
        if (source != null && source.isPlaying)
        {
            source.Stop();

            if (isMusic)
            {
                MusicFadeChannel channel = GetActiveMusicChannel();
                if (channel != null)
                {
                    KillFade(channel);
                    channel.m_VolumeMultiplier = 0.0f;
                    ApplyChannelVolume(channel);
                }
            }
        }
    }

    //-----------------------------------
    public void PauseClip(bool isMusic = false)
    {
        AudioSource source = isMusic ? GetActiveMusicSource() : m_SFXSource;
        if (source != null && source.isPlaying)
        {
            source.Pause();
        }
    }

    //-----------------------------------
    public void ResumeClip(bool isMusic = false)
    {
        AudioSource source = isMusic ? GetActiveMusicSource() : m_SFXSource;
        if (source != null && !source.isPlaying && source.clip != null)
        {
            source.UnPause();
        }
    }

    //-----------------------------------
    // 注意：建议改为从 GlobalSettingsManager 统一设置
    // 该接口保留以兼容既有调用（仅影响当前源瞬时音量）
    //-----------------------------------
    public void SetVolume(float volume, bool isMusic = false)
    {
        float v = Mathf.Clamp01(volume);

        if (isMusic)
        {
            MusicFadeChannel channel = GetActiveMusicChannel();
            if (channel != null && channel.m_Source != null)
            {
                KillFade(channel);

                if (m_MusicBaseVolume > 0.0001f)
                {
                    channel.m_VolumeMultiplier = Mathf.Clamp01(v / m_MusicBaseVolume);
                }
                else
                {
                    channel.m_VolumeMultiplier = 0.0f;
                }

                ApplyChannelVolume(channel);
            }
        }
        else
        {
            if (m_SFXSource != null)
            {
                m_SFXBaseVolume = v;
                m_SFXSource.volume = v;
            }
        }
    }

    // ---------- 辅助：取随机/首个音频 ----------

    public AudioClip GetRandomClip(string key)
    {
        if (m_AudioClips != null && m_AudioClips.TryGetValue(key, out List<AudioClip> clips) && clips != null && clips.Count > 0)
        {
            return clips[UnityEngine.Random.Range(0, clips.Count)];
        }
        return null;
    }

    public AudioClip GetClip(string key)
    {
        if (m_AudioClips != null && m_AudioClips.TryGetValue(key, out List<AudioClip> clips) && clips != null && clips.Count > 0)
        {
            return clips[0];
        }
        return null;
    }

    // ---------- 内部：双源交叉与音量计算 ----------

    //-----------------------------------
    // 交叉淡入到目标 Clip；bImmediately=true 则瞬切（不做渐变）
    //-----------------------------------
    private void CrossfadeToClip(AudioClip nextClip, bool bImmediately)
    {
        MusicFadeChannel activeChannel = GetActiveMusicChannel();
        MusicFadeChannel nextChannel = GetNextMusicChannel();

        AudioSource active = activeChannel != null ? activeChannel.m_Source : null;
        AudioSource next = nextChannel != null ? nextChannel.m_Source : null;

        if (next == null)
        {
            return;
        }

        float fade = bImmediately ? 0f : m_FadeDuration;

        if (activeChannel != null)
        {
            KillFade(activeChannel);
        }

        KillFade(nextChannel);

        next.clip = nextClip;
        next.loop = true;

        if (bImmediately)
        {
            nextChannel.m_VolumeMultiplier = 1.0f;
            ApplyChannelVolume(nextChannel);
            next.Play();

            if (active != null)
            {
                active.Stop();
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
            next.Play();

            if (activeChannel != null && active != null && active.isPlaying)
            {
                StartFade(activeChannel, 0.0f, fade, true);
            }
            else if (activeChannel != null)
            {
                activeChannel.m_VolumeMultiplier = 0.0f;
                ApplyChannelVolume(activeChannel);
            }

            StartFade(nextChannel, 1.0f, fade, false);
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

        channel.m_VolumeMultiplier = Mathf.Lerp(channel.m_FadeStartMultiplier, channel.m_FadeTargetMultiplier, t);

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
    private void StartFade(MusicFadeChannel channel, float targetMultiplier, float duration, bool stopOnComplete)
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
    private AudioSource GetNextMusicSource()
    {
        return m_UsingA ? m_MusicSourceB : m_MusicSourceA;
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
        if (GlobalSettingsManager.Instance == null) return 1.0f;

        float master = Mathf.Clamp01(GlobalSettingsManager.Instance.m_MasterVolume);
        float bgm = Mathf.Clamp01(GlobalSettingsManager.Instance.m_BGMVolume);
        return master * bgm;
    }

    //-----------------------------------
    private float GetCurrentSFXVolume01()
    {
        if (GlobalSettingsManager.Instance == null) return 1.0f;

        float master = Mathf.Clamp01(GlobalSettingsManager.Instance.m_MasterVolume);
        float sfx = Mathf.Clamp01(GlobalSettingsManager.Instance.m_SFXVolume);
        return master * sfx;
    }
}
*/

using System;
using UnityEngine;

public class GlobalAudioManager : MonoBehaviour
{
    public static GlobalAudioManager Instance { get; private set; }

    internal void OnEnemySpotted()
    {
        //throw new NotImplementedException();
    }

    internal void OnSituationClear()
    {
        //throw new NotImplementedException();
    }

    internal void PlayAudioByName(string b, bool v = true)
    {
        //throw new NotImplementedException();
    }

    internal void PlayBGMByClip(AudioClip m_BGMClip)
    {
        //throw new NotImplementedException();
    }

    internal void PlayBGMState(BGMState win, bool v = true)
    {
        //throw new NotImplementedException();
    }

    internal void StopBGM(bool v)
    {
        //throw new NotImplementedException();
    }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }
}