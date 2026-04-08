using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
public partial class GlobalDebugManager : MonoBehaviour
{
    [TextArea(3, 10)]
    public string m_StartupCommands;
    private Coroutine m_RunScriptRoutine;
    private Vector2 m_DebugInfoScroll = Vector2.zero;
    private GUIStyle m_DebugInfoTextStyle;
    private GUIStyle m_DebugInfoOutlineStyle;
    public static GlobalDebugManager Instance { get; private set; }

    private Dictionary<string, Action<string[]>> m_DebugCommands;
    private bool m_IsConsoleOpen = false;
    private string m_InputCommand = "";

    // 这个保留给“控制台输出显示”
    private List<string> m_CommandHistory = new List<string>();

    // 新增：真正的“输入历史”
    private List<string> m_InputHistory = new List<string>();
    private int m_InputHistoryIndex = 0;
    private string m_CurrentEditingCommand = "";

    private const int MAX_LOG_COUNT = 10;
    private const int MAX_INPUT_HISTORY_COUNT = 50;

    private const string INPUT_FIELD_NAME = "DebugInputField";
    private bool m_FocusInputFieldNextFrame = false;

    public List<string> m_Rewards;
    private float m_CurEnterCooldown = 0;
    private float m_EnterCooldown = 0.3f;

    public DataAssetTeam m_TeamData;

    private Dictionary<string, string> m_DebugInfo = new Dictionary<string, string>();
    private bool m_bShowInfo = true;
    private float m_DeltaTime = 0.0f;
    public GameObject m_UI;

    public List<LootSpawnRegion> m_LootSpawnRegions;
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeCommands();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeCommands()
    {
        m_DebugCommands = new Dictionary<string, Action<string[]>>
        {
            //{ "load_scene", LoadScene },
            //{ "set_health", SetPlayerHealth },
            //{ "set_speed", SetPlayerSpeed },
            //{ "give_item", GiveItem },
            { "debug_toggle", ToggleDebugMode },
            { "test_hint", TestHint },
            { "test_win", TestFinish },
            { "spawnbyname", SpawnByName },
            { "planchunk", PlanChunk },//planchunk 0
            { "planmissionchunk", PlanMissionChunk },//planmissionchunk 0
            { "clearchunk", ClearChunk },//mission_load 0
            { "load_plan", Load_Plan },//load_plan 0
            { "mission_list", Mission_List },
            { "mission_stop", Mission_Stop },
            { "mission_status", Mission_Status },
            { "mission_phase", Mission_Phase },
            { "mission_random_sub", Mission_RollSide },
            { "spawnwave", SpawnWave },
            { "showinfo", ShowInfo },
            { "debugui", ShowDebugUI },
            { "profileinfo", Profileinfo },
            { "progessui", GenericProgressUI},
            { "screendamage", ScreenDamage},//screendamage 2
            { "screenfade", ScreenFade},
            { "randomprofile", RandomProfile},
            { "saveprofile", SaveProfile},
            { "lootspawn", LootSpawn},
            { "testconv", TestConversation }, // test_conv 或 test_conv <ConversationId>
            { "mechdown", MechDown },
            { "trainmove", TrainMove }, // test_conv 或 test_conv <ConversationId>

            //Profile
            { "dump_profile", Dump_Profile },
            { "random_profile", Random_Profile },

            //Upgrade
            { "upg_help", Upg_Help },
            { "upg_trees", Upg_Trees },
            { "upg_systems", Upg_Systems },
            { "upg_status", Upg_Status },         // upg_status <SystemType>
            { "upg_can", Upg_Can },               // upg_can <SystemType> <NodeGuid>
            { "upg_apply", Upg_Apply },           // upg_apply <SystemType> <NodeGuid>
            { "upg_nodes", Upg_Nodes },           // upg_nodes <TreeGuid>
            { "upg_dump", Upg_Dump },             // upg_dump <SystemType>   (or) upg_dump_tree <TreeGuid> see below
            { "upg_reset", Upg_Reset },           // upg_reset <SystemType>
            { "upg_setlevel", Upg_SetLevel },           // upg_reset <SystemType>
            { "upg_unlock", Upg_Unlock },           // upg_reset <SystemType>

            //Package Mail Recipe
            { "send_mail", SendMail },
            { "claim_mail", ClaimMail },
            { "add_loot", AddLootToPackage },
            { "dump_pack", Dump_Package},
            { "unlock_shopoffer", UnlockShopOffer},

            // Task
            { "task_dump", Task_Dump },
            { "task_next_day", Task_NextDay },
            { "task_accept_contract", Task_AcceptContract },
            { "task_cancel_contract", Task_CancelContract },
            { "task_add_intel", Task_AddIntel },
            { "task_complete_main", Task_CompleteMain },      // [0/1] 走 ResolveMainlineRaidResult，且推进 Day
            { "task_complete_offer", Task_CompleteOffer },    // <offerId> [0/1] 合同/情报走 ResolveActiveOfferRaidResult；探索自动 TryConsumeExplore + ResolveExploreRaidResult
            { "task_consume_explore", Task_ConsumeExplore },  // <offerId> 仅“点击探索并扣费”，保存为 lastExplore
            { "task_resolve_explore", Task_ResolveExplore },  // [0/1] 结算 lastExplore（成功发奖/失败不发），且推进 Day

            //Shop
            { "shop_refresh", ShopRefresh },  // [0/1] 结算 lastExplore（成功发奖/失败不发），且推进 Day

            //System
            { "sys_show", Sys_Show },
            { "feedback", Feedback },
        };
    }
    private void Start() // ADD
    {
        if (!string.IsNullOrEmpty(m_StartupCommands))
        {
            if (m_RunScriptRoutine != null) StopCoroutine(m_RunScriptRoutine);
            m_RunScriptRoutine = StartCoroutine(RunScriptCoroutine(m_StartupCommands));
        }
    }
    private IEnumerator RunScriptCoroutine(string scriptText) // ADD
    {
        yield return null; // 等一帧，保证单例初始化

        List<string> lines = ParseScriptLines(scriptText);
        for (int i = 0; i < lines.Count; i++)
        {
            string line = lines[i];
            if (line.Length == 0) continue;
            ExecuteCommand(line);
            yield return null; // 至少让一帧过去
        }
        m_RunScriptRoutine = null;
    }
    //-----------------------------------
    // 文本解析：空行/注释/分号分割       // ADD
    //-----------------------------------
    private List<string> ParseScriptLines(string text) // ADD
    {
        List<string> results = new List<string>();
        if (string.IsNullOrEmpty(text)) return results;

        string[] rawLines = text.Split('\n');
        for (int i = 0; i < rawLines.Length; i++)
        {
            string raw = rawLines[i];
            if (raw == null) continue;

            string line = raw.Replace("\r", "").Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith("#")) continue;
            if (line.StartsWith("//")) continue;

            string[] parts = line.Split(';'); // 一行多命令
            for (int j = 0; j < parts.Length; j++)
            {
                string cmd = parts[j].Trim();
                if (cmd.Length == 0) continue;

                int commentIdx = cmd.IndexOf("//", StringComparison.Ordinal);
                if (commentIdx >= 0) cmd = cmd.Substring(0, commentIdx).Trim();
                if (cmd.Length > 0) results.Add(cmd);
            }
        }
        return results;
    }

    private void Update()
    {
        m_DeltaTime += (Time.deltaTime - m_DeltaTime) * 0.1f;
        float fps = 1.0f / m_DeltaTime;
        SetInfo("FPS", ((int)fps).ToString());
        // Calculate the FPS value

        if (GlobalInputManager.Instance && GlobalInputManager.Instance.m_DebugKeyDown) // `~` key to toggle console
        {
            m_IsConsoleOpen = !m_IsConsoleOpen;
            if (m_IsConsoleOpen)
            {
                GameMain.Instance.RequestLockCursor(false, GameMain.LockLevel.Console);
                GlobalInputManager.Instance.EnableGameInput(false);

                m_FocusInputFieldNextFrame = true; // Request focus in next OnGUI frame
            }
            else
            {
                m_InputCommand = "";
                GameMain.Instance.RequestLockCursor(true, GameMain.LockLevel.Console);
                GlobalInputManager.Instance.EnableGameInput(true);
            }
        }
    }
    private void OnGUI()
    {
        if (m_bShowInfo)
        {
            EnsureDebugInfoStyles();

            StringBuilder sb = new StringBuilder(512);
            foreach (KeyValuePair<string, string> kvp in m_DebugInfo)
            {
                if (string.IsNullOrEmpty(kvp.Value))
                {
                    sb.AppendLine(kvp.Key);
                }
                else
                {
                    sb.Append(kvp.Key);
                    sb.Append(": ");
                    sb.AppendLine(kvp.Value);
                }
            }

            string infoText = sb.ToString();

            float panelMargin = 6.0f;
            float panelY = 6.0f;
            float panelPadding = 8.0f;

            // 更窄
            float panelWidth = Mathf.Clamp(Screen.width * 0.24f, 260.0f, 420.0f);

            // 右上角
            float panelX = Screen.width - panelWidth - panelMargin;

            float contentWidth = panelWidth - panelPadding * 2.0f;
            GUIContent content = new GUIContent(infoText);

            float contentHeight = Mathf.Max(
                m_DebugInfoTextStyle.lineHeight,
                m_DebugInfoTextStyle.CalcHeight(content, contentWidth));

            // 不使用滚动条
            float panelHeight = contentHeight + panelPadding * 2.0f;

            // 避免过高
            panelHeight = Mathf.Min(panelHeight, Screen.height - 12.0f);

            Rect infoBgRect = new Rect(panelX, panelY, panelWidth, panelHeight);
            //DrawSolidRect(infoBgRect, new Color(0f, 0f, 0f, 0.55f));

            Rect textRect = new Rect(
                panelX + panelPadding,
                panelY + panelPadding,
                contentWidth,
                panelHeight - panelPadding * 2.0f);

            DrawOutlinedLabel(
                textRect,
                infoText,
                m_DebugInfoTextStyle,
                Color.white,
                Color.black);
        }

        if (!m_IsConsoleOpen) return;

        Event e = Event.current;

        if (e.type == EventType.KeyDown && e.character == '`')
        {
            e.Use();
            return;
        }

        Rect consoleRect = new Rect(10, 10, 600, 300);
        DrawSolidRect(consoleRect, new Color(0f, 0f, 0f, 0.75f));
        GUI.Box(consoleRect, "Debug Console");

        bool isInputFocused = GUI.GetNameOfFocusedControl() == INPUT_FIELD_NAME;

        if (isInputFocused && e.type == EventType.KeyDown)
        {
            if (e.keyCode == KeyCode.UpArrow)
            {
                RecallPreviousCommand();
                e.Use();
            }
            else if (e.keyCode == KeyCode.DownArrow)
            {
                RecallNextCommand();
                e.Use();
            }
        }

        GUI.SetNextControlName(INPUT_FIELD_NAME);
        m_InputCommand = GUI.TextField(new Rect(20, 40, 580, 30), m_InputCommand);

        if (m_FocusInputFieldNextFrame)
        {
            GUI.FocusControl(INPUT_FIELD_NAME);
            m_FocusInputFieldNextFrame = false;
        }

        m_CurEnterCooldown += Time.deltaTime;
        if (GUI.Button(new Rect(20, 80, 100, 30), "Execute") || GlobalInputManager.Instance.m_EnterKeyValue)
        {
            if (m_CurEnterCooldown > m_EnterCooldown)
            {
                m_CurEnterCooldown = 0;
                ExecuteCommand(m_InputCommand);
                m_InputCommand = "";
                GUI.FocusControl(INPUT_FIELD_NAME);
            }
        }

        Rect historyBgRect = new Rect(16, 116, 588, 170);
        DrawSolidRect(historyBgRect, new Color(0f, 0f, 0f, 0.35f));

        for (int i = 0; i < m_CommandHistory.Count; i++)
        {
            DrawOutlinedLabel(
                new Rect(20, 120 + (i * 20), 580, 30),
                m_CommandHistory[i],
                Color.white,
                Color.black);
        }
    }
    private void PushInputHistory(string commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
            return;

        string trimmed = commandLine.Trim();

        if (m_InputHistory.Count > 0)
        {
            string last = m_InputHistory[m_InputHistory.Count - 1];
            if (string.Equals(last, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                m_InputHistoryIndex = m_InputHistory.Count;
                m_CurrentEditingCommand = "";
                return;
            }
        }

        m_InputHistory.Add(trimmed);

        if (m_InputHistory.Count > MAX_INPUT_HISTORY_COUNT)
        {
            m_InputHistory.RemoveAt(0);
        }

        m_InputHistoryIndex = m_InputHistory.Count;
        m_CurrentEditingCommand = "";
    }

    private void RecallPreviousCommand()
    {
        if (m_InputHistory.Count == 0)
            return;

        if (m_InputHistoryIndex >= m_InputHistory.Count)
        {
            m_CurrentEditingCommand = m_InputCommand;
        }

        m_InputHistoryIndex = Mathf.Max(0, m_InputHistoryIndex - 1);
        m_InputCommand = m_InputHistory[m_InputHistoryIndex];
    }

    private void RecallNextCommand()
    {
        if (m_InputHistory.Count == 0)
            return;

        m_InputHistoryIndex = Mathf.Min(m_InputHistory.Count, m_InputHistoryIndex + 1);

        if (m_InputHistoryIndex >= m_InputHistory.Count)
        {
            m_InputCommand = m_CurrentEditingCommand;
        }
        else
        {
            m_InputCommand = m_InputHistory[m_InputHistoryIndex];
        }
    }
    private string StripRichTextTags(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return Regex.Replace(text, "<.*?>", string.Empty);
    }
    private void DrawOutlinedLabel(Rect rect, string text, GUIStyle style, Color textColor, Color outlineColor)
    {
        Color oldColor = GUI.color;

        string outlineText = StripRichTextTags(text);

        GUIStyle outlineStyle = new GUIStyle(style);
        outlineStyle.richText = false;

        GUI.color = outlineColor;
        GUI.Label(new Rect(rect.x - 1, rect.y, rect.width, rect.height), outlineText, outlineStyle);
        GUI.Label(new Rect(rect.x + 1, rect.y, rect.width, rect.height), outlineText, outlineStyle);
        GUI.Label(new Rect(rect.x, rect.y - 1, rect.width, rect.height), outlineText, outlineStyle);
        GUI.Label(new Rect(rect.x, rect.y + 1, rect.width, rect.height), outlineText, outlineStyle);

        GUI.color = textColor;
        GUI.Label(rect, text, style);

        GUI.color = oldColor;
    }

    private void DrawOutlinedLabel(Rect rect, string text, Color textColor, Color outlineColor)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.richText = false;
        style.fontSize = 15;
        style.alignment = TextAnchor.UpperLeft;
        style.wordWrap = false;

        DrawOutlinedLabel(rect, text, style, textColor, outlineColor);
    }

    private void ExecuteCommand(string commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
            return;

        string trimmed = commandLine.Trim();
        PushInputHistory(trimmed);

        string[] splitCommand = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (splitCommand.Length == 0) return;

        string command = splitCommand[0].ToLower();
        string[] parameters = splitCommand.Length > 1 ? splitCommand[1..] : Array.Empty<string>();

        if (m_DebugCommands.ContainsKey(command))
        {
            m_DebugCommands[command].Invoke(parameters);
            m_CommandHistory.Insert(0, "Executed: " + trimmed);
        }
        else
        {
            m_CommandHistory.Insert(0, "Unknown command: " + command);
        }

        if (m_CommandHistory.Count > MAX_LOG_COUNT)
        {
            m_CommandHistory.RemoveAt(m_CommandHistory.Count - 1);
        }

        m_InputHistoryIndex = m_InputHistory.Count;
    }
    private void ShowInfo(string[] args)
    {
        if (args.Length > 0 && int.TryParse(args[0], out int bShow))
        {
            if (bShow == 1)
            {
                m_bShowInfo = true;
            }
            else
            {
                m_bShowInfo = false;
            }
        }
        else
        {
            m_bShowInfo = false;
        }
    }
    private void GenericProgressUI(string[] args)
    {
        GenericProgressUI ui = m_UI.GetComponent<GenericProgressUI>();
        int r = UnityEngine.Random.Range(0, 3);
        if (r == 0)
        {
            ui.SetValue(0.0f, 10.0f, false, true);
        }
        else if (r == 1)
        {
            ui.SetValue(5.0f, 10.0f, false, true);
        }
        else if (r == 2)
        {
            ui.SetValue(10.0f, 10.0f, false, true);
        }
    }
    private void ScreenDamage(string[] args)
    {
        ScreenDamagePanel ui = m_UI.GetComponent<ScreenDamagePanel>();
        if (args.Length > 0 && int.TryParse(args[0], out int bShow))
        {
            if (bShow == 1)
                ui.PlayHitAngle(UnityEngine.Random.Range(0, 360.0f));
            if (bShow == 2)
                ui.PlayHpDecrease();
            if (bShow == 3)
                ui.PlayHpIncrease();
            if (bShow == 4)
                ui.PlayShieldBreak();

        }
    }
    private void ScreenFade(string[] args)
    {
        if (args.Length > 0 && int.TryParse(args[0], out int bShow))
        {
            if(bShow == 0)
            {
                LevelUIManager.Instance.m_CommonUI.m_ScreenFaderPanel.FadeToBlack(3.0f, () => { Debug.Log("Complete"); });
            }
            else if (bShow == 1)
            {
                LevelUIManager.Instance.m_CommonUI.m_ScreenFaderPanel.FadeFromBlack(3.0f, () => { Debug.Log("Complete"); });
            }
            else if (bShow == 2)
            {
                LevelUIManager.Instance.m_CommonUI.m_ScreenFaderPanel.FadeThroughBlack(3.0f, 3.0f, 3.0f, () => { Debug.Log("black"); }, () => { Debug.Log("Complete"); } );
            }
        }
    }
    
    private void RandomProfile(string[] args)
    {
        PlayerProfileRuntime ppr = GlobalProfileManager.Instance.ActiveProfile;
        ppr.m_ExperiencePoints = UnityEngine.Random.Range(0, 10000);
        ppr.m_TotalPlayTimeSeconds = UnityEngine.Random.Range(0, 10000);
        ppr.m_Credits = UnityEngine.Random.Range(0, 10000);
        ppr.m_RareCredits = UnityEngine.Random.Range(0, 10000);
        ppr.m_StoryChapter = UnityEngine.Random.Range(0, 10000);
        int s = UnityEngine.Random.Range(0, 2);
        ppr.m_TutorialCompleted = UnityEngine.Random.Range(0, 2) == 1 ? true : false;
        ppr.m_FirstTimeSetupCompleted = UnityEngine.Random.Range(0, 2) == 1 ? true : false;
    }
    private void SaveProfile(string[] args)
    {
        GlobalProfileManager.Instance.SaveActiveProfile();
    }
    private void LootSpawn(string[] args)
    {
        LevelCombatLevelManager.Instance.m_LevelCombatLootSpawner.SetRaidSeed(Utility.GenerateSeedFromGuid());
        LevelCombatLevelManager.Instance.m_LevelCombatLootSpawner.SpawnAllRegions(m_LootSpawnRegions, null);
    }



    private void Profileinfo(string[] args)
    {
        PlayerProfileRuntime ppr = GlobalProfileManager.Instance.ActiveProfile;
        Debug.Log(ppr.m_Backpack.PrintDebugInfo());
    }


    private void ShowDebugUI(string[] args)
    {
        if (args.Length > 0 && int.TryParse(args[0], out int bShow))
        {
            if (bShow == 1)
            {
                GameConstants.Instance.m_UnitDebugUI = true;
            }
            else
            {
                GameConstants.Instance.m_UnitDebugUI = false;
            }
        }
        else
        {
            GameConstants.Instance.m_UnitDebugUI = false;
        }
    }
    //-----------------------------------
    // 外部调用接口：更新调试信息
    //-----------------------------------
    public void SetInfo(string key, string value)
    {
        m_DebugInfo[key] = value;
    }

    private void ToggleDebugMode(string[] args)
    {
        GameConstants.Instance.m_Debug = !GameConstants.Instance.m_Debug;
        Debug.Log($"Debug Mode: {GameConstants.Instance.m_Debug}");
    }
    private void TestHint(string[] args)
    {
        if (args[0] == "weakside")
            LevelUIManager.Instance.m_CommonUI.m_SideToastPanel.Show("Help", "Press [<color=#FF0000>LMB</color>] to fire", ToastPanel.HintType.Info, 4.0f);
        else if (args[0] == "weaktop")
            LevelUIManager.Instance.m_CommonUI.m_TopToastPanel.ShowTrainState("Train_Cruise", "Train_Cruise_Text", GameConstants.Instance.m_IndicatorMoveBlueColor, 4.0f);
        else if (args[0] == "strong")
            LevelUIManager.Instance.m_CommonUI.m_ModalPromptPanel.ShowHint("Help", true, () => { });
    }
    private void TestFinish(string[] args)
    {
        if (bool.TryParse(args[0], out bool bWin))
        {
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestFinishPhase(bWin, 0.5f, 0.5f);

        }
    }
    private void SpawnByName(string[] args)
    {
        string spawnerName = args[0];
        GameObject obj = GameObject.Find(spawnerName);
        TeamSpawner ts = obj.GetComponent<TeamSpawner>();
        ts.Spawn(m_TeamData, null, (aiTeam) =>
        {
            TeamLongTermTaskBase.CreateTeamLongTermTaskParam task = null;
            if (aiTeam != null)
            {
                UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
                if (player)
                {
                    task = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(
                        player.transform.position, ts.transform.forward, 50.0f);
                    if (task != null)
                        aiTeam.ImmeidiateAssignTeamTask(TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(task));
                }
            }
        });
    }
   
    private void TestConversation(string[] args)
    {
        if (LevelConversationManager.Instance == null)
        {
            Debug.LogWarning("[Debug] LevelConversationManager.Instance == null，无法播放对话。");
            return;
        }

        // 1) 优先：传入参数时按 ID 播放数据库中的对话资产
        if (args != null && args.Length > 0 && !string.IsNullOrEmpty(args[0]))
        {
            string id = args[0];
            DataAssetConversation asset = GlobalStaticDataManager.Instance.m_GlobalConversationDatabase.GetByGuid(id);
            if (asset == null)
            {
                Debug.LogWarning("[Debug] 未找到对话资产，ID=" + id);
                return;
            }

            LevelConversationManager.Instance.StartConversation(asset);
            Debug.Log("[Debug] Play ConversationAsset: " + id);
            return;
        }
    }
    private void MechDown(string[] args)
    {
        LevelUnitManager.Instance.GetWanderMech().GetBasicSystem().Dead(true, false);
    }
    private void TrainMove(string[] args)
    {
        if (args != null && args.Length > 0 && !string.IsNullOrEmpty(args[0]))
        {
            string action = args[0].ToLower();
            if (action == "true")
            {
                LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem().SetTrainCommandRunning(true);
                Debug.Log("[Debug] Train Go");
            }
            else if (action == "false")
            {
                LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem().SetTrainCommandRunning(false);
                Debug.Log("[Debug] Train Stop");
            }
        }
    }


    private void Random_Profile(string[] args)
    {
        GlobalProfileManager pm = GlobalProfileManager.Instance;
        PlayerProfileRuntime p = pm.ActiveProfile;
        p.m_Credits = UnityEngine.Random.Range(5000, 10000);
        p.m_RareCredits = UnityEngine.Random.Range(5000, 10000);
    }
    //-----------------------------------
    // dump_profile
    // - 只打印“货币 + 关卡信息”为主
    // - 其余只输出 count，避免刷屏
    //-----------------------------------
    private void Dump_Profile(string[] args)
    {
        GlobalProfileManager pm = GlobalProfileManager.Instance;
        if (pm == null)
        {
            Debug.LogWarning("[Debug][Profile] GlobalProfileManager.Instance == null");
            return;
        }

        PlayerProfileRuntime p = pm.ActiveProfile;
        if (p == null)
        {
            Debug.LogWarning("[Debug][Profile] ActiveProfile == null");
            return;
        }

        StringBuilder sb = new StringBuilder(512);

        sb.AppendLine("======== [Debug][Profile] DUMP ========");
        sb.AppendLine("[Identity]");
        sb.Append("Name: ").AppendLine(string.IsNullOrEmpty(p.m_ProfileName) ? "<null>" : p.m_ProfileName);
        sb.Append("XP: ").Append(p.m_ExperiencePoints).Append(" | PlayTime: ").AppendLine(FormatSeconds(p.m_TotalPlayTimeSeconds));

        sb.AppendLine();
        sb.AppendLine("[Currency]");
        sb.Append("Credits: ").Append(p.m_Credits).Append(" | RareCredits: ").AppendLine(p.m_RareCredits.ToString());

        sb.AppendLine();
        sb.AppendLine("[Progress]");
        sb.Append("StoryChapter: ").AppendLine(p.m_StoryChapter.ToString());
        sb.Append("TutorialCompleted: ").Append(p.m_TutorialCompleted)
          .Append(" | FirstTimeSetupCompleted: ").AppendLine(p.m_FirstTimeSetupCompleted.ToString());

        sb.AppendLine();
        sb.AppendLine("[Raid]");
        sb.Append("OnGoingRaid: ").AppendLine(p.m_OnGoingRaid.ToString());
        sb.Append("LastRaidMap: ").AppendLine(string.IsNullOrEmpty(p.m_LastRaidMap) ? "<null>" : p.m_LastRaidMap);

        // DateTime 打印：如果是默认值就别输出奇怪的日期
        if (p.m_LastRaidTime == DateTime.MinValue)
        {
            sb.AppendLine("LastRaidTime: <none>");
        }
        else
        {
            // 统一输出 ISO-ish，便于看日志；你现在也在存档里用 ticks（long）存。
            sb.Append("LastRaidTime: ").AppendLine(p.m_LastRaidTime.ToString("yyyy-MM-dd HH:mm:ss"));
        }
        sb.Append("LastRaidExtracted: ").AppendLine(p.m_LastRaidExtracted.ToString());

        // —— 以下全部是“摘要”，避免刷屏 ——
        sb.AppendLine();
        sb.AppendLine("[Summary]");

        // 升级进度：只输出每个系统点亮节点数量
        SystemUpgradeProgressState prog = p.m_SystemUpgradeProgressState;
        if (prog == null || prog.m_Entries == null || prog.m_Entries.Count == 0)
        {
            sb.AppendLine("Upgrades: <none>");
        }
        else
        {
            sb.Append("Upgrades(SystemCount): ").AppendLine(prog.m_Entries.Count.ToString());
            for (int i = 0; i < prog.m_Entries.Count; i++)
            {
                SystemUpgradeProgressEntry e = prog.m_Entries[i];
                if (e == null || e.m_Progress == null || e.m_Progress.m_AppliedNodeGuids == null)
                    continue;

                int nodeCount = e.m_Progress.m_AppliedNodeGuids.Count;
                sb.Append(" - ").Append(e.m_SystemType.ToString()).Append(": ")
                  .Append(nodeCount).AppendLine(" nodes");
            }
        }
        sb.AppendLine();
        sb.AppendLine("[Inventories]");
        AppendInventoryItemCount(sb, "Backpack", p.m_Backpack);
        AppendInventoryItemCount(sb, "SecureBackpack", p.m_SecureBackpack);
        AppendInventoryItemCount(sb, "Storage", p.m_Storage);
        AppendInventoryItemCount(sb, "Mech", p.m_Mech);
        AppendInventoryItemCount(sb, "Train", p.m_Train);
        AppendInventoryItemCount(sb, "Turrets", p.m_Turrets);

        sb.AppendLine();
        sb.AppendLine("[unit unlock]");

        bool first = true;
        List<UpgradeEffectUnitUnlock.UnitUnlockRecord> list = p.GetUnitUnlocks();
        for (int i = 0; i < list.Count; ++i)
        {
            UpgradeEffectUnitUnlock.UnitUnlockRecord r = list[i];

            if (!first) sb.Append(", ");
            first = false;

            sb.Append(r.m_UnitType.ToString());
        }

        if (first) sb.Append("<none>"); // 一个都没输出
        sb.AppendLine();
        sb.AppendLine("=======================================");
        Debug.Log(sb.ToString());
    }
    private static void AppendInventoryItemCount(StringBuilder sb, string label, InventoryDataInstance inv)
    {
        if (sb == null) return;

        if (inv == null)
        {
            sb.Append(label).Append(": <null>").AppendLine();
            return;
        }

        DataAssetInventory invStatic = inv.GetStaticData();
        if (invStatic == null)
        {
            sb.Append(label).Append(": <no-static>").AppendLine();
            return;
        }

        int slotCount = inv.GetSlotCount(); // 注意：你的 GetSlotCount 依赖 static 不为 null
        int usedSlots = 0;
        int totalItems = 0;

        float totalWeight = 0f;
        float weightLimit = inv.GetWeightLimit();

        for (int i = 0; i < slotCount; i++)
        {
            LootDataInstance item = inv.GetItemAt(i);
            if (item == null) continue;

            usedSlots++;

            int c = item.GetCount();
            if (c > 0) totalItems += c;

            DataAssetLoot st = item.GetStaticData();
            if (st != null && c > 0)
            {
                totalWeight += st.GetLootWeight() * c;
            }
        }

        int emptySlots = slotCount - usedSlots;

        sb.Append(label).Append(": ");
        sb.Append("Stacks=").Append(usedSlots).Append('/').Append(slotCount);
        sb.Append(" | Items=").Append(totalItems);
        sb.Append(" | Empty=").Append(emptySlots);

        // 如果你不想打印重量，把下面两行删掉即可
        sb.Append(" | Weight=").Append(totalWeight.ToString("0.##"))
          .Append('/').Append(weightLimit.ToString("0.##"));

        sb.AppendLine();
    }
    private static string FormatSeconds(int totalSeconds)
    {
        if (totalSeconds <= 0) return "0s";
        int hours = totalSeconds / 3600;
        int minutes = (totalSeconds % 3600) / 60;
        int seconds = totalSeconds % 60;

        if (hours > 0) return hours + "h " + minutes + "m " + seconds + "s";
        if (minutes > 0) return minutes + "m " + seconds + "s";
        return seconds + "s";
    }
    private void Feedback(string[] args)
    {
        if (args.Length > 0)
        {
            if (args[0] == "hit")
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushHit(null, 20);
            else if (args[0] == "kill")
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushKill(null, 20);
            else if (args[0] == "credits")
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushCredits(20);
            else if (args[0] == "rarecredits")
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushRareCredits(40);
            else if (args[0] == "item")
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushItem();
            else if (args[0] == "coverage")
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushCoverage(null, 30);
            else if (args[0] == "shield")
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushHitShield(null, 40);
        }
        else
        {
            int s = UnityEngine.Random.Range(0, 7);
            if (s == 0)
            {
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushHit(null, 20);
            }
            else if (s == 1)
            {
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushKill(null, 20);
            }
            else if(s == 2)
            {
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushCredits(20);
            }
            else if (s == 3)
            {
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushRareCredits(40);
            }
            else if (s == 4)
            {
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushItem();
            }
            else if (s == 5)
            {
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushCoverage(null, 30);
            }
            else if (s == 6)
            {
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushHitShield(null, 40);
            }
        }
    }
    //-----------------------------------
    // 画纯色矩形（可带透明）
    //-----------------------------------
    private void DrawSolidRect(Rect rect, Color color)
    {
        Color oldColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = oldColor;
    }
    private void EnsureDebugInfoStyles()
    {
        if (m_DebugInfoTextStyle == null)
        {
            m_DebugInfoTextStyle = new GUIStyle(GUI.skin.label);
            m_DebugInfoTextStyle.richText = true;
            m_DebugInfoTextStyle.fontSize = 12;   // 原来是 15
            m_DebugInfoTextStyle.alignment = TextAnchor.UpperLeft;
            m_DebugInfoTextStyle.wordWrap = true;
            m_DebugInfoTextStyle.clipping = TextClipping.Clip;
            m_DebugInfoTextStyle.padding = new RectOffset(0, 0, 0, 0);
            m_DebugInfoTextStyle.margin = new RectOffset(0, 0, 0, 0);
        }

        if (m_DebugInfoOutlineStyle == null)
        {
            m_DebugInfoOutlineStyle = new GUIStyle(m_DebugInfoTextStyle);
        }
    }
    static public string Rich(string text, string colorHex)
    {
        return "<color=" + colorHex + ">" + text + "</color>";
    }

    static public string Good(string text)
    {
        return Rich(text, "#7CFC88");
    }

    static public string Warn(string text)
    {
        return Rich(text, "#FFD166");
    }

    static public string Bad(string text)
    {
        return Rich(text, "#FF6B6B");
    }

    static public string Info(string text)
    {
        return Rich(text, "#7FDBFF");
    }

    static public string Dim(string text)
    {
        return Rich(text, "#9AA3AD");
    }

    static public string Header(string title)
    {
        return "<color=#8FA3B8>── " + title + " ──</color>";
    }

    static public string FormatPhaseText(string phaseText)
    {
        switch (phaseText)
        {
            case "BuildUp":
                return Warn("BuildUp");

            case "Sustain":
                return Bad("Sustain");

            case "Relax":
                return Good("Relax");

            default:
                return Info(phaseText);
        }
    }

    static public string FormatPressureText(float pressure)
    {
        string text = pressure.ToString("F1");

        if (pressure >= 80.0f)
        {
            return Bad(text);
        }

        if (pressure >= 50.0f)
        {
            return Warn(text);
        }

        if (pressure >= 20.0f)
        {
            return Info(text);
        }

        return Good(text);
    }

    static public string FormatDamageText(float value)
    {
        string text = value.ToString("F1");

        if (value >= 25.0f)
        {
            return Bad(text);
        }

        if (value >= 10.0f)
        {
            return Warn(text);
        }

        if (value > 0.0f)
        {
            return Info(text);
        }

        return Dim("0.0");
    }

    static public string FormatCountText(int value, int warnAt, int dangerAt)
    {
        string text = value.ToString();

        if (value >= dangerAt)
        {
            return Bad(text);
        }

        if (value >= warnAt)
        {
            return Warn(text);
        }

        if (value <= 0)
        {
            return Dim(text);
        }

        return Good(text);
    }

    static public string FormatTimerText(float seconds)
    {
        string text = seconds.ToString("F1") + "s";

        if (seconds <= 1.0f)
        {
            return Bad(text);
        }

        if (seconds <= 4.0f)
        {
            return Warn(text);
        }

        return Dim(text);
    }

    static public string FormatThreatLine(int teamCount, int enemyCount, int warnEnemy, int dangerEnemy)
    {
        return "队伍 " + FormatCountText(teamCount, 2, 3)
            + "  |  单位 " + FormatCountText(enemyCount, warnEnemy, dangerEnemy);
    }

    static public string FormatCombatHotText(LevelSpawnPerception perception)
    {
        if (!perception.IsCombatHot())
        {
            return Good("CALM");
        }
    
        return Bad("HOT");
    }

    static public string FormatForcedCalmText(LevelSpawnDirectorPacing pacing)
    {
        if (!pacing.IsForcedCalmActive())
        {
            return Dim("OFF");
        }

        if (pacing.IsInForcedCalmGrace())
        {
            return Info("Grace " + pacing.GetForcedCalmGraceRemain().ToString("F1") + "s");
        }

        if (pacing.IsInForcedCalmExpire())
        {
            return Warn("Expire " + pacing.GetForcedCalmExpireRemain().ToString("F1") + "s");
        }

        return Good("Active");
    }
}
