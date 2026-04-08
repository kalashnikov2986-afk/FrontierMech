using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class SwitchSceneContext
{
    public enum SwitchSceneType
    {
        None,
        MissionToLoadout,
        MainMenuToLoadout,
        LoadoutToMainMenu,
        LoadoutToMission,
        LoadoutToLevel,
    }
    public SwitchSceneType m_SwitchSceneType = SwitchSceneType.None;
    public int m_Chapter;
    public int m_Level;
    public string m_CutsceneName = "";
    public string m_SceneName = "";
}

public class GameMain : MonoBehaviour
{
    public enum LockLevel
    {
        None,
        GamePhase,
        MainMenu,
        Hint,
        Console,
        InGameMenu,
        RouteSelect,
        Cutscene,
        ItemPanel,
    }
    private Dictionary<LockLevel, bool> m_CursorLockRequests = new Dictionary<LockLevel, bool>();
    private Dictionary<LockLevel, bool> m_BlockInputRequests = new Dictionary<LockLevel, bool>();
    public delegate void DelayedMethod();
    public delegate void DelayedMethodWithParams_P1<T1>(T1 param1);
    public delegate void DelayedMethodWithParams_P2<T1, T2>(T1 param1, T2 param2);
    public delegate void DelayedMethodWithParams_P3<T1, T2, T3>(T1 param1, T2 param2, T3 param3);
    public delegate void DelayedMethodWithParams_P4<T1, T2, T3, T4>(T1 param1, T2 param2, T3 param3, T4 param4);
    public delegate void DelayedMethodWithParams_P5<T1, T2, T3, T4, T5>(T1 param1, T2 param2, T3 param3, T4 param4, T5 param5);
    public delegate void DelayedMethodWithParams_P6<T1, T2, T3, T4, T5, T6>(T1 param1, T2 param2, T3 param3, T4 param4, T5 param5, T6 param6);

    public static GameMain Instance { get; private set; }

    private string m_SceneToLoad;
    public GameObject loadingScreen; // Assign this in inspector
    public Slider progressBar; // Assign this in inspector
    //private string m_MissionSceneName;
    private SwitchSceneContext m_SwitchSceneContext;
    [Header("开始关卡就进入默认机甲")]
    public bool m_bInitialEnterVehicle;
    [Header("开始关隐藏火车")]
    public bool m_bInitialDeactiveTrain;
    [Header("开始关卡创建机甲")]
    //public bool m_bInitialCreateMech = true;
    private bool m_bEnableInput = true;
    [Header("初始加载玩家档案")]
    [SerializeField]
    private string m_ProfileName;
    //private bool m_bGameLogicRunning = true;
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            //Instance.Initialize();
            Destroy(gameObject);
        }

        foreach (LockLevel level in Enum.GetValues(typeof(LockLevel)))
        {
            m_CursorLockRequests[level] = true; // Assume all lock by default
        }
        UpdateCursorLockState(); // Apply initial state

        foreach (LockLevel level in Enum.GetValues(typeof(LockLevel)))
        {
            m_BlockInputRequests[level] = false; // Assume all lock by default
        }
        UpdateBlockInputState(); // Apply initial state
        
    }

    protected void OnDestroy()
    {
        Debug.Log("GameMain destroy");
    }
    protected void Initialize()
    {
        AnimatorNameID.Init();
        m_SwitchSceneContext = new SwitchSceneContext();
        Time.timeScale = 1.0f;
    }
    private void Start()
    {
        // Check if the profile exists
        if (!string.IsNullOrEmpty(m_ProfileName))
            GlobalProfileManager.Instance.LoadProfile(m_ProfileName);
        if(GlobalProfileManager.Instance.ActiveProfile == null)
            GlobalProfileManager.Instance.CreateNewProfile("Default");
        
        //Application.targetFrameRate = GameConstants.Instance.m_FrameRate;
    }

    public void StartDelayedCall_P2<T1, T2>(int frameDelay, DelayedMethodWithParams_P2<T1, T2> methodToCall, T1 param1, T2 param2)
    {
        StartCoroutine(DelayedCallCoroutine_P2(frameDelay, methodToCall, param1, param2));
    }

    public void StartDelayedCall(int frameDelay, DelayedMethod methodToCall)
    {
        StartCoroutine(DelayedCallCoroutine(frameDelay, methodToCall));
    }

    private IEnumerator DelayedCallCoroutine_P2<T1, T2>(int frameDelay, DelayedMethodWithParams_P2<T1, T2> methodToCall, T1 param1, T2 param2)
    {
        for (int i = 0; i < frameDelay; i++)
        {
            yield return null; // Wait for one frame
        }
        methodToCall?.Invoke(param1, param2); // Invoke the method with parameters
    }

    private IEnumerator DelayedCallCoroutine(int frameDelay, DelayedMethod methodToCall)
    {
        for (int i = 0; i < frameDelay; i++)
        {
            yield return null; // Wait for one frame
        }
        methodToCall?.Invoke(); // Invoke the method
    }



    public void StartDelayedTimeCall(float time, DelayedMethod methodToCall)
    {
        StartCoroutine(DelayedTimeCallCoroutine(time, methodToCall));
    }

    private IEnumerator DelayedTimeCallCoroutine(float time, DelayedMethod methodToCall)
    {
        yield return new WaitForSeconds(time);

        methodToCall?.Invoke(); // Invoke the method
    }

    public void StartDelayedTimeCall_P1<T1>(float time, DelayedMethodWithParams_P1<T1> methodToCall, T1 param1)
    {
        StartCoroutine(DelayedTimeCallCoroutine_P1(time, methodToCall, param1));
    }

    private IEnumerator DelayedTimeCallCoroutine_P1<T1>(float time, DelayedMethodWithParams_P1<T1> methodToCall, T1 param1)
    {
        yield return new WaitForSeconds(time);

        methodToCall?.Invoke(param1); // Invoke the method
    }



    public void StartDelayedTimeCall_P2<T1, T2>(float time, DelayedMethodWithParams_P2<T1, T2> methodToCall, T1 param1, T2 param2)
    {
        StartCoroutine(DelayedTimeCallCoroutine_P2(time, methodToCall, param1, param2));
    }

    private IEnumerator DelayedTimeCallCoroutine_P2<T1, T2>(float time, DelayedMethodWithParams_P2<T1, T2> methodToCall, T1 param1, T2 param2)
    {
        yield return new WaitForSeconds(time);

        methodToCall?.Invoke(param1, param2); // Invoke the method
    }

    public void StartDelayedTimeCall_P3<T1, T2, T3>(float time, DelayedMethodWithParams_P3<T1, T2, T3> methodToCall, T1 param1, T2 param2, T3 param3)
    {
        StartCoroutine(DelayedTimeCallCoroutine_P3(time, methodToCall, param1, param2, param3));
    }

    private IEnumerator DelayedTimeCallCoroutine_P3<T1, T2, T3>(float time, DelayedMethodWithParams_P3<T1, T2, T3> methodToCall, T1 param1, T2 param2, T3 param3)
    {
        yield return new WaitForSeconds(time);

        methodToCall?.Invoke(param1, param2, param3); // Invoke the method
    }

    public void StartDelayedTimeCall_P4<T1, T2, T3, T4>(float time, DelayedMethodWithParams_P4<T1, T2, T3, T4> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4)
    {
        StartCoroutine(DelayedTimeCallCoroutine_P4(time, methodToCall, param1, param2, param3, param4));
    }

    private IEnumerator DelayedTimeCallCoroutine_P4<T1, T2, T3, T4>(float time, DelayedMethodWithParams_P4<T1, T2, T3, T4> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4)
    {
        yield return new WaitForSeconds(time);

        methodToCall?.Invoke(param1, param2, param3, param4); // Invoke the method
    }
    public void StartDelayedTimeCall_P5<T1, T2, T3, T4, T5>(float time, DelayedMethodWithParams_P5<T1, T2, T3, T4, T5> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4, T5 param5)
    {
        StartCoroutine(DelayedTimeCallCoroutine_P5(time, methodToCall, param1, param2, param3, param4, param5));
    }

    private IEnumerator DelayedTimeCallCoroutine_P5<T1, T2, T3, T4, T5>(float time, DelayedMethodWithParams_P5<T1, T2, T3, T4, T5> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4, T5 param5)
    {
        yield return new WaitForSeconds(time);

        methodToCall?.Invoke(param1, param2, param3, param4, param5); // Invoke the method
    }

    public void StartDelayedTimeCall_P6<T1, T2, T3, T4, T5, T6>(float time, DelayedMethodWithParams_P6<T1, T2, T3, T4, T5, T6> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4, T5 param5, T6 param6)
    {
        StartCoroutine(DelayedTimeCallCoroutine_P6(time, methodToCall, param1, param2, param3, param4, param5, param6));
    }

    private IEnumerator DelayedTimeCallCoroutine_P6<T1, T2, T3, T4, T5, T6>(float time, DelayedMethodWithParams_P6<T1, T2, T3, T4, T5, T6> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4, T5 param5, T6 param6)
    {
        yield return new WaitForSeconds(time);

        methodToCall?.Invoke(param1, param2, param3, param4, param5, param6); // Invoke the method
    }




    public void StartDelayedUnscaledTimeCall(float time, DelayedMethod methodToCall)
    {
        StartCoroutine(DelayedUnscaledTimeCallCoroutine(time, methodToCall));
    }

    private IEnumerator DelayedUnscaledTimeCallCoroutine(float time, DelayedMethod methodToCall)
    {
        yield return new WaitForSecondsRealtime(time);

        methodToCall?.Invoke(); // Invoke the method
    }

    public void StartDelayedUnscaledTimeCall_P1<T1>(float time, DelayedMethodWithParams_P1<T1> methodToCall, T1 param1)
    {
        StartCoroutine(DelayedUnscaledTimeCallCoroutine_P1(time, methodToCall, param1));
    }

    private IEnumerator DelayedUnscaledTimeCallCoroutine_P1<T1>(float time, DelayedMethodWithParams_P1<T1> methodToCall, T1 param1)
    {
        yield return new WaitForSecondsRealtime(time);

        methodToCall?.Invoke(param1); // Invoke the method
    }



    public void StartDelayedUnscaledTimeCall_P2<T1, T2>(float time, DelayedMethodWithParams_P2<T1, T2> methodToCall, T1 param1, T2 param2)
    {
        StartCoroutine(DelayedUnscaledTimeCallCoroutine_P2(time, methodToCall, param1, param2));
    }

    private IEnumerator DelayedUnscaledTimeCallCoroutine_P2<T1, T2>(float time, DelayedMethodWithParams_P2<T1, T2> methodToCall, T1 param1, T2 param2)
    {
        yield return new WaitForSecondsRealtime(time);

        methodToCall?.Invoke(param1, param2); // Invoke the method
    }

    public void StartDelayedUnscaledTimeCall_P3<T1, T2, T3>(float time, DelayedMethodWithParams_P3<T1, T2, T3> methodToCall, T1 param1, T2 param2, T3 param3)
    {
        StartCoroutine(DelayedUnscaledTimeCallCoroutine_P3(time, methodToCall, param1, param2, param3));
    }

    private IEnumerator DelayedUnscaledTimeCallCoroutine_P3<T1, T2, T3>(float time, DelayedMethodWithParams_P3<T1, T2, T3> methodToCall, T1 param1, T2 param2, T3 param3)
    {
        yield return new WaitForSecondsRealtime(time);

        methodToCall?.Invoke(param1, param2, param3); // Invoke the method
    }

    public void StartDelayedUnscaledTimeCall_P4<T1, T2, T3, T4>(float time, DelayedMethodWithParams_P4<T1, T2, T3, T4> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4)
    {
        StartCoroutine(DelayedUnscaledTimeCallCoroutine_P4(time, methodToCall, param1, param2, param3, param4));
    }

    private IEnumerator DelayedUnscaledTimeCallCoroutine_P4<T1, T2, T3, T4>(float time, DelayedMethodWithParams_P4<T1, T2, T3, T4> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4)
    {
        yield return new WaitForSecondsRealtime(time);

        methodToCall?.Invoke(param1, param2, param3, param4); // Invoke the method
    }
    public void StartDelayedUnscaledTimeCall_P5<T1, T2, T3, T4, T5>(float time, DelayedMethodWithParams_P5<T1, T2, T3, T4, T5> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4, T5 param5)
    {
        StartCoroutine(DelayedUnscaledTimeCallCoroutine_P5(time, methodToCall, param1, param2, param3, param4, param5));
    }

    private IEnumerator DelayedUnscaledTimeCallCoroutine_P5<T1, T2, T3, T4, T5>(float time, DelayedMethodWithParams_P5<T1, T2, T3, T4, T5> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4, T5 param5)
    {
        yield return new WaitForSecondsRealtime(time);

        methodToCall?.Invoke(param1, param2, param3, param4, param5); // Invoke the method
    }

    public void StartDelayedUnscaledTimeCall_P6<T1, T2, T3, T4, T5, T6>(float time, DelayedMethodWithParams_P6<T1, T2, T3, T4, T5, T6> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4, T5 param5, T6 param6)
    {
        StartCoroutine(DelayedUnscaledTimeCallCoroutine_P6(time, methodToCall, param1, param2, param3, param4, param5, param6));
    }

    private IEnumerator DelayedUnscaledTimeCallCoroutine_P6<T1, T2, T3, T4, T5, T6>(float time, DelayedMethodWithParams_P6<T1, T2, T3, T4, T5, T6> methodToCall, T1 param1, T2 param2, T3 param3, T4 param4, T5 param5, T6 param6)
    {
        yield return new WaitForSecondsRealtime(time);

        methodToCall?.Invoke(param1, param2, param3, param4, param5, param6); // Invoke the method
    }



    public void LoadScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Cannot load scene with name: " + sceneName);
            return;
        }
        if (loadingScreen != null && progressBar != null)
        {
            loadingScreen.SetActive(true);
            // Reset the progress bar
            progressBar.value = 0;
        }

        StartCoroutine(LoadSceneAsync(sceneName));
    }

    private IEnumerator LoadSceneAsync(string sceneName)
    {
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = false;
        while (!asyncLoad.isDone)
        {
            // Update the progress bar
            if (loadingScreen != null && progressBar != null)
            {
                progressBar.value = asyncLoad.progress;
            }

            yield return null;
        }
        if (loadingScreen != null)
            loadingScreen.SetActive(false);
    }
    public void LoadSceneWithLoadingScene(string targetScene)
    {
        // Set the target scene in the LoadingManager
        SetSceneToLoad(targetScene);
        SceneManager.LoadScene("GameRes/Level/LoadingScene/LoadingScene");

    }
    public void SetSceneToLoad(string sceneName)
    {
        m_SceneToLoad = sceneName;
    }
    public string GetSceneToLoad()
    {
        return m_SceneToLoad;
    }
    public string GetCutsceneToLoad()
    {
        return m_SceneToLoad;
    }
    public void PauseGame(bool v)
    {
        if (v)
        {
            Time.timeScale = 0;
            Application.targetFrameRate = 30;
        }
        else
        {
            Time.timeScale = 1.0f;
            Application.targetFrameRate = GlobalSettingsManager.Instance.m_FrameRateLimit;
        }
    }

    public bool IsPauseGame()
    {
        return Time.timeScale < 0.1f;

    }
    private void LockCursor(bool v)
    {
        if (v)
        {
            UnityEngine.Cursor.lockState = CursorLockMode.Locked;
            UnityEngine.Cursor.visible = false;
        }
        else
        {
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }
    }
    private void BlockInput(bool v)
    {
        m_bEnableInput = !v;
    }
    public bool IsInputEnable()
    {
        return m_bEnableInput;
    }

    public bool IsLockCursor()
    {
        return UnityEngine.Cursor.lockState == CursorLockMode.Locked;
    }
    public void SetSwitchSceneContext(SwitchSceneContext context)
    {
        m_SwitchSceneContext = context;
    }
    public SwitchSceneContext GetSwitchSceneContext()
    {
        return m_SwitchSceneContext;
    }

    public void RequestLockCursor(bool v, LockLevel level)
    {
        m_CursorLockRequests[level] = v;
        UpdateCursorLockState();
    }

    private void UpdateCursorLockState()
    {
        // If any LockLevel requests not to lock, unlock the cursor
        foreach (KeyValuePair<LockLevel, bool> kvp in m_CursorLockRequests)
        {
            if (!kvp.Value)
            {
                LockCursor(false);
                return;
            }
        }

        // All request to lock
        LockCursor(true);
    }
    public void RequestBlockInput(bool v, LockLevel level)
    {
        m_BlockInputRequests[level] = v;
        UpdateBlockInputState();
    }
    private void UpdateBlockInputState()
    {
        foreach (KeyValuePair<LockLevel, bool> kvp in m_BlockInputRequests)
        {
            if (kvp.Value)
            {
                BlockInput(true);
                return;
            }
        }
        BlockInput(false);
    }

    private void Update()
    {
        const string m_TimeProperty = "_UnscaledTime";
        Shader.SetGlobalFloat(m_TimeProperty, Time.unscaledTime);
    }

    //public void StopGameLogic(bool v)
    //{
    //    m_bGameLogicRunning = v;
    //}
    //public bool IsGameLogicRunning()
    //{
    //    return m_bGameLogicRunning;
    //}
}
