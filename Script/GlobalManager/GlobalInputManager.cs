using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
public class GlobalInputManager : MonoBehaviour
{
    // ===== 新增：通用 Hold 跟踪器 =====
    private class HoldTracker
    {
        public CtrlButton m_Button;
        public InputAction m_Action;
        public float m_HoldThreshold;
        public bool m_TriggerOnce;
        public bool m_IsPressed;
        public bool m_HoldFired;
        public float m_Elapsed;

        public Action m_OnHold;                // 达到阈值瞬间回调（只触发一次或每次）
        public Action<float> m_OnHolding;      // 每帧（按下期间）回调，传入累计时长
        public Action m_OnCanceled;            // 释放且未达到阈值时（或触发一次后再次按住未到阈值）回调
    }
    public enum CtrlButton
    {
        KEY_1,
        KEY_2,
        KEY_3,
        KEY_4,
        KEY_5,
        KEY_6,
        KEY_7,
        KEY_8,
        KEY_9,
        KEY_0,

        KEY_F1,
        KEY_F2,
        KEY_F3,
        KEY_F4,
        KEY_F5,
        KEY_F6,
        KEY_F7,
        KEY_F8,
        KEY_F9,
        KEY_F10,
        KEY_F11,
        KEY_F12,

        E_KEY,
        F_KEY,
        Q_KEY,
        Z_KEY,
        G_KEY,
        H_KEY,
        X_KEY,
        C_KEY,

        TAB_KEY,
        MMB,
        RELOAD_KEY,
        SPACE_KEY,
        ESC_KEY,
        SHIFT_KEY,
        LMB,
        RMB,
        V_KEY,
        DEBUG_KEY,
        ENTER_KEY,

        KEY_MAX,
    }

    public enum Scheme
    {
        None,
        Keyboard,
        Gamepad,
    }
    public static GlobalInputManager Instance { get; private set; }

    public PlayerInput m_PlayerInput;
    private InputAction m_LeftMouseButton;
    private InputAction m_MiddleMouseButton;
    private InputAction m_RightMouseButton;
    private InputAction m_InputMousePos;
    private InputAction m_InputMouseDelta;
    private InputAction m_InputJoystickDelta;

    private InputAction m_TabKey;
    private InputAction m_SpaceKey;
    private InputAction m_ShiftKey;
    private InputAction m_UseKey;
    private InputAction m_ReloadKey;
    private InputAction m_FKey;
    private InputAction m_ESC;
    private InputAction m_MoveWASD;
    private InputAction m_VKey;
    private InputAction m_DebugKey;
    private InputAction m_EnterKey;
    private InputAction m_QKey;
    private InputAction m_ZKey;
    private InputAction m_GKey;
    private InputAction m_HKey;
    private InputAction m_XKey;
    private InputAction m_CKey;
    private InputAction m_CancelKey;
    private InputAction m_SubmitKey;
    private InputAction m_StartKey;

    private InputAction m_1Key;
    private InputAction m_2Key;
    private InputAction m_3Key;
    private InputAction m_4Key;
    private InputAction m_5Key;
    private InputAction m_6Key;
    private InputAction m_7Key;
    private InputAction m_8Key;
    private InputAction m_9Key;
    private InputAction m_0Key;

    private InputAction m_F1Key;
    private InputAction m_F2Key;
    private InputAction m_F3Key;
    private InputAction m_F4Key;
    private InputAction m_F5Key;
    private InputAction m_F6Key;
    private InputAction m_F7Key;
    private InputAction m_F8Key;
    private InputAction m_F9Key;
    private InputAction m_F10Key;
    private InputAction m_F11Key;
    private InputAction m_F12Key;
    [HideInInspector]
    public Vector2 m_MousePos;
    [HideInInspector]
    public Vector2 m_MouseDelta;
    [HideInInspector]
    public Vector2 m_JoystickDelta;
    [HideInInspector]
    public Vector2 m_MoveDirection;
    [HideInInspector]
    public bool m_LeftMouseButtonDown;
    [HideInInspector]
    public bool m_LeftMouseButtonUp;
    [HideInInspector]
    public bool m_LeftMouseButtonValue;
    [HideInInspector]
    public Action<bool> m_OnLeftMouseButtonEvent;
    [HideInInspector]
    public bool m_RightMouseButtonDown;
    [HideInInspector]
    public bool m_RightMouseButtonUp;
    [HideInInspector]
    public bool m_RightMouseButtonValue;
    [HideInInspector]
    public Action<bool> m_OnRightMouseButtonEvent;
    //[HideInInspector]
    //public bool m_MoveWKeyDown;
    //[HideInInspector]
    //public bool m_MoveWKeyUp;
    //[HideInInspector]
    //public bool m_MoveWKeyValue;
    //[HideInInspector]
    //public bool m_MoveAKeyDown;
    //[HideInInspector]
    //public bool m_MoveAKeyUp;
    //[HideInInspector]
    //public bool m_MoveAKeyValue;
    //[HideInInspector]
    //public bool m_MoveSKeyDown;
    //[HideInInspector]
    //public bool m_MoveSKeyUp;
    //[HideInInspector]
    //public bool m_MoveSKeyValue;
    //[HideInInspector]
    //public bool m_MoveDKeyDown;
    //[HideInInspector]
    //public bool m_MoveDKeyUp;
    //[HideInInspector]
    //public bool m_MoveDKeyValue;
    [HideInInspector]
    public bool m_TabKeyValue;
    [HideInInspector]
    public bool m_TabKeyDown;
    [HideInInspector]
    public bool m_TabKeyUp;
    [HideInInspector]
    public Action<bool> m_OnTabKeyEvent;
    [HideInInspector]
    public bool m_SpaceKeyDown;
    [HideInInspector]
    public bool m_SpaceKeyUp;
    [HideInInspector]
    public bool m_SpaceKeyValue;
    [HideInInspector]
    public Action<bool> m_OnSpaceKeyEvent;
    [HideInInspector]
    public bool m_ShiftKeyDown;
    [HideInInspector]
    public bool m_ShiftKeyUp;
    [HideInInspector]
    public bool m_ShiftKeyValue;
    [HideInInspector]
    public Action<bool> m_OnShiftKeyEvent;
    [HideInInspector]
    public bool m_EKeyDown;
    [HideInInspector]
    public bool m_EKeyUp;
    [HideInInspector]
    public bool m_EKeyValue;
    [HideInInspector]
    public Action<bool> m_OnUseKeyEvent;
    [HideInInspector]
    public bool m_ReloadKeyDown;
    [HideInInspector]
    public bool m_ReloadKeyUp;
    [HideInInspector]
    public bool m_ReloadKeyValue;
    [HideInInspector]
    public Action<bool> m_OnReloadKeyEvent;
    [HideInInspector]
    public bool m_FKeyDown;
    [HideInInspector]
    public bool m_FKeyUp;
    [HideInInspector]
    public bool m_FKeyValue;
    [HideInInspector]
    public Action<bool> m_OnFKeyEvent;
    [HideInInspector]
    public bool m_VKeyDown;
    [HideInInspector]
    public bool m_VKeyUp;
    [HideInInspector]
    public bool m_VKeyValue;
    [HideInInspector]
    public Action<bool> m_OnVKeyEvent;
    [HideInInspector]
    public bool m_DebugKeyDown; 
    [HideInInspector]
    public bool m_DebugKeyUp;
    [HideInInspector]
    public bool m_DebugKeyValue;
    [HideInInspector]
    public bool m_EnterKeyDown;
    [HideInInspector]
    public bool m_EnterKeyUp;
    [HideInInspector]
    public bool m_EnterKeyValue;
    
    [HideInInspector]
    public Action<bool> m_OnDebugKeyEvent;
    [HideInInspector]
    public Action<bool> m_OnEnterKeyEvent;
    [HideInInspector]
    public bool m_ESCKeyDown;
    [HideInInspector]
    public bool m_ESCKeyUp;
    [HideInInspector]
    public bool m_ESCKeyValue;
    [HideInInspector]
    public Action<bool> m_OnESCKeyEvent;
    [HideInInspector]
    public bool m_QKeyValue;
    [HideInInspector]
    public bool m_QKeyDown;
    [HideInInspector]
    public bool m_QKeyUp;
    [HideInInspector]
    public Action<bool> m_OnQKeyEvent;
    [HideInInspector]
    public bool m_ZKeyValue;
    [HideInInspector]
    public bool m_ZKeyDown;
    [HideInInspector]
    public bool m_ZKeyUp;
    [HideInInspector]
    public Action<bool> m_OnZKeyEvent;
    [HideInInspector]
    public bool m_GKeyValue;
    [HideInInspector]
    public bool m_GKeyDown;
    [HideInInspector]
    public bool m_GKeyUp;
    [HideInInspector]
    public Action<bool> m_OnGKeyEvent;

    [HideInInspector]
    public bool m_HKeyValue;
    [HideInInspector]
    public bool m_HKeyDown;
    [HideInInspector]
    public bool m_HKeyUp;
    [HideInInspector]
    public Action<bool> m_OnHKeyEvent;

    [HideInInspector]
    public bool m_XKeyValue;
    [HideInInspector]
    public bool m_XKeyDown;
    [HideInInspector]
    public bool m_XKeyUp;
    [HideInInspector]
    public Action<bool> m_OnXKeyEvent;

    [HideInInspector]
    public bool m_CKeyValue;
    [HideInInspector]
    public bool m_CKeyDown;
    [HideInInspector]
    public bool m_CKeyUp;
    [HideInInspector]
    public Action<bool> m_OnCKeyEvent;

    [HideInInspector]
    public bool m_CancelKeyValue;
    [HideInInspector]
    public bool m_CancelKeyDown;
    [HideInInspector]
    public bool m_CancelKeyUp;
    [HideInInspector]
    public Action<bool> m_OnCancelKeyEvent;

    [HideInInspector]
    public bool m_SubmitKeyValue;
    [HideInInspector]
    public bool m_SubmitKeyDown;
    [HideInInspector]
    public bool m_SubmitKeyUp;
    [HideInInspector]
    public Action<bool> m_OnSubmitKeyEvent;

    [HideInInspector]
    public bool m_StartKeyValue;
    [HideInInspector]
    public bool m_StartKeyDown;
    [HideInInspector]
    public bool m_StartKeyUp;
    [HideInInspector]
    public Action<bool> m_OnStartKeyEvent;
    

    [HideInInspector]
    public bool m_MiddleMouseButtonValue;
    [HideInInspector]
    public bool m_MiddleMouseButtonDown;
    [HideInInspector]
    public bool m_MiddleMouseButtonUp;
    [HideInInspector]
    public Action<bool> m_OnMiddleMouseButtonEvent;


    [HideInInspector]
    public bool m_1KeyDown;
    [HideInInspector]
    public bool m_1KeyUp;
    [HideInInspector]
    public bool m_1KeyValue;
    [HideInInspector]
    public Action<bool> m_On1KeyEvent;
    [HideInInspector]
    public bool m_2KeyDown;
    [HideInInspector]
    public bool m_2KeyUp;
    [HideInInspector]
    public bool m_2KeyValue;
    [HideInInspector]
    public Action<bool> m_On2KeyEvent;
    [HideInInspector]
    public bool m_3KeyDown;
    [HideInInspector]
    public bool m_3KeyUp;
    [HideInInspector]
    public bool m_3KeyValue;
    [HideInInspector]
    public Action<bool> m_On3KeyEvent;
    [HideInInspector]
    public bool m_4KeyDown;
    [HideInInspector]
    public bool m_4KeyUp;
    [HideInInspector]
    public bool m_4KeyValue;
    [HideInInspector]
    public Action<bool> m_On4KeyEvent;
    [HideInInspector]
    public bool m_5KeyDown;
    [HideInInspector]
    public bool m_5KeyUp;
    [HideInInspector]
    public bool m_5KeyValue;
    [HideInInspector]
    public Action<bool> m_On5KeyEvent;
    [HideInInspector]
    public bool m_6KeyDown;
    [HideInInspector]
    public bool m_6KeyUp;
    [HideInInspector]
    public bool m_6KeyValue;
    [HideInInspector]
    public Action<bool> m_On6KeyEvent;
    [HideInInspector]
    public bool m_7KeyDown;
    [HideInInspector]
    public bool m_7KeyUp;
    [HideInInspector]
    public bool m_7KeyValue;
    [HideInInspector]
    public Action<bool> m_On7KeyEvent;
    [HideInInspector]
    public bool m_8KeyDown;
    [HideInInspector]
    public bool m_8KeyUp;
    [HideInInspector]
    public bool m_8KeyValue;
    [HideInInspector]
    public Action<bool> m_On8KeyEvent;
    [HideInInspector]
    public bool m_9KeyDown;
    [HideInInspector]
    public bool m_9KeyUp;
    [HideInInspector]
    public bool m_9KeyValue;
    [HideInInspector]
    public Action<bool> m_On9KeyEvent;
    [HideInInspector]
    public bool m_0KeyDown;
    [HideInInspector]
    public bool m_0KeyUp;
    [HideInInspector]
    public bool m_0KeyValue;
    [HideInInspector]
    public Action<bool> m_On0KeyEvent;

    [HideInInspector] public bool m_F1KeyDown;
    [HideInInspector] public bool m_F1KeyUp;
    [HideInInspector] public bool m_F1KeyValue;
    [HideInInspector] public Action<bool> m_OnF1KeyEvent;

    [HideInInspector] public bool m_F2KeyDown;
    [HideInInspector] public bool m_F2KeyUp;
    [HideInInspector] public bool m_F2KeyValue;
    [HideInInspector] public Action<bool> m_OnF2KeyEvent;

    [HideInInspector] public bool m_F3KeyDown;
    [HideInInspector] public bool m_F3KeyUp;
    [HideInInspector] public bool m_F3KeyValue;
    [HideInInspector] public Action<bool> m_OnF3KeyEvent;

    [HideInInspector] public bool m_F4KeyDown;
    [HideInInspector] public bool m_F4KeyUp;
    [HideInInspector] public bool m_F4KeyValue;
    [HideInInspector] public Action<bool> m_OnF4KeyEvent;

    [HideInInspector] public bool m_F5KeyDown;
    [HideInInspector] public bool m_F5KeyUp;
    [HideInInspector] public bool m_F5KeyValue;
    [HideInInspector] public Action<bool> m_OnF5KeyEvent;

    [HideInInspector] public bool m_F6KeyDown;
    [HideInInspector] public bool m_F6KeyUp;
    [HideInInspector] public bool m_F6KeyValue;
    [HideInInspector] public Action<bool> m_OnF6KeyEvent;

    [HideInInspector] public bool m_F7KeyDown;
    [HideInInspector] public bool m_F7KeyUp;
    [HideInInspector] public bool m_F7KeyValue;
    [HideInInspector] public Action<bool> m_OnF7KeyEvent;

    [HideInInspector] public bool m_F8KeyDown;
    [HideInInspector] public bool m_F8KeyUp;
    [HideInInspector] public bool m_F8KeyValue;
    [HideInInspector] public Action<bool> m_OnF8KeyEvent;

    [HideInInspector] public bool m_F9KeyDown;
    [HideInInspector] public bool m_F9KeyUp;
    [HideInInspector] public bool m_F9KeyValue;
    [HideInInspector] public Action<bool> m_OnF9KeyEvent;

    [HideInInspector] public bool m_F10KeyDown;
    [HideInInspector] public bool m_F10KeyUp;
    [HideInInspector] public bool m_F10KeyValue;
    [HideInInspector] public Action<bool> m_OnF10KeyEvent;

    [HideInInspector] public bool m_F11KeyDown;
    [HideInInspector] public bool m_F11KeyUp;
    [HideInInspector] public bool m_F11KeyValue;
    [HideInInspector] public Action<bool> m_OnF11KeyEvent;

    [HideInInspector] public bool m_F12KeyDown;
    [HideInInspector] public bool m_F12KeyUp;
    [HideInInspector] public bool m_F12KeyValue;
    [HideInInspector] public Action<bool> m_OnF12KeyEvent;

    private bool m_bEnable = false;
    private bool m_bInit = false;
    private bool m_bEnableGameInput = true;
    private Scheme m_CurrentScheme = Scheme.None;


    private GameObject m_GamepadObject;



    public float vibrationDuration = 0.5f;
    private float m_Timer;
    private bool m_IsVibrating = false;

    // ===== 新增：Hold 管理容器 =====
    [Header("Hold 设置（默认阈值秒）")]
    public float m_DefaultHoldThreshold = 0.35f;

    private Dictionary<CtrlButton, HoldTracker> m_HoldMap = new Dictionary<CtrlButton, HoldTracker>();
    private Dictionary<CtrlButton, InputAction> m_ButtonToAction = new Dictionary<CtrlButton, InputAction>();
    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Initialize();
    }
    protected void Initialize()
    {

    }
    private void Start()
    {
        //InitInput();
        ChangeScheme(Scheme.Gamepad);
    }

    private void OnEnable()
    {
        EnableInput();
    }

    private void OnDisable()
    {
        DisableInput();
    }

    public void ChangeScheme(Scheme scheme)
    {
        if(scheme != m_CurrentScheme) 
        {
            DisableInput();
            InitInput(scheme);
            m_CurrentScheme = scheme;
            //m_PlayerInput.SwitchCurrentActionMap
            //SwitchCurrentControlScheme
            //m_PlayerInput.currentActionMap = 
            //m_PlayerInput.SwitchCurrentControlScheme("Gamepad", Gamepad.current);
        }
    }

    public void ChangeActionMap()
    {
        //playerInput.SwitchCurrentActionMap("UI");
    }

    private void InitInput(Scheme scheme)
    {
        string actionName = "Gameplay";
        m_LeftMouseButton = m_PlayerInput.actions[actionName +"/MouseLeft"];
        m_RightMouseButton = m_PlayerInput.actions[actionName + "/MouseRight"];
        m_InputMousePos = m_PlayerInput.actions[actionName + "/MousePos"];
        m_InputMouseDelta = m_PlayerInput.actions[actionName + "/MouseDelta"];
        m_InputJoystickDelta = m_PlayerInput.actions[actionName + "/JoystickDelta"];
        //m_MouseWheel = m_PlayerInput.actions["Input/MouseWheel"];
        //m_MoveWKey = m_PlayerInput.actions["Input/MoveW"];
        //m_MoveAKey = m_PlayerInput.actions["Input/MoveA"];
        //m_MoveSKey = m_PlayerInput.actions["Input/MoveS"];
        //m_MoveDKey = m_PlayerInput.actions["Input/MoveD"];
        m_TabKey = m_PlayerInput.actions[actionName + "/Tab"];
        m_SpaceKey = m_PlayerInput.actions[actionName + "/Space"];
        m_ShiftKey = m_PlayerInput.actions[actionName + "/Shift"];
        m_UseKey = m_PlayerInput.actions[actionName + "/Use"];
        m_ReloadKey = m_PlayerInput.actions[actionName + "/Reload"];
        m_FKey = m_PlayerInput.actions[actionName + "/F"];
        m_ESC = m_PlayerInput.actions[actionName + "/ESC"];
        m_MoveWASD = m_PlayerInput.actions[actionName + "/MoveWASD"];
        m_VKey = m_PlayerInput.actions[actionName + "/V"];
        m_DebugKey = m_PlayerInput.actions[actionName + "/Debug"];
        m_EnterKey = m_PlayerInput.actions[actionName + "/Enter"];
        m_QKey = m_PlayerInput.actions[actionName + "/Q"];
        m_ZKey = m_PlayerInput.actions[actionName + "/Z"];
        m_GKey = m_PlayerInput.actions[actionName + "/G"];
        m_HKey = m_PlayerInput.actions[actionName + "/H"];
        m_XKey = m_PlayerInput.actions[actionName + "/X"];
        m_CKey = m_PlayerInput.actions[actionName + "/C"];
        m_MiddleMouseButton = m_PlayerInput.actions[actionName + "/MouseMiddle"];

        m_CancelKey = m_PlayerInput.actions[actionName + "/Cancel"];
        m_SubmitKey = m_PlayerInput.actions[actionName + "/Submit"];
        m_StartKey = m_PlayerInput.actions[actionName + "/Start"];


        m_1Key = m_PlayerInput.actions[actionName + "/Key_1"];
        m_2Key = m_PlayerInput.actions[actionName + "/Key_2"];
        m_3Key = m_PlayerInput.actions[actionName + "/Key_3"];
        m_4Key = m_PlayerInput.actions[actionName + "/Key_4"];
        m_5Key = m_PlayerInput.actions[actionName + "/Key_5"];
        m_6Key = m_PlayerInput.actions[actionName + "/Key_6"];
        m_7Key = m_PlayerInput.actions[actionName + "/Key_7"];
        m_8Key = m_PlayerInput.actions[actionName + "/Key_8"];
        m_9Key = m_PlayerInput.actions[actionName + "/Key_9"];
        m_0Key = m_PlayerInput.actions[actionName + "/Key_0"];

        m_F1Key = m_PlayerInput.actions[actionName + "/Key_F1"];
        m_F2Key = m_PlayerInput.actions[actionName + "/Key_F2"];
        m_F3Key = m_PlayerInput.actions[actionName + "/Key_F3"];
        m_F4Key = m_PlayerInput.actions[actionName + "/Key_F4"];
        m_F5Key = m_PlayerInput.actions[actionName + "/Key_F5"];
        m_F6Key = m_PlayerInput.actions[actionName + "/Key_F6"];
        m_F7Key = m_PlayerInput.actions[actionName + "/Key_F7"];
        m_F8Key = m_PlayerInput.actions[actionName + "/Key_F8"];
        m_F9Key = m_PlayerInput.actions[actionName + "/Key_F9"];
        m_F10Key = m_PlayerInput.actions[actionName + "/Key_F10"];
        m_F11Key = m_PlayerInput.actions[actionName + "/Key_F11"];
        m_F12Key = m_PlayerInput.actions[actionName + "/Key_F12"];

        // ===== 新增：CtrlButton -> InputAction 映射 =====
        m_ButtonToAction[CtrlButton.TAB_KEY] = m_TabKey;
        m_ButtonToAction[CtrlButton.F_KEY] = m_FKey;
        m_ButtonToAction[CtrlButton.E_KEY] = m_UseKey;
        m_ButtonToAction[CtrlButton.SPACE_KEY] = m_SpaceKey;
        m_ButtonToAction[CtrlButton.SHIFT_KEY] = m_ShiftKey;
        m_ButtonToAction[CtrlButton.ESC_KEY] = m_ESC;
        m_ButtonToAction[CtrlButton.LMB] = m_LeftMouseButton;
        m_ButtonToAction[CtrlButton.RMB] = m_RightMouseButton;
        m_ButtonToAction[CtrlButton.MMB] = m_MiddleMouseButton;
        m_ButtonToAction[CtrlButton.Q_KEY] = m_QKey;
        m_ButtonToAction[CtrlButton.Z_KEY] = m_ZKey;
        m_ButtonToAction[CtrlButton.G_KEY] = m_GKey;
        m_ButtonToAction[CtrlButton.H_KEY] = m_HKey;
        m_ButtonToAction[CtrlButton.X_KEY] = m_XKey;
        m_ButtonToAction[CtrlButton.C_KEY] = m_CKey;
        m_ButtonToAction[CtrlButton.KEY_1] = m_1Key;
        m_ButtonToAction[CtrlButton.KEY_2] = m_2Key;
        m_ButtonToAction[CtrlButton.KEY_3] = m_3Key;
        m_ButtonToAction[CtrlButton.KEY_4] = m_4Key;
        m_ButtonToAction[CtrlButton.KEY_5] = m_5Key;
        m_ButtonToAction[CtrlButton.KEY_6] = m_6Key;
        m_ButtonToAction[CtrlButton.KEY_7] = m_7Key;
        m_ButtonToAction[CtrlButton.KEY_8] = m_8Key;
        m_ButtonToAction[CtrlButton.KEY_9] = m_9Key;
        m_ButtonToAction[CtrlButton.KEY_0] = m_0Key;

        m_ButtonToAction[CtrlButton.KEY_F1] = m_F1Key;
        m_ButtonToAction[CtrlButton.KEY_F2] = m_F2Key;
        m_ButtonToAction[CtrlButton.KEY_F3] = m_F3Key;
        m_ButtonToAction[CtrlButton.KEY_F4] = m_F4Key;
        m_ButtonToAction[CtrlButton.KEY_F5] = m_F5Key;
        m_ButtonToAction[CtrlButton.KEY_F6] = m_F6Key;
        m_ButtonToAction[CtrlButton.KEY_F7] = m_F7Key;
        m_ButtonToAction[CtrlButton.KEY_F8] = m_F8Key;
        m_ButtonToAction[CtrlButton.KEY_F9] = m_F9Key;
        m_ButtonToAction[CtrlButton.KEY_F10] = m_F10Key;
        m_ButtonToAction[CtrlButton.KEY_F11] = m_F11Key;
        m_ButtonToAction[CtrlButton.KEY_F12] = m_F12Key;

        m_ButtonToAction[CtrlButton.E_KEY] = m_UseKey;
        m_ButtonToAction[CtrlButton.F_KEY] = m_FKey;
        m_ButtonToAction[CtrlButton.Q_KEY] = m_QKey;
        m_ButtonToAction[CtrlButton.Z_KEY] = m_ZKey;
        m_ButtonToAction[CtrlButton.G_KEY] = m_GKey;
        m_ButtonToAction[CtrlButton.H_KEY] = m_HKey;
        m_ButtonToAction[CtrlButton.X_KEY] = m_XKey;
        m_ButtonToAction[CtrlButton.C_KEY] = m_CKey;
        m_ButtonToAction[CtrlButton.MMB] = m_MiddleMouseButton;
        m_ButtonToAction[CtrlButton.RELOAD_KEY] = m_ReloadKey;
        m_ButtonToAction[CtrlButton.SPACE_KEY] = m_SpaceKey;
        m_ButtonToAction[CtrlButton.ESC_KEY] = m_ESC;
        m_ButtonToAction[CtrlButton.SHIFT_KEY] = m_ShiftKey;
        m_ButtonToAction[CtrlButton.LMB] = m_LeftMouseButton;
        m_ButtonToAction[CtrlButton.RMB] = m_RightMouseButton;
        m_ButtonToAction[CtrlButton.V_KEY] = m_VKey;
        m_ButtonToAction[CtrlButton.DEBUG_KEY] = m_DebugKey;
        m_ButtonToAction[CtrlButton.ENTER_KEY] = m_EnterKey;
        //m_ButtonToAction[CtrlButton.V_ENTER_KEY] = m_CancelKey;
        //m_ButtonToAction[CtrlButton.V_ENTER_KEY] = m_SubmitKey;
        //m_ButtonToAction[CtrlButton.V_ENTER_KEY] = m_StartKey;
 
        m_bInit = true;
        EnableInput();
    }

    private void EnableInput()
    {
        if(!m_bEnable && m_bInit)
        {
            m_LeftMouseButton.performed += OnLeftMouseButton;
            m_RightMouseButton.performed += OnRightMouseButton;
            m_InputMousePos.performed += OnMouseMoveMy;
            m_InputMouseDelta.performed += OnMouseDeltaMy;
            m_InputJoystickDelta.performed += OnJoystickDeltaMy;
            //m_MouseWheel.performed += OnMouseWheelMy;
            //m_MoveWKey.performed += OnMoveWKey;
            //m_MoveAKey.performed += OnMoveAKey;
            //m_MoveSKey.performed += OnMoveSKey;
            //m_MoveDKey.performed += OnMoveDKey;
            m_TabKey.performed += OnTabKey;
            m_SpaceKey.performed += OnSpaceKey;
            m_ShiftKey.performed += OnShiftKey;
            m_UseKey.performed += OnUseKey;
            m_ReloadKey.performed += OnReloadKey;
            m_FKey.performed += OnFKey;
            m_VKey.performed += OnVKey;
            m_DebugKey.performed += OnDebugKey;
            m_EnterKey.performed += OnEnterKey;
            m_ESC.performed += OnESCKey;
            m_MoveWASD.performed += OnWASD;

            m_QKey.performed += OnQKey;
            m_ZKey.performed += OnZKey;
            m_GKey.performed += OnGKey;
            m_HKey.performed += OnHKey;
            m_XKey.performed += OnXKey;
            m_CKey.performed += OnCKey;
            m_CancelKey.performed += OnCancelKey;
            m_SubmitKey.performed += OnSubmitKey;
            m_StartKey.performed += OnStartKey;
            m_MiddleMouseButton.performed += OnMiddleMouseButton;

            m_1Key.performed += On1Key;
            m_2Key.performed += On2Key;
            m_3Key.performed += On3Key;
            m_4Key.performed += On4Key;
            m_5Key.performed += On5Key;
            m_6Key.performed += On6Key;
            m_7Key.performed += On7Key;
            m_8Key.performed += On8Key;
            m_9Key.performed += On9Key;
            m_0Key.performed += On0Key;
            m_F1Key.performed += OnF1Key;
            m_F2Key.performed += OnF2Key;
            m_F3Key.performed += OnF3Key;
            m_F4Key.performed += OnF4Key;
            m_F5Key.performed += OnF5Key;
            m_F6Key.performed += OnF6Key;
            m_F7Key.performed += OnF7Key;
            m_F8Key.performed += OnF8Key;
            m_F9Key.performed += OnF9Key;
            m_F10Key.performed += OnF10Key;
            m_F11Key.performed += OnF11Key;
            m_F12Key.performed += OnF12Key;

            // ===== 新增：为已注册 Hold 的按键订阅 started/canceled =====
            foreach (KeyValuePair<CtrlButton, HoldTracker> kv in m_HoldMap)
            {
                if (kv.Value != null && kv.Value.m_Action != null)
                {
                    kv.Value.m_Action.started += OnHoldStarted;
                    kv.Value.m_Action.canceled += OnHoldCanceled;
                }
            }

            m_bEnable = true;
        }
    }

    private void DisableInput()
    {
        if (m_bEnable && m_bInit)
        {
            m_LeftMouseButton.performed -= OnLeftMouseButton;
            m_RightMouseButton.performed -= OnRightMouseButton;
            m_InputMousePos.performed -= OnMouseMoveMy;
            m_InputMouseDelta.performed -= OnMouseDeltaMy;
            m_InputJoystickDelta.performed -= OnJoystickDeltaMy;
            //m_MouseWheel.performed -= OnMouseWheelMy;
            //m_MoveWKey.performed -= OnMoveWKey;
            //m_MoveAKey.performed -= OnMoveAKey;
            //m_MoveSKey.performed -= OnMoveSKey;
            //m_MoveDKey.performed -= OnMoveDKey;
            m_TabKey.performed -= OnTabKey;
            m_SpaceKey.performed -= OnSpaceKey;
            m_ShiftKey.performed -= OnShiftKey;
            m_UseKey.performed -= OnUseKey;
            m_ReloadKey.performed -= OnReloadKey;
            m_FKey.performed -= OnFKey;
            m_VKey.performed -= OnVKey;
            m_DebugKey.performed -= OnDebugKey;
            m_EnterKey.performed -= OnEnterKey;
            m_ESC.performed -= OnESCKey;
            m_MoveWASD.performed -= OnWASD;

            m_QKey.performed -= OnQKey;
            m_ZKey.performed -= OnZKey;
            m_GKey.performed -= OnGKey;
            m_HKey.performed -= OnHKey;
            m_XKey.performed -= OnXKey;
            m_CKey.performed -= OnCKey;
            m_CancelKey.performed -= OnCancelKey;
            m_SubmitKey.performed -= OnSubmitKey;
            m_StartKey.performed -= OnStartKey;
            m_MiddleMouseButton.performed -= OnMiddleMouseButton;


            m_1Key.performed -= On1Key;
            m_2Key.performed -= On2Key;
            m_3Key.performed -= On3Key;
            m_4Key.performed -= On4Key;
            m_5Key.performed -= On5Key;
            m_6Key.performed -= On6Key;
            m_7Key.performed -= On7Key;
            m_8Key.performed -= On8Key;
            m_9Key.performed -= On9Key;
            m_0Key.performed -= On0Key;
            m_F1Key.performed -= OnF1Key;
            m_F2Key.performed -= OnF2Key;
            m_F3Key.performed -= OnF3Key;
            m_F4Key.performed -= OnF4Key;
            m_F5Key.performed -= OnF5Key;
            m_F6Key.performed -= OnF6Key;
            m_F7Key.performed -= OnF7Key;
            m_F8Key.performed -= OnF8Key;
            m_F9Key.performed -= OnF9Key;
            m_F10Key.performed -= OnF10Key;
            m_F11Key.performed -= OnF11Key;
            m_F12Key.performed -= OnF12Key;

            // ===== 新增：取消订阅 started/canceled =====
            foreach (KeyValuePair<CtrlButton, HoldTracker> kv in m_HoldMap)
            {
                if (kv.Value != null && kv.Value.m_Action != null)
                {
                    kv.Value.m_Action.started -= OnHoldStarted;
                    kv.Value.m_Action.canceled -= OnHoldCanceled;
                }
            }

            m_bEnable = false;
        }
    }

    private void OnTabKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_TabKeyValue = context.ReadValueAsButton();
        m_TabKeyDown = m_TabKeyValue;
        m_TabKeyUp = !m_TabKeyValue;
        m_OnTabKeyEvent?.Invoke(m_TabKeyValue);
    }

    private void OnFKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_FKeyValue = context.ReadValueAsButton();
        m_FKeyDown = m_FKeyValue;
        m_FKeyUp = !m_FKeyValue;
        m_OnFKeyEvent?.Invoke(m_FKeyValue);
    }
    private void OnQKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_QKeyValue = context.ReadValueAsButton();
        m_QKeyDown = m_QKeyValue;
        m_QKeyUp = !m_QKeyValue;
        m_OnQKeyEvent?.Invoke(m_QKeyValue);
    }
    private void OnZKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_ZKeyValue = context.ReadValueAsButton();
        m_ZKeyDown = m_ZKeyValue;
        m_ZKeyUp = !m_ZKeyValue;
        m_OnZKeyEvent?.Invoke(m_ZKeyValue);
    }
    private void OnCancelKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_CancelKeyValue = context.ReadValueAsButton();
        m_CancelKeyDown = m_CancelKeyValue;
        m_CancelKeyUp = !m_CancelKeyValue;
        m_OnCancelKeyEvent?.Invoke(m_CancelKeyValue);
    }
    private void OnSubmitKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_SubmitKeyValue = context.ReadValueAsButton();
        m_SubmitKeyDown = m_SubmitKeyValue;
        m_SubmitKeyUp = !m_SubmitKeyValue;
        m_OnSubmitKeyEvent?.Invoke(m_SubmitKeyValue);

        if (EventSystem.current.currentSelectedGameObject != null)
        {
            //UIConditionInput uiConditionInput = EventSystem.current.currentSelectedGameObject.GetComponent<UIConditionInput>();
            //if(uiConditionInput != null)
            //{
            //    uiConditionInput.OnGamepadSubmit(m_SubmitKeyValue);
            //}
        }
    }
    private void OnStartKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_StartKeyValue = context.ReadValueAsButton();
        m_StartKeyDown = m_StartKeyValue;
        m_StartKeyUp = !m_StartKeyValue;
        m_OnStartKeyEvent?.Invoke(m_StartKeyValue);
    }

    private void OnGKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_GKeyValue = context.ReadValueAsButton();
        m_GKeyDown = m_GKeyValue;
        m_GKeyUp = !m_GKeyValue;
        m_OnGKeyEvent?.Invoke(m_GKeyValue);
    }
    private void OnHKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_HKeyValue = context.ReadValueAsButton();
        m_HKeyDown = m_HKeyValue;
        m_HKeyUp = !m_HKeyValue;
        m_OnHKeyEvent?.Invoke(m_HKeyValue);
    }
    private void OnXKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_XKeyValue = context.ReadValueAsButton();
        m_XKeyDown = m_XKeyValue;
        m_XKeyUp = !m_XKeyValue;
        m_OnXKeyEvent?.Invoke(m_XKeyValue);
    }
    private void OnCKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_CKeyValue = context.ReadValueAsButton();
        m_CKeyDown = m_CKeyValue;
        m_CKeyUp = !m_CKeyValue;
        m_OnCKeyEvent?.Invoke(m_CKeyValue);
    }
    private void OnMiddleMouseButton(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_MiddleMouseButtonValue = context.ReadValueAsButton();
        m_MiddleMouseButtonDown = m_MiddleMouseButtonValue;
        m_MiddleMouseButtonUp = !m_MiddleMouseButtonValue;
        m_OnMiddleMouseButtonEvent?.Invoke(m_MiddleMouseButtonValue);
    }
   
    private void OnVKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_VKeyValue = context.ReadValueAsButton();
        m_VKeyDown = m_VKeyValue;
        m_VKeyUp = !m_VKeyValue;
        m_OnVKeyEvent?.Invoke(m_VKeyValue);
    }
    private void OnDebugKey(InputAction.CallbackContext context)
    {
        m_DebugKeyValue = context.ReadValueAsButton();
        m_DebugKeyDown = m_DebugKeyValue;
        m_DebugKeyUp = !m_DebugKeyValue;
        m_OnDebugKeyEvent?.Invoke(m_DebugKeyValue);
    }
    private void OnEnterKey(InputAction.CallbackContext context)
    {
        m_EnterKeyValue = context.ReadValueAsButton();
        m_EnterKeyDown = m_EnterKeyValue;
        m_EnterKeyUp = !m_EnterKeyValue;
        m_OnEnterKeyEvent?.Invoke(m_EnterKeyValue);
    }
    private void OnReloadKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_ReloadKeyValue = context.ReadValueAsButton();
        m_ReloadKeyDown = m_ReloadKeyValue;
        m_ReloadKeyUp = !m_ReloadKeyValue;
        m_OnReloadKeyEvent?.Invoke(m_ReloadKeyValue);
    }

    private void OnUseKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_EKeyValue = context.ReadValueAsButton();
        m_EKeyDown = m_EKeyValue;
        m_EKeyUp = !m_EKeyValue;
        m_OnUseKeyEvent?.Invoke(m_EKeyValue);
    }

    private void OnShiftKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_ShiftKeyValue = context.ReadValueAsButton();
        m_ShiftKeyDown = m_ShiftKeyValue;
        m_ShiftKeyUp = !m_ShiftKeyValue;
        m_OnShiftKeyEvent?.Invoke(m_ShiftKeyValue);
    }

    private void OnSpaceKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_SpaceKeyValue = context.ReadValueAsButton();
        m_SpaceKeyDown = m_SpaceKeyValue;
        m_SpaceKeyUp = !m_SpaceKeyValue;
        m_OnSpaceKeyEvent?.Invoke(m_SpaceKeyValue);
    }
    /*
    private void OnMoveDKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_MoveDKeyValue = context.ReadValueAsButton();
        m_MoveDKeyDown = m_MoveDKeyValue;
        m_MoveDKeyUp = !m_MoveDKeyValue;
    }

    private void OnMoveSKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_MoveSKeyValue = context.ReadValueAsButton();
        m_MoveSKeyDown = m_MoveSKeyValue;
        m_MoveSKeyUp = !m_MoveSKeyValue;
    }

    private void OnMoveAKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_MoveAKeyValue = context.ReadValueAsButton();
        m_MoveAKeyDown = m_MoveAKeyValue;
        m_MoveAKeyUp = !m_MoveAKeyValue;
    }

    private void OnMoveWKey(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_MoveWKeyValue = context.ReadValueAsButton();
        m_MoveWKeyDown = m_MoveWKeyValue;
        m_MoveWKeyUp = !m_MoveWKeyValue;
    }
    */
    //public void OnMouseWheelMy(InputAction.CallbackContext context)
    //{
        //m_MouseWheelDelta = context.ReadValue<float>();
        //Debug.Log($"Mouse Wheel scrolled: {m_MouseWheelDelta}");
    //}

    private void OnMouseMoveMy(InputAction.CallbackContext context)
    {
        //m_MousePos = context.ReadValue<Vector2>();
        //Debug.Log($"Mouse moved: {m_MouseDelta}");
    }
    private void OnMouseDeltaMy(InputAction.CallbackContext context)
    {
        //m_MouseDelta = context.ReadValue<Vector2>();
        //Debug.Log($"Mouse moved: {m_MouseDelta}");
    }
    private void OnJoystickDeltaMy(InputAction.CallbackContext context)
    {
        //m_MouseDelta = context.ReadValue<Vector2>();
        //Debug.Log($"Mouse moved: {m_MouseDelta}");

    }
    

    private void OnWASD(InputAction.CallbackContext context)
    {
        //m_MoveDirection = context.ReadValue<Vector2>();
        //Debug.Log($"OnWASD: {m_MoveDirection}");
    }
    private void OnRightMouseButton(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_RightMouseButtonValue = context.ReadValueAsButton();
        m_RightMouseButtonDown = m_RightMouseButtonValue;
        m_RightMouseButtonUp = !m_RightMouseButtonValue;
        m_OnRightMouseButtonEvent?.Invoke(m_RightMouseButtonValue);
    }
    private void OnLeftMouseButton(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        //Debug.Log("OnLeftMouseButton");
        m_LeftMouseButtonValue = context.ReadValueAsButton();
        m_LeftMouseButtonDown = m_LeftMouseButtonValue;
        m_LeftMouseButtonUp = !m_LeftMouseButtonValue;
        m_OnLeftMouseButtonEvent?.Invoke(m_LeftMouseButtonValue);
    }
    private void OnESCKey(InputAction.CallbackContext context)
    {
        m_ESCKeyValue = context.ReadValueAsButton();
        m_ESCKeyDown = m_ESCKeyValue;
        m_ESCKeyUp = !m_ESCKeyValue;
        m_OnESCKeyEvent?.Invoke(m_ESCKeyValue);
    }

    private void On1Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_1KeyValue = context.ReadValueAsButton();
        m_1KeyDown = m_1KeyValue;
        m_1KeyUp = !m_1KeyValue;
        m_On1KeyEvent?.Invoke(m_1KeyValue);
    }

    private void On2Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_2KeyValue = context.ReadValueAsButton();
        m_2KeyDown = m_2KeyValue;
        m_2KeyUp = !m_2KeyValue;
        m_On2KeyEvent?.Invoke(m_2KeyValue);
    }
    private void On3Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_3KeyValue = context.ReadValueAsButton();
        m_3KeyDown = m_3KeyValue;
        m_3KeyUp = !m_3KeyValue;
        m_On3KeyEvent?.Invoke(m_3KeyValue);
    }
    private void On4Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_4KeyValue = context.ReadValueAsButton();
        m_4KeyDown = m_4KeyValue;
        m_4KeyUp = !m_4KeyValue;
        m_On4KeyEvent?.Invoke(m_4KeyValue);
    }
    private void On5Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_5KeyValue = context.ReadValueAsButton();
        m_5KeyDown = m_5KeyValue;
        m_5KeyUp = !m_5KeyValue;
        m_On5KeyEvent?.Invoke(m_5KeyValue);
    }
    private void On6Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_6KeyValue = context.ReadValueAsButton();
        m_6KeyDown = m_6KeyValue;
        m_6KeyUp = !m_6KeyValue;
        m_On6KeyEvent?.Invoke(m_6KeyValue);
    }
    private void On7Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_7KeyValue = context.ReadValueAsButton();
        m_7KeyDown = m_7KeyValue;
        m_7KeyUp = !m_7KeyValue;
        m_On7KeyEvent?.Invoke(m_7KeyValue);
    }
    private void On8Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_8KeyValue = context.ReadValueAsButton();
        m_8KeyDown = m_8KeyValue;
        m_8KeyUp = !m_8KeyValue;
        m_On8KeyEvent?.Invoke(m_8KeyValue);
    }
    private void On9Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_9KeyValue = context.ReadValueAsButton();
        m_9KeyDown = m_9KeyValue;
        m_9KeyUp = !m_9KeyValue;
        m_On9KeyEvent?.Invoke(m_9KeyValue);
    }
    private void On0Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_0KeyValue = context.ReadValueAsButton();
        m_0KeyDown = m_0KeyValue;
        m_0KeyUp = !m_0KeyValue;
        m_On0KeyEvent?.Invoke(m_0KeyValue);
    }
    private void OnF1Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F1KeyValue = context.ReadValueAsButton();
        m_F1KeyDown = m_F1KeyValue;
        m_F1KeyUp = !m_F1KeyValue;
        m_OnF1KeyEvent?.Invoke(m_F1KeyValue);
    }

    private void OnF2Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F2KeyValue = context.ReadValueAsButton();
        m_F2KeyDown = m_F2KeyValue;
        m_F2KeyUp = !m_F2KeyValue;
        m_OnF2KeyEvent?.Invoke(m_F2KeyValue);
    }

    private void OnF3Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F3KeyValue = context.ReadValueAsButton();
        m_F3KeyDown = m_F3KeyValue;
        m_F3KeyUp = !m_F3KeyValue;
        m_OnF3KeyEvent?.Invoke(m_F3KeyValue);
    }

    private void OnF4Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F4KeyValue = context.ReadValueAsButton();
        m_F4KeyDown = m_F4KeyValue;
        m_F4KeyUp = !m_F4KeyValue;
        m_OnF4KeyEvent?.Invoke(m_F4KeyValue);
    }

    private void OnF5Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F5KeyValue = context.ReadValueAsButton();
        m_F5KeyDown = m_F5KeyValue;
        m_F5KeyUp = !m_F5KeyValue;
        m_OnF5KeyEvent?.Invoke(m_F5KeyValue);
    }

    private void OnF6Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F6KeyValue = context.ReadValueAsButton();
        m_F6KeyDown = m_F6KeyValue;
        m_F6KeyUp = !m_F6KeyValue;
        m_OnF6KeyEvent?.Invoke(m_F6KeyValue);
    }

    private void OnF7Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F7KeyValue = context.ReadValueAsButton();
        m_F7KeyDown = m_F7KeyValue;
        m_F7KeyUp = !m_F7KeyValue;
        m_OnF7KeyEvent?.Invoke(m_F7KeyValue);
    }

    private void OnF8Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F8KeyValue = context.ReadValueAsButton();
        m_F8KeyDown = m_F8KeyValue;
        m_F8KeyUp = !m_F8KeyValue;
        m_OnF8KeyEvent?.Invoke(m_F8KeyValue);
    }

    private void OnF9Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F9KeyValue = context.ReadValueAsButton();
        m_F9KeyDown = m_F9KeyValue;
        m_F9KeyUp = !m_F9KeyValue;
        m_OnF9KeyEvent?.Invoke(m_F9KeyValue);
    }

    private void OnF10Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F10KeyValue = context.ReadValueAsButton();
        m_F10KeyDown = m_F10KeyValue;
        m_F10KeyUp = !m_F10KeyValue;
        m_OnF10KeyEvent?.Invoke(m_F10KeyValue);
    }

    private void OnF11Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F11KeyValue = context.ReadValueAsButton();
        m_F11KeyDown = m_F11KeyValue;
        m_F11KeyUp = !m_F11KeyValue;
        m_OnF11KeyEvent?.Invoke(m_F11KeyValue);
    }

    private void OnF12Key(InputAction.CallbackContext context)
    {
        if (!GetEnableGameInput())
            return;
        m_F12KeyValue = context.ReadValueAsButton();
        m_F12KeyDown = m_F12KeyValue;
        m_F12KeyUp = !m_F12KeyValue;
        m_OnF12KeyEvent?.Invoke(m_F12KeyValue);
    }
    void Update()
    {
        // Update mouse delta and wheel delta
        if (!GetEnableGameInput())
            return;
        m_MousePos = m_InputMousePos.ReadValue<Vector2>();
        m_MouseDelta = m_InputMouseDelta.ReadValue<Vector2>();
        m_JoystickDelta = m_InputJoystickDelta.ReadValue<Vector2>();
        //m_MouseWheelDelta = m_MouseWheel.ReadValue<float>();
        m_MoveDirection = m_MoveWASD.ReadValue<Vector2>();
        // Debug.Log("m_MousePos: " + m_MousePos + " / m_MouseDelta: " + m_MouseDelta );

        // Other update logic...

        //Gamepad default
        if (EventSystem.current.currentSelectedGameObject == null && m_GamepadObject != null)
        {
            // Optional: check gamepad input first if you want to restore only on stick input
            EventSystem.current.SetSelectedGameObject(m_GamepadObject);

        }


        if (m_IsVibrating)
        {
            m_Timer -= Time.deltaTime;
            if (m_Timer <= 0f)
            {
                StopVibration();
            }
        }

        // ===== 新增：推进 Hold 逻辑 =====
        foreach (KeyValuePair<CtrlButton, HoldTracker> kv in m_HoldMap)
        {
            HoldTracker tracker = kv.Value;
            if (tracker == null || tracker.m_Action == null)
                continue;

            if (tracker.m_IsPressed)
            {
                tracker.m_Elapsed += Time.deltaTime;
                // 持续回调
                if (tracker.m_OnHolding != null)
                {
                    tracker.m_OnHolding(tracker.m_Elapsed);
                }
                // 达到阈值：触发 OnHold（一次或每次）
                if (!tracker.m_HoldFired && tracker.m_Elapsed >= tracker.m_HoldThreshold)
                {
                    if (tracker.m_OnHold != null)
                    {
                        tracker.m_OnHold();
                    }
                    tracker.m_HoldFired = tracker.m_TriggerOnce; // 仅触发一次则标记
                }
            }
        }
    }
    void LateUpdate()
    {
        // Reset button down/up flags
        m_LeftMouseButtonDown = false;
        m_LeftMouseButtonUp = false;
        m_RightMouseButtonDown = false;
        m_RightMouseButtonUp = false;
        //m_MoveWKeyDown = false;
        //m_MoveWKeyUp = false;
        //m_MoveAKeyDown = false;
        //m_MoveAKeyUp = false;
        //m_MoveSKeyDown = false;
        //m_MoveSKeyUp = false;
        //m_MoveDKeyDown = false;
        //m_MoveDKeyUp = false;
        m_TabKeyDown = false;
        m_TabKeyUp = false;
        m_SpaceKeyDown = false;
        m_SpaceKeyUp = false;
        m_ShiftKeyDown = false;
        m_ShiftKeyUp = false;
        m_EKeyDown = false;
        m_EKeyUp = false;
        m_ReloadKeyDown = false;
        m_ReloadKeyUp = false;
        m_FKeyDown = false;
        m_FKeyUp = false;
        m_VKeyDown = false;
        m_VKeyUp = false;
        m_DebugKeyDown = false;
        m_DebugKeyUp = false;
        m_EnterKeyDown = false;
        m_EnterKeyUp = false;
        m_QKeyDown = false;
        m_QKeyUp = false;
        m_ZKeyDown = false;
        m_ZKeyUp = false;
        m_GKeyDown = false;
        m_GKeyUp = false;

        m_HKeyDown = false;
        m_HKeyUp = false;
        m_XKeyDown = false;
        m_XKeyUp = false;
        m_CKeyDown = false;
        m_CKeyUp = false;
        m_CancelKeyDown = false;
        m_CancelKeyUp = false;
        m_SubmitKeyDown = false;
        m_SubmitKeyUp = false;
        m_StartKeyDown = false;
        m_StartKeyUp = false;
        m_ESCKeyDown = false;
        m_ESCKeyUp = false;
        m_MiddleMouseButtonDown = false;
        m_MiddleMouseButtonUp = false;

        m_1KeyDown = false;
        m_1KeyUp = false;
        m_2KeyDown = false;
        m_2KeyUp = false;
        m_3KeyDown = false;
        m_3KeyUp = false;
        m_4KeyDown = false;
        m_4KeyUp = false;
        m_5KeyDown = false;
        m_5KeyUp = false;
        m_6KeyDown = false;
        m_6KeyUp = false;
        m_7KeyDown = false;
        m_7KeyUp = false;
        m_8KeyDown = false;
        m_8KeyUp = false;
        m_9KeyDown = false;
        m_9KeyUp = false;
        m_0KeyDown = false;
        m_0KeyUp = false;
        m_F1KeyDown = false;
        m_F1KeyUp = false;
        m_F2KeyDown = false;
        m_F2KeyUp = false;
        m_F3KeyDown = false;
        m_F3KeyUp = false;
        m_F4KeyDown = false;
        m_F4KeyUp = false;
        m_F5KeyDown = false;
        m_F5KeyUp = false;
        m_F6KeyDown = false;
        m_F6KeyUp = false;
        m_F7KeyDown = false;
        m_F7KeyUp = false;
        m_F8KeyDown = false;
        m_F8KeyUp = false;
        m_F9KeyDown = false;
        m_F9KeyUp = false;
        m_F10KeyDown = false;
        m_F10KeyUp = false;
        m_F11KeyDown = false;
        m_F11KeyUp = false;
        m_F12KeyDown = false;
        m_F12KeyUp = false;
    }

    public void EnableGameInput(bool v)
    {
        m_bEnableGameInput = v;
    }
    public bool GetEnableGameInput()
    {
        return m_bEnableGameInput;
    }

    public void SetGamepadDefaultObject(GameObject go)
    {
        m_GamepadObject = go;
    }
    public GameObject GetGamepadDefaultObject()
    {
        return m_GamepadObject;
    }

    public void Vibrate(float lowFreq = 0.5f, float highFreq = 0.5f, float duration = -1f)
    {
        if (!GameConstants.m_bEnableVibrate)
            return;
        if (Gamepad.current == null)
            return;

        Gamepad.current.SetMotorSpeeds(lowFreq, highFreq);
        m_IsVibrating = true;
        m_Timer = (duration > 0f) ? duration : vibrationDuration;
    }

    public void StopVibration()
    {
        if (Gamepad.current == null)
            return;

        Gamepad.current.SetMotorSpeeds(0f, 0f);
        m_IsVibrating = false;
    }

    // ===== 新增：Hold 回调入口 =====
    private void OnHoldStarted(InputAction.CallbackContext context)
    {
        // 找到哪个 tracker 对应该 action
        foreach (KeyValuePair<CtrlButton, HoldTracker> kv in m_HoldMap)
        {
            HoldTracker t = kv.Value;
            if (t != null && t.m_Action == context.action)
            {
                t.m_IsPressed = true;
                t.m_Elapsed = 0f;
                // 如果 triggerOnce，上一次的 Hold 结束后，允许下次再次触发
                if (t.m_TriggerOnce)
                {
                    t.m_HoldFired = false;
                }
                break;
            }
        }
    }

    private void OnHoldCanceled(InputAction.CallbackContext context)
    {
        foreach (KeyValuePair<CtrlButton, HoldTracker> kv in m_HoldMap)
        {
            HoldTracker t = kv.Value;
            if (t != null && t.m_Action == context.action)
            {
                bool reached = t.m_Elapsed >= t.m_HoldThreshold || t.m_HoldFired;
                t.m_IsPressed = false;
                t.m_Elapsed = 0f;

                // 未达到阈值则算取消
                if (!reached && t.m_OnCanceled != null)
                {
                    t.m_OnCanceled();
                }
                break;
            }
        }
    }

    // ===== 新增：对外配置某个 CtrlButton 的 Hold 行为 =====
    public void SetHold(
        CtrlButton button,
        float duration,
        Action onHold,
        Action<float> onHolding = null,
        Action onCancel = null,
        bool triggerOnce = true)
    {
        InputAction action;
        if (!m_ButtonToAction.TryGetValue(button, out action) || action == null)
        {
            Debug.LogWarning($"[GlobalInputManager] SetHold: 未找到 {button} 对应的 InputAction。请先在 InitInput 中建立映射。");
            return;
        }

        HoldTracker tracker;
        if (!m_HoldMap.TryGetValue(button, out tracker) || tracker == null)
        {
            tracker = new HoldTracker();
            m_HoldMap[button] = tracker;
        }

        tracker.m_Button = button;
        tracker.m_Action = action;
        tracker.m_HoldThreshold = (duration > 0f) ? duration : m_DefaultHoldThreshold;
        tracker.m_OnHold = onHold;
        tracker.m_OnHolding = onHolding;
        tracker.m_OnCanceled = onCancel;
        tracker.m_TriggerOnce = triggerOnce;
        tracker.m_IsPressed = false;
        tracker.m_HoldFired = false;
        tracker.m_Elapsed = 0f;

        if (m_bInit && m_bEnable && tracker.m_Action != null)
        {
            tracker.m_Action.started -= OnHoldStarted;
            tracker.m_Action.canceled -= OnHoldCanceled;
            tracker.m_Action.started += OnHoldStarted;
            tracker.m_Action.canceled += OnHoldCanceled;
        }
    }
}
