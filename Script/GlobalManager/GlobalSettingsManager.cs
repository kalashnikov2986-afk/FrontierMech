//-----------------------------------
// GlobalSettingsManager
// - 全局设置单例（存取/应用 游戏性、输入、视频、音频、语言等设置）
// - 启动时加载 PlayerPrefs，并按延时调用全量应用
//-----------------------------------
using FluffyUnderware.DevTools;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Localization.Settings;

public class GlobalSettingsManager : MonoBehaviour
{
    public static GlobalSettingsManager Instance { get; private set; }

    // -------- Gameplay ----------
    [Header("Gameplay Settings")]
    public int m_DifficultyLevel = 1;         // 难度
    public bool m_AimAssist = true;           // 辅助瞄准
    public bool m_ShowEnemyHealthBar = true;
    public bool m_AutoPickupAmmo = true;

    // -------- Mouse / KB ----------
    [Header("Mouse & Keyboard Settings")]
    public float m_MouseSensitivity = 1.0f;
    public bool m_MouseInvertY = false;
    public float m_MouseScopeSensitivity = 1.0f;

    // -------- Gamepad ----------
    [Header("Controller Settings")]
    public float m_ControllerSensitivity = 1.0f;
    public bool m_ControllerInvertY = false;
    public bool m_ControllerVibration = true;
    public float m_ControllerScopeSensitivity = 1.0f;

    // -------- Video ----------
    [Header("Video Settings")]
    public FullScreenMode m_ScreenMode = FullScreenMode.FullScreenWindow;
    public int m_ResolutionIndex = 0;
    public int m_FrameRateLimit = 60;
    public bool m_VSyncEnabled = false;
    private Resolution[] m_Resolutions;
    private List<ResolutionInfo> m_FilteredResolutions = new();
    public List<ResolutionInfo> GetAvailableResolutions() => m_FilteredResolutions;

    public struct ResolutionInfo
    {
        public int width, height;
        public RefreshRate refreshRate;
        public ResolutionInfo(int w, int h, RefreshRate r) { width = w; height = h; refreshRate = r; }
        public override string ToString() =>
            $"{width} x {height} @{(int)(refreshRate.numerator / refreshRate.denominator)}Hz";
        public bool Matches(Resolution r) => r.width == width && r.height == height;
    }

    // -------- Audio ----------
    [Header("Audio Settings")]
    public float m_MasterVolume = 1.0f;
    public float m_BGMVolume = 1.0f;
    public float m_SFXVolume = 1.0f;
    [SerializeField] private AudioMixer m_AudioMixer;
    //public float m_PhysicsHz = 60f;
    public int m_LanguageIndex;

    //-----------------------------------
    // Awake：建立单例，构建分辨率列，加载并延迟应用设置
    //-----------------------------------
    private void Awake()
    {
        if (Instance != null) 
        { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        m_Resolutions = Screen.resolutions;
        //m_PhysicsHz = Time.fixedDeltaTime;
        BuildFilteredResolutionList();
        LoadAllSettings();
        GameMain.Instance.StartDelayedCall(1, ApplyAllSettings);
    }

    //-----------------------------------
    // 将可用分辨率筛选去重（取最大刷新率）并排序
    //-----------------------------------
    private void BuildFilteredResolutionList()
    {
        int minW = 1280, minH = 720;
        Dictionary<string, ResolutionInfo> map = new();

        foreach (var r in m_Resolutions)
        {
            if (r.width < minW || r.height < minH) continue;
            string key = $"{r.width}x{r.height}";
            int hz = (int)(r.refreshRateRatio.numerator / r.refreshRateRatio.denominator);

            if (map.TryGetValue(key, out var exist))
            {
                int ehz = (int)(exist.refreshRate.numerator / exist.refreshRate.denominator);
                if (hz > ehz) map[key] = new ResolutionInfo(r.width, r.height, r.refreshRateRatio);
            }
            else map[key] = new ResolutionInfo(r.width, r.height, r.refreshRateRatio);
        }

        m_FilteredResolutions = map.Values.OrderByDescending(r => r.width * r.height).ToList();
        Resolution cur = Screen.currentResolution;
        if (!m_FilteredResolutions.Any(r => r.width == cur.width && r.height == cur.height))
            m_FilteredResolutions.Add(new ResolutionInfo(cur.width, cur.height, cur.refreshRateRatio));
    }

    //-----------------------------------
    // 一键应用所有设置
    //-----------------------------------
    public void ApplyAllSettings()
    {
        ApplyGameplaySettings();
        ApplyMouseKeyboardSettings();
        ApplyControllerSettings();
        ApplyVideoSettings();
        ApplyAudioSettings();
    }

    //----------------------------------- Gameplay
    public void ApplyGameplaySettings()
    {
        GameConstants.Instance.m_EnableAimAssitant = m_AimAssist;
        var locales = LocalizationSettings.AvailableLocales.Locales;
        if (m_LanguageIndex >= 0 && m_LanguageIndex < locales.Count)
            LocalizationSettings.SelectedLocale = locales[m_LanguageIndex];
    }
    public int GetCurrentLanguageIndex()
    {
        var all = LocalizationSettings.AvailableLocales.Locales;
        return all.IndexOf(LocalizationSettings.SelectedLocale);
    }

    //----------------------------------- Mouse/KB
    public void ApplyMouseKeyboardSettings()
    {
        GameConstants.m_MouseSensitivity = m_MouseSensitivity;
        GameConstants.m_ScopeMouseSensitivity = m_MouseScopeSensitivity;
        GameConstants.m_InvertMouseY = m_MouseInvertY;
    }

    //----------------------------------- Controller
    public void ApplyControllerSettings()
    {
        GameConstants.m_GamepadSensitivity = m_ControllerSensitivity;
        GameConstants.m_ScopeGamepadSensitivity = m_ControllerSensitivity;
        GameConstants.m_InvertGamePadMouseY = m_ControllerInvertY;
        GameConstants.m_bEnableVibrate = m_ControllerVibration;
    }

    //----------------------------------- Video
    public void ApplyVideoSettings()
    {
        if (m_FilteredResolutions.Count == 0) return;
        var r = m_FilteredResolutions[Mathf.Clamp(m_ResolutionIndex, 0, m_FilteredResolutions.Count - 1)];
        Screen.SetResolution(r.width, r.height, m_ScreenMode, r.refreshRate);
        QualitySettings.vSyncCount = m_VSyncEnabled ? 1 : 0;
        Application.targetFrameRate = m_FrameRateLimit;
    }

    //----------------------------------- Audio
    public void ApplyAudioSettings()
    {
        SetVolume("MasterVolume", m_MasterVolume);
        SetVolume("BGMVolume", m_BGMVolume);
        SetVolume("SFXVolume", m_SFXVolume);
    }
    private void SetVolume(string exposedName, float v)
    {
        float db = Mathf.Log10(Mathf.Clamp(v, 0.001f, 1f)) * 20f;
        m_AudioMixer.SetFloat(exposedName, db);
    }

    //----------------------------------- Save / Load
    public void SaveAllSettings()
    { 
        // Gameplay
        PlayerPrefs.SetInt("DifficultyLevel", m_DifficultyLevel);
        PlayerPrefs.SetInt("AimAssist", m_AimAssist ? 1 : 0);
        PlayerPrefs.SetInt("Language", m_LanguageIndex);

        // Mouse & Keyboard
        PlayerPrefs.SetFloat("MouseSensitivity", m_MouseSensitivity);
        PlayerPrefs.SetFloat("MouseScopeSensitivity", m_MouseScopeSensitivity);
        PlayerPrefs.SetInt("MouseInvertY", m_MouseInvertY ? 1 : 0);

        // Controller
        PlayerPrefs.SetFloat("ControllerSensitivity", m_ControllerSensitivity);
        PlayerPrefs.SetFloat("ControllerScopeSensitivity", m_ControllerScopeSensitivity);
        PlayerPrefs.SetInt("ControllerInvertY", m_ControllerInvertY ? 1 : 0);
        PlayerPrefs.SetInt("ControllerVibration", m_ControllerVibration ? 1 : 0);

        // Video
        PlayerPrefs.SetInt("ScreenMode", (int)m_ScreenMode);
        PlayerPrefs.SetInt("ResolutionIndex", m_ResolutionIndex);
        PlayerPrefs.SetInt("FrameRateLimit", m_FrameRateLimit);
        PlayerPrefs.SetInt("VSync", m_VSyncEnabled ? 1 : 0);

        // Audio
        PlayerPrefs.SetFloat("MasterVolume", m_MasterVolume);
        PlayerPrefs.SetFloat("BGMVolume", m_BGMVolume);
        PlayerPrefs.SetFloat("SFXVolume", m_SFXVolume);

        PlayerPrefs.Save();
    }
    public void LoadAllSettings() 
    {
        // Gameplay
        m_DifficultyLevel = PlayerPrefs.GetInt("DifficultyLevel", 1);
        m_AimAssist = PlayerPrefs.GetInt("AimAssist", 1) == 1;
        m_LanguageIndex = PlayerPrefs.GetInt("Language", 0);

        // Mouse & Keyboard
        m_MouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 10.0f);
        m_MouseScopeSensitivity = PlayerPrefs.GetFloat("MouseScopeSensitivity", 5.0f);
        m_MouseInvertY = PlayerPrefs.GetInt("MouseInvertY", 0) == 1;

        // Controller
        m_ControllerSensitivity = PlayerPrefs.GetFloat("ControllerSensitivity", 1.0f);
        m_ControllerScopeSensitivity = PlayerPrefs.GetFloat("ControllerScopeSensitivity", 1.0f);
        m_ControllerInvertY = PlayerPrefs.GetInt("ControllerInvertY", 0) == 1;
        m_ControllerVibration = PlayerPrefs.GetInt("ControllerVibration", 1) == 1;

        // Video
        m_ScreenMode = (FullScreenMode)PlayerPrefs.GetInt("ScreenMode", (int)FullScreenMode.FullScreenWindow);
        m_ResolutionIndex = PlayerPrefs.GetInt("ResolutionIndex", 0);
        m_FrameRateLimit = PlayerPrefs.GetInt("FrameRateLimit", 60);
        m_VSyncEnabled = PlayerPrefs.GetInt("VSync", 0) == 1;

        // Audio
        m_MasterVolume = PlayerPrefs.GetFloat("MasterVolume", 1.0f);
        m_BGMVolume = PlayerPrefs.GetFloat("BGMVolume", 1.0f);
        m_SFXVolume = PlayerPrefs.GetFloat("SFXVolume", 1.0f);
    }
    /*
    public void SetFixedDeltaTime(float value)
    {
        Time.fixedDeltaTime = value;
    }
    public void ClearFixedDeltaTime()
    {
        Time.fixedDeltaTime = m_PhysicsHz;
    }
    */
}


//以下是未验证的重构版代码，稳定后可替换上方代码
/*

//-----------------------------------
// SettingsData
// - 纯数据：承载所有可存储的设置
//-----------------------------------
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

[Serializable]
public class SettingsData
{
    // Gameplay
    public int DifficultyLevel = 1;
    public bool AimAssist = true;
    public int LanguageIndex = 0;

    // Mouse & Keyboard
    public float MouseSensitivity = 10.0f;
    public float MouseScopeSensitivity = 5.0f;
    public bool MouseInvertY = false;

    // Controller
    public float ControllerSensitivity = 1.0f;
    public float ControllerScopeSensitivity = 1.0f;
    public bool ControllerInvertY = false;
    public bool ControllerVibration = true;

    // Video
    public FullScreenMode ScreenMode = FullScreenMode.FullScreenWindow;
    public int ResolutionIndex = 0;
    public int FrameRateLimit = 60;
    public bool VSyncEnabled = false;

    // Audio
    public float MasterVolume = 1.0f;
    public float BGMVolume = 1.0f;
    public float SFXVolume = 1.0f;
}

//-----------------------------------
// SettingsStoreJson
// - JSON 存取：批量写入，减少频繁 I/O
//-----------------------------------
public static class SettingsStoreJson
{
    public static string FilePath
    {
        get { return Path.Combine(Application.persistentDataPath, "settings.json"); }
    }

    public static void Save(SettingsData d)
    {
        string json = JsonUtility.ToJson(d, true);
        File.WriteAllText(FilePath, json);
    }

    public static SettingsData Load()
    {
        if (!File.Exists(FilePath)) return new SettingsData();
        string json = File.ReadAllText(FilePath);
        SettingsData d = JsonUtility.FromJson<SettingsData>(json);
        if (d == null) d = new SettingsData();
        return d;
    }
}

//-----------------------------------
// SettingsApplier
// - 只负责把数据应用到引擎（按分组）
//-----------------------------------
public static class SettingsApplier
{
    //-----------------------------------
    // Gameplay
    //-----------------------------------
    public static void ApplyGameplay(SettingsData d)
    {
        GameConstants.Instance.m_EnableAimAssitant = d.AimAssist;

        List<Locale> locales = LocalizationSettings.AvailableLocales.Locales;
        if (d.LanguageIndex >= 0 && d.LanguageIndex < locales.Count)
        {
            LocalizationSettings.SelectedLocale = locales[d.LanguageIndex];
        }
    }

    //-----------------------------------
    // Mouse / Keyboard
    //-----------------------------------
    public static void ApplyMouseKeyboard(SettingsData d)
    {
        GameConstants.m_MouseSensitivity = d.MouseSensitivity;
        GameConstants.m_ScopeMouseSensitivity = d.MouseScopeSensitivity;
        GameConstants.m_InvertMouseY = d.MouseInvertY;
    }

    //-----------------------------------
    // Controller
    //-----------------------------------
    public static void ApplyController(SettingsData d)
    {
        GameConstants.m_GamepadSensitivity = d.ControllerSensitivity;
        GameConstants.m_ScopeGamepadSensitivity = d.ControllerScopeSensitivity;
        GameConstants.m_InvertGamePadMouseY = d.ControllerInvertY;
        GameConstants.m_bEnableVibrate = d.ControllerVibration;
    }

    //-----------------------------------
    // Video
    //-----------------------------------
    public static void ApplyVideo(SettingsData d, List<GlobalSettingsManager.ResolutionInfo> list)
    {
        if (list == null || list.Count == 0) return;
        int clamped = Mathf.Clamp(d.ResolutionIndex, 0, list.Count - 1);
        GlobalSettingsManager.ResolutionInfo r = list[clamped];

        Screen.SetResolution(r.width, r.height, d.ScreenMode, r.refreshRate);
        QualitySettings.vSyncCount = d.VSyncEnabled ? 1 : 0;
        Application.targetFrameRate = d.FrameRateLimit;
    }

    //-----------------------------------
    // Audio
    //-----------------------------------
    public static void ApplyAudio(SettingsData d, AudioMixer mixer)
    {
        SetVolume(mixer, "MasterVolume", d.MasterVolume);
        SetVolume(mixer, "BGMVolume", d.BGMVolume);
        SetVolume(mixer, "SFXVolume", d.SFXVolume);
    }

    private static void SetVolume(AudioMixer mixer, string exposedName, float v)
    {
        float db = Mathf.Log10(Mathf.Clamp(v, 0.001f, 1f)) * 20f;
        mixer.SetFloat(exposedName, db);
    }
}

//-----------------------------------
// GlobalSettingsManager（重构版）
// - 单例：数据持有、延迟保存、差异热应用、节流合并
//-----------------------------------
public class GlobalSettingsManager : MonoBehaviour
{
    public static GlobalSettingsManager Instance { get; private set; }

    [Header("引用")]
    [SerializeField] private AudioMixer m_AudioMixer;

    [Header("保存/应用节流")]
    [SerializeField] private float m_SaveDebounce = 1.5f;   // 保存延迟
    [SerializeField] private float m_ApplyDebounce = 0.1f;  // 应用延迟

    // 数据
    public SettingsData Data = new SettingsData();

    // 分辨率清单
    private Resolution[] m_Resolutions;
    private List<ResolutionInfo> m_FilteredResolutions = new List<ResolutionInfo>();

    // 脏标记
    private bool m_DirtySave = false;
    private bool m_DirtyGameplay = false;
    private bool m_DirtyMouseKB = false;
    private bool m_DirtyController = false;
    private bool m_DirtyVideo = false;
    private bool m_DirtyAudio = false;

    // 计时器
    private float m_SaveTimer = 0f;
    private float m_ApplyTimer = 0f;

    //-----------------------------------
    // 分辨率结构（与旧版兼容）
    //-----------------------------------
    [Serializable]
    public struct ResolutionInfo
    {
        public int width;
        public int height;
        public RefreshRate refreshRate;
        public ResolutionInfo(int w, int h, RefreshRate r)
        {
            width = w; height = h; refreshRate = r;
        }
        public override string ToString()
        {
            int hz = (int)(refreshRate.numerator / refreshRate.denominator);
            return width + " x " + height + " @" + hz + "Hz";
        }
        public bool Matches(Resolution res)
        {
            return res.width == width && res.height == height;
        }
    }

    //-----------------------------------
    // GetAvailableResolutions：供 UI 使用
    //-----------------------------------
    public List<ResolutionInfo> GetAvailableResolutions()
    {
        return m_FilteredResolutions;
    }

    //-----------------------------------
    // Awake：建单例、构建分辨率、加载并强制全量应用
    //-----------------------------------
    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        m_Resolutions = Screen.resolutions;
        BuildFilteredResolutionList();

        Data = SettingsStoreJson.Load();
        ForceApplyAll();
    }

    //-----------------------------------
    // Update：处理节流（应用 / 保存）
    //-----------------------------------
    private void Update()
    {
        if (m_ApplyTimer > 0f)
        {
            m_ApplyTimer -= Time.unscaledDeltaTime;
            if (m_ApplyTimer <= 0f) ApplyDirty();
        }
        if (m_SaveTimer > 0f)
        {
            m_SaveTimer -= Time.unscaledDeltaTime;
            if (m_SaveTimer <= 0f) FlushSave();
        }
    }

    //-----------------------------------
    // OnApplicationPause/Quit：兜底保存
    //-----------------------------------
    private void OnApplicationPause(bool pause)
    {
        if (pause) FlushSave();
    }
    private void OnApplicationQuit()
    {
        FlushSave();
    }

    //-----------------------------------
    // BuildFilteredResolutionList：去重并取最高刷新率
    //-----------------------------------
    private void BuildFilteredResolutionList()
    {
        m_FilteredResolutions.Clear();

        int minWidth = 1280;
        int minHeight = 720;

        // 使用字典：key=WxH，值=最高刷新率
        Dictionary<string, ResolutionInfo> map = new Dictionary<string, ResolutionInfo>();

        for (int i = 0; i < m_Resolutions.Length; i++)
        {
            Resolution res = m_Resolutions[i];
            if (res.width < minWidth || res.height < minHeight) continue;

            string key = res.width + "x" + res.height;
            int currentHz = (int)(res.refreshRateRatio.numerator / res.refreshRateRatio.denominator);

            if (map.ContainsKey(key))
            {
                ResolutionInfo existing = map[key];
                int existingHz = (int)(existing.refreshRate.numerator / existing.refreshRate.denominator);
                if (currentHz > existingHz)
                {
                    map[key] = new ResolutionInfo(res.width, res.height, res.refreshRateRatio);
                }
            }
            else
            {
                map[key] = new ResolutionInfo(res.width, res.height, res.refreshRateRatio);
            }
        }

        // 转列表并按面积降序
        List<ResolutionInfo> sorted = new List<ResolutionInfo>(map.Values);
        sorted.Sort((a, b) =>
        {
            int aa = a.width * a.height;
            int bb = b.width * b.height;
            return bb.CompareTo(aa);
        });
        m_FilteredResolutions.AddRange(sorted);

        // 桌面分辨率兜底加入
        Resolution cur = Screen.currentResolution;
        int curHz = (int)(cur.refreshRateRatio.numerator / cur.refreshRateRatio.denominator);
        bool hasDesktop = false;
        for (int j = 0; j < m_FilteredResolutions.Count; j++)
        {
            ResolutionInfo r = m_FilteredResolutions[j];
            int hz = (int)(r.refreshRate.numerator / r.refreshRate.denominator);
            if (r.width == cur.width && r.height == cur.height && hz == curHz)
            {
                hasDesktop = true;
                break;
            }
        }
        if (!hasDesktop)
        {
            m_FilteredResolutions.Add(new ResolutionInfo(cur.width, cur.height, cur.refreshRateRatio));
        }
    }

    //-----------------------------------
    // ForceApplyAll：立即全量应用（启动时）
    //-----------------------------------
    public void ForceApplyAll()
    {
        SettingsApplier.ApplyGameplay(Data);
        SettingsApplier.ApplyMouseKeyboard(Data);
        SettingsApplier.ApplyController(Data);
        SettingsApplier.ApplyVideo(Data, m_FilteredResolutions);
        SettingsApplier.ApplyAudio(Data, m_AudioMixer);
    }

    //-----------------------------------
    // ApplyDirty：只应用脏区（热应用）
    //-----------------------------------
    private void ApplyDirty()
    {
        if (m_DirtyGameplay) SettingsApplier.ApplyGameplay(Data);
        if (m_DirtyMouseKB) SettingsApplier.ApplyMouseKeyboard(Data);
        if (m_DirtyController) SettingsApplier.ApplyController(Data);
        if (m_DirtyVideo) SettingsApplier.ApplyVideo(Data, m_FilteredResolutions);
        if (m_DirtyAudio) SettingsApplier.ApplyAudio(Data, m_AudioMixer);

        m_DirtyGameplay = false;
        m_DirtyMouseKB = false;
        m_DirtyController = false;
        m_DirtyVideo = false;
        m_DirtyAudio = false;
    }

    //-----------------------------------
    // RequestApply / RequestSave：节流请求
    //-----------------------------------
    private void RequestApply()
    {
        m_ApplyTimer = m_ApplyDebounce;
    }
    private void RequestSave()
    {
        m_DirtySave = true;
        m_SaveTimer = m_SaveDebounce;
    }
    private void FlushSave()
    {
        if (!m_DirtySave) return;
        SettingsStoreJson.Save(Data);
        m_DirtySave = false;
    }

    // ===== 以下为外部调用的 SetXXX（按分组标脏+节流） =====

    //----------------------------------- Gameplay
    public void SetDifficultyLevel(int v) { Data.DifficultyLevel = v; m_DirtyGameplay = true; RequestApply(); RequestSave(); }
    public void SetAimAssist(bool v) { Data.AimAssist = v; m_DirtyGameplay = true; RequestApply(); RequestSave(); }
    public void SetLanguageIndex(int v) { Data.LanguageIndex = v; m_DirtyGameplay = true; RequestApply(); RequestSave(); }

    //----------------------------------- Mouse / KB
    public void SetMouseSensitivity(float v) { Data.MouseSensitivity = v; m_DirtyMouseKB = true; RequestApply(); RequestSave(); }
    public void SetMouseScopeSensitivity(float v) { Data.MouseScopeSensitivity = v; m_DirtyMouseKB = true; RequestApply(); RequestSave(); }
    public void SetMouseInvertY(bool v) { Data.MouseInvertY = v; m_DirtyMouseKB = true; RequestApply(); RequestSave(); }

    //----------------------------------- Controller
    public void SetControllerSensitivity(float v) { Data.ControllerSensitivity = v; m_DirtyController = true; RequestApply(); RequestSave(); }
    public void SetControllerScopeSensitivity(float v) { Data.ControllerScopeSensitivity = v; m_DirtyController = true; RequestApply(); RequestSave(); }
    public void SetControllerInvertY(bool v) { Data.ControllerInvertY = v; m_DirtyController = true; RequestApply(); RequestSave(); }
    public void SetControllerVibration(bool v) { Data.ControllerVibration = v; m_DirtyController = true; RequestApply(); RequestSave(); }

    //----------------------------------- Video
    public void SetScreenMode(FullScreenMode m) { Data.ScreenMode = m; m_DirtyVideo = true; RequestApply(); RequestSave(); }
    public void SetResolutionIndex(int idx) { Data.ResolutionIndex = idx; m_DirtyVideo = true; RequestApply(); RequestSave(); }
    public void SetFrameRateLimit(int v) { Data.FrameRateLimit = v; m_DirtyVideo = true; RequestApply(); RequestSave(); }
    public void SetVSyncEnabled(bool v) { Data.VSyncEnabled = v; m_DirtyVideo = true; RequestApply(); RequestSave(); }

    //----------------------------------- Audio
    public void SetMasterVolume(float v) { Data.MasterVolume = v; m_DirtyAudio = true; RequestApply(); RequestSave(); }
    public void SetBGMVolume(float v) { Data.BGMVolume = v; m_DirtyAudio = true; RequestApply(); RequestSave(); }
    public void SetSFXVolume(float v) { Data.SFXVolume = v; m_DirtyAudio = true; RequestApply(); RequestSave(); }
}
*/