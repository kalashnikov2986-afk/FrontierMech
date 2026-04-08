using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;                       // Scene

//----------------------------------------------
// 程序化关卡拼接管理器：
// - 负责 Chunk 的动态加载、拼接与卸载
// - 不做旋转，只允许平移
// - 对外提供按 Key/Label 实例化、按实例拼接、清理等功能
//----------------------------------------------
public class LevelChunkManager : MonoBehaviour
{
    public static LevelChunkManager Instance { get; private set; }

    [Header("Parent for spawned chunks (optional)")]
    [SerializeField]
    private Transform m_ChunksRoot;
    [SerializeField]
    private GameObject m_MainLight;

    // 当前激活的 Chunk 列表（按加载顺序保存）
    private readonly List<MapChunk> m_Active = new List<MapChunk>();

    private MissionChunkPlanner m_MissionChunkPlanner;

    [SerializeField]
    private MapChunk m_InitialChunk;
    private MapChunk m_CurChunk;
    private Scene m_MainScene;
    //private GameObject m_LightMain;

    private GameObject m_PreEnterObj;

    [SerializeField]
    private TheVisualEngine.TVEManager m_TVEManager;

    //-----------------------------------
    // 静态映射：ObjectiveType -> Finisher Prefab Key
    //-----------------------------------
    private static readonly Dictionary<ObjectiveType, string> s_MainFinisherKeys =
        new Dictionary<ObjectiveType, string>
    {
        { ObjectiveType.Activate, "MainObjectiveFinisherActivate" },
        { ObjectiveType.Reach, "MainObjectiveFinisherReach" },
        { ObjectiveType.Eliminate, "MainObjectiveFinisherEliminate" },
        { ObjectiveType.Search, "MainObjectiveFinisherSearch" },
        { ObjectiveType.Protect, "MainObjectiveFinisherProtect" },
        { ObjectiveType.Collect, "MainObjectiveFinisherCollect" },
        { ObjectiveType.Survive, "MainObjectiveFinisherSurvive" },
        { ObjectiveType.DestroyItem, "MainObjectiveFinisherDestroyItem" },
        { ObjectiveType.ProtectItem, "MainObjectiveFinisherProtectItem" },
        { ObjectiveType.TrainArrival, "MainObjectiveFinisherTrainArrival" },
    };

    private static readonly Dictionary<ObjectiveType, string> s_ProgFinisherKeys =
        new Dictionary<ObjectiveType, string>
    {
        { ObjectiveType.Activate, "ProgressObjectiveFinisherActivate" },
        { ObjectiveType.Reach, "ProgressObjectiveFinisherReach" },
        { ObjectiveType.Eliminate, "ProgressObjectiveFinisherEliminate" },
        { ObjectiveType.Search, "ProgressObjectiveFinisherSearch" },
        { ObjectiveType.Protect, "ProgressObjectiveFinisherProtect" },
        { ObjectiveType.Collect, "ProgressObjectiveFinisherCollect" },
        { ObjectiveType.DestroyItem, "ProgressObjectiveFinisherDestroyItem" },
        { ObjectiveType.ProtectItem, "ProgressObjectiveFinisherProtectItem" },
    };
    private static readonly Dictionary<ObjectiveType, string> s_SideFinisherKeys =
       new Dictionary<ObjectiveType, string>
   {
        { ObjectiveType.Activate, "SideObjectiveFinisherActivate" },
        { ObjectiveType.Reach, "SideObjectiveFinisherReach" },
        { ObjectiveType.Eliminate, "SideObjectiveFinisherEliminate" },
        { ObjectiveType.Search, "SideObjectiveFinisherSearch" },
        { ObjectiveType.Protect, "SideObjectiveFinisherProtect" },
        { ObjectiveType.Collect, "SideObjectiveFinisherCollect" },
        { ObjectiveType.DestroyItem, "SideObjectiveFinisherDestroyItem" },
        { ObjectiveType.ProtectItem, "SideObjectiveFinisherProtectItem" },
        { ObjectiveType.ResumeTrain, "SideObjectiveFinisherResumeTrain" },
   };

    public MapChunk GetCurChunk()
    {
        return m_CurChunk;
    }
    // 每个 MapChunk 对应的 Scene (用于卸载)
    private readonly Dictionary<MapChunk, Scene> m_ChunkScenes = new Dictionary<MapChunk, Scene>();

    //-----------------------------------
    // 小工具：把掩码拆成候选类型（仅保留映射表里支持的类型）
    //-----------------------------------
    private static void BuildCandidatesFromMask(
        ObjectiveType mask,
        Dictionary<ObjectiveType, string> table,
        List<ObjectiveType> outList)
    {
        outList.Clear();
        foreach (KeyValuePair<ObjectiveType, string> kvp in table)
        {
            ObjectiveType t = kvp.Key;
            if ((mask & t) != 0)
            {
                outList.Add(t);
            }
        }
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }

        if (m_ChunksRoot == null)
        {
            GameObject go = new GameObject("~ChunksRoot");
            go.transform.SetParent(transform, false);
            m_ChunksRoot = go.transform;
        }
    }

    private void Start()
    {
        if (m_InitialChunk != null)
        {
            if (m_InitialChunk.transform.parent != m_ChunksRoot)
            {
                m_InitialChunk.transform.SetParent(m_ChunksRoot, true);
            }

            m_Active.Clear();
            AddActiveChunk(m_InitialChunk);
        }
        m_MainScene = SceneManager.GetActiveScene();
        //m_MainLight = GameObject.Find("Directional Light");
        if(m_MainLight != null)
            m_MainLight.SetActive(false);
    }

    // --------------------------------------------
    // 内部工具：添加/移除 激活的 Chunk（同时注册/释放 Grid）
    // --------------------------------------------

    private void AddActiveChunk(MapChunk chunkInstance)
    {
        m_Active.Add(chunkInstance);
        LevelMapGridManager.Instance.AddMapGrid(chunkInstance);
    }

    private void RemoveActiveChunk(MapChunk chunkInstance)
    {
        m_Active.Remove(chunkInstance);
        LevelMapGridManager.Instance.RemoveMapGrid(chunkInstance);
    }

    //-----------------------------------
    // 在指定 Scene 内寻找第一个 MapChunk（含子节点）
    //-----------------------------------
    private MapChunk FindMapChunkInScene(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject root = roots[i];
            if (root == null)
            {
                continue;
            }
            MapChunk chunk = root.GetComponentInChildren<MapChunk>(true);
            if (chunk != null)
            {
                return chunk;
            }
        }
        return null;
    }

    // --------------------------------------
    // 按 Key 加载并拼接下一个 Chunk（SubScene 版）
    // --------------------------------------

    public IEnumerator CreateChunkByKey(
        MapChunk lastChunk,
        string keyOrAddress,
        int index,
        Action<MapChunk> onDone = null)
    {
        if (string.IsNullOrEmpty(keyOrAddress))
        {
            Debug.LogError("Invalid key/address.");
            yield break;
        }

        // 1) 加载 subScene（Additive）
        //AsyncOperationHandle<SceneInstance> handle =
        //    Addressables.LoadSceneAsync(keyOrAddress, LoadSceneMode.Additive, true);
        //yield return handle;
        //if (handle.Status != AsyncOperationStatus.Succeeded)
        //{
        //    Debug.LogError("LoadScene failed: " + keyOrAddress);
        //    yield break;
        //}
        //Scene loadedScene = handle.Result.Scene;
        string sceneName = Path.GetFileNameWithoutExtension(keyOrAddress);
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        op.allowSceneActivation = true;

        while (!op.isDone)
        {
            // progress: 0~0.9，切换那一下才会到 1
            float progress01 = Mathf.Clamp01(op.progress / 0.9f);
            //Debug.Log($"Loading {sceneName}: {progress01:P0}");
            yield return null;
        }
        yield return new WaitUntil(() =>
        {
            Scene s = SceneManager.GetSceneByName(sceneName);
            return s.IsValid() && s.isLoaded;
        });
        Scene loadedScene = SceneManager.GetSceneByName(sceneName);
        MapChunk nextMapChunk = FindMapChunkInScene(loadedScene);
        if (nextMapChunk == null)
        {
            Debug.LogError("MapChunk missing in loaded scene: " + sceneName);
            //AsyncOperationHandle<SceneInstance> unloadHandle = Addressables.UnloadSceneAsync(handle, true);
            //yield break;
            op = SceneManager.UnloadSceneAsync(loadedScene);
            while (!op.isDone)
                yield return null;
        }
        nextMapChunk.SetChunkIndex(index);
        if (nextMapChunk.m_ChunkStaticType == ChunkStaticType.Static)
        {
            m_CurChunk = nextMapChunk;
            //关闭主场景灯光
            if (m_MainLight != null)
                m_MainLight.SetActive(false);
            //设置激活场景
            SceneManager.SetActiveScene(loadedScene);
            m_TVEManager.gameObject.SetActive(true);
        }
        // 3) 按入口/出口对齐 MapChunk
        if (!ConnectNextChunkInstance(
                lastChunk,
                nextMapChunk))
        {
            op = SceneManager.UnloadSceneAsync(loadedScene);
            while (!op.isDone)
                yield return null;

            //AsyncOperationHandle<SceneInstance> unloadHandle = Addressables.UnloadSceneAsync(handle, true);
            //yield break;
        }

        // 4) 记录 handle，用于之后卸载
        if (!m_ChunkScenes.ContainsKey(nextMapChunk))
        {
            m_ChunkScenes.Add(nextMapChunk, loadedScene);
        }
        else
        {
            m_ChunkScenes[nextMapChunk] = loadedScene;
        }

        onDone?.Invoke(nextMapChunk);
    }

    // --------------------------------------
    // 创建下一个chunk时设置位置(connectionChunk)/AddActiveChunk/InitializeChunk
    // --------------------------------------
    public bool ConnectNextChunkInstance(
        MapChunk curInstance,
        MapChunk nextInstance)
    {
        MapChunk cur = curInstance;
        if (cur != null)
        {
            if (nextInstance == null) { return false; }
            ChunkSocket curExit = cur.GetExit();
            ChunkSocket nextEntrance = nextInstance.GetEntrance();
            // 地形不可旋转 → 方向必须一致
            if ((curExit.m_Direction == CardinalDir.East && nextEntrance.m_Direction != CardinalDir.West) ||
                (curExit.m_Direction == CardinalDir.West && nextEntrance.m_Direction != CardinalDir.East) ||
                (curExit.m_Direction == CardinalDir.North && nextEntrance.m_Direction != CardinalDir.South) ||
                (curExit.m_Direction == CardinalDir.South && nextEntrance.m_Direction != CardinalDir.North))
            {
                Debug.LogError(
                    string.Format(
                        "Direction mismatch: exit {0} vs entry {1}. Terrain cannot rotate. {2} / {3}",
                        curExit.m_Direction,
                        nextEntrance.m_Direction,
                        curInstance.gameObject.name,
                        nextInstance.gameObject.name));
                return false;
            }
            cur.m_NextChunk = nextInstance;
            nextInstance.m_PreviousChunk = cur;
            // 把 next 的入口对齐到当前出口（仅平移）
            if(nextInstance.m_ChunkStaticType == ChunkStaticType.Connection)
            {
                Vector3 offset = curExit.m_Point.position - nextEntrance.m_Point.position;
                nextInstance.transform.position += offset;
            }
        }
        nextInstance.InitializeChunk();
        AddActiveChunk(nextInstance);
        ChunkReadyForRuntime(nextInstance);
        return true;
    }
    // --------------------------------------
    // 创建下一个chunk时,移动当前块的位置(connectionChunk)
    // --------------------------------------
    public bool ConnectCurrentConnectionChunkInstance(MapChunk connectionChunk, MapChunk newStaticMainChunk, bool shiftRuntimeUnitsTogether = true)
    {
        if (connectionChunk == null || newStaticMainChunk == null)
            return false;

        if (connectionChunk.m_ChunkStaticType != ChunkStaticType.Connection)
            return false;
        // 连接块出口
        ChunkSocket connExit = connectionChunk.GetExit();
        // 新主块入口（主块在原点，入口点就是世界锚点）
        ChunkSocket mainEntry = newStaticMainChunk.GetEntrance();
        // 让 connection 的出口点对齐 main 的入口点
        Vector3 delta = mainEntry.m_Point.position - connExit.m_Point.position;
        // 更新 Grid/NavMesh（你当前 GridManager 是 Add/Remove 模式，这里用同样方式刷新）
        LevelMapGridManager.Instance.RemoveMapGrid(connectionChunk);
        connectionChunk.SetOffset(delta);
        LevelMapGridManager.Instance.AddMapGrid(connectionChunk);
        // 关键：玩家/列车/敌人等“动态物体”如果不挂在 connectionChunk 下面，
        // 你移动连接块会导致它们瞬移到块外 → 需要同样平移一遍，保持相对位置不变。
        if (shiftRuntimeUnitsTogether)
        {
            ShiftRuntimeUnits(delta);
        }
        return true;
    }
    private void ShiftRuntimeUnits(Vector3 delta)
    {
        // 你至少要保证：列车 + 机甲（以及玩家角色/AI/掉落等）在同一个“RuntimeRoot”下更好
        UnitCore train = LevelUnitManager.Instance != null ? LevelUnitManager.Instance.GetHoverTrain() : null;
        if (train != null)
            train.transform.position += delta;

        //UnitCore mech = LevelUnitManager.Instance != null ? LevelUnitManager.Instance.GetWanderMech() : null;
        //if (mech != null)
        //    mech.transform.position += delta;
    }

    public void RemoveChunk(MapChunk chunkToRemove)
    {
        InternalRemoveChunk(chunkToRemove);
    }

    public List<MapChunk> GetActiveChunks()
    {
        return m_Active;
    }

    public void PlanChunks(ChunkPlanerParam cpp)
    {
        m_MissionChunkPlanner = new MissionChunkPlanner(cpp);
        m_MissionChunkPlanner.PlanLevelPath();
        Debug.Assert(cpp.m_MissionRuntime != null);
        m_MissionChunkPlanner.PlanPointsForPath();
        cpp.m_MissionRuntime.SetupFromPlanPoints(m_MissionChunkPlanner);
        List<ChunkPlanerResultData> chunks = m_MissionChunkPlanner.GetGeneratedPathInfo();
        string logStr = string.Empty;
        for (int i = 0; i < chunks.Count; ++i)
        {
            int lastSlash = chunks[i].m_Chunk.m_ScenePath.LastIndexOf('/');
            string fileName = (lastSlash >= 0)
                ? chunks[i].m_Chunk.m_ScenePath.Substring(lastSlash + 1)
                : chunks[i].m_Chunk.m_ScenePath;
            logStr += fileName + " / ";
        }

        //Debug.Log(logStr);
        GameMain.Instance.StartCoroutine(
                CreateChunkCoroutine(chunks, 0, null, (MapChunk mapChunk) =>
        {
            if (mapChunk != null)
            {
                LevelCombatLevelManager.Instance.OnLevelChunkLoaded(mapChunk);
                OnInitialChunkReady(mapChunk);
            }
        }));
    }
    //PlanChunks创房第一块或者ChunkTrigger创建下一块调用
    public IEnumerator CreateChunkCoroutine(
        List<ChunkPlanerResultData> chunks,
        int index,
        MapChunk curChunk,
        Action<MapChunk> onComplete = null)
    {
        ChunkPlanerResultData chunkToCreate = chunks[index];

        MapChunk spawned = null;

        //创建地图块
        yield return CreateChunkByKey(
            curChunk,
            chunkToCreate.m_Chunk.m_ScenePath,
            index,
            (MapChunk mapChunk) =>
            {
                spawned = mapChunk;
            });
        if (spawned != null)
        {
            curChunk = spawned;
            //创建任务点
            CreateChunkMarkers(curChunk, chunkToCreate);
        }
        else
        {
            Debug.LogError("[LevelPathRunner] 本段生成失败，spawned == null");
            yield break;
        }
        if (onComplete != null)
        {
            onComplete(curChunk);
        }
    }

    //-----------------------------------
    // 你的函数：重构后的 CreateChunkMarkers
    //-----------------------------------
    private void CreateChunkMarkers(MapChunk curChunk, ChunkPlanerResultData chunkToCreate)
    {
        Transform parent = curChunk.GetMarkerParent();

        foreach (ChunkPointDataPlanResult kv in chunkToCreate.m_SelectedChunkPointData)
        {
            if (kv.m_ChunkPointData.m_PointKind == ChunkPointKind.MainObjective)
            {
                ObjectiveRuntime objectiveRuntime = kv.m_ObjectiveRuntime;
                if (objectiveRuntime != null)
                {
                    objectiveRuntime.SetOwnerChunk(curChunk);
                }
                //实例化Starter和Finisher
                for (int i = 0; i < curChunk.m_Markers.Count; ++i)
                {
                    if(curChunk.m_Markers[i].m_ChunkPointData.m_Id == kv.m_ChunkPointData.m_Id)
                    {
                        kv.m_Marker = curChunk.m_Markers[i];
                        break;
                    }
                }
                kv.m_Marker?.OnSelectHide();
                string finisherKey = s_MainFinisherKeys[kv.m_ObjectiveTypeSelected];
                string starterKey = "MainObjectiveStarterEventPass";
                string finisherTimeredKey = "MainObjectiveFinisherTimered";
                string finisherSurviveKey = "MainObjectiveFinisherSurvive";
                Vector3 starterPos = kv.m_ChunkPointData.m_Pos;
                Quaternion starterRot = kv.m_ChunkPointData.m_Rot;
                GameObject starterPrefab = PrefabManager.Instance.GetPrefab(PrefabGroup.MainObjectiveStarter, starterKey);
                GameObject starterObj = GameObject.Instantiate<GameObject>( starterPrefab, starterPos, starterRot, parent);
                ObjectiveStarterBase starter = starterObj.GetComponentInChildren<ObjectiveStarterBase>();
                starter.SetObjectiveRuntime(objectiveRuntime, curChunk);
                starter.m_Text.text = "[Main]" + GetChunkNameFromKey(kv.m_ObjectiveTypeSelected.ToString());
                objectiveRuntime.SetupStarter(starter);
                List<ObjectiveFinisherBase> finishers = new List<ObjectiveFinisherBase>();
                Vector3 finisherPos = kv.m_ChunkPointData.m_LinkPoses[kv.m_ChunkPointLinkSelected];
                Quaternion finisherRot = kv.m_ChunkPointData.m_LinkRots[kv.m_ChunkPointLinkSelected];
                GameObject finisherPrefab = PrefabManager.Instance.GetPrefab( PrefabGroup.MainObjectiveFinisher, finisherKey);
                GameObject finisherObj = GameObject.Instantiate<GameObject>( finisherPrefab, finisherPos, finisherRot, parent);
                ObjectiveFinisherBase finisher = finisherObj.GetComponentInChildren<ObjectiveFinisherBase>();
                finisher.SetObjectiveRuntime(objectiveRuntime, curChunk);
                finishers.Add(finisher);
                //附加Finisher：限时、存活
                if (kv.m_ObjectiveData.m_TimeLimit > 0)
                {
                    GameObject finisherPrefabTimer =
                        PrefabManager.Instance.GetPrefab(
                            PrefabGroup.MainObjectiveFinisher,
                            finisherTimeredKey);
                    GameObject finisherObjTimer = GameObject.Instantiate<GameObject>(
                        finisherPrefabTimer,
                        starterPos,
                        starterRot,
                        parent);
                    ObjectiveFinisherBase finisherTimer =
                        finisherObjTimer.GetComponentInChildren<ObjectiveFinisherBase>();
                    finisherTimer.SetObjectiveRuntime(objectiveRuntime, curChunk);
                    finishers.Add(finisherTimer);
                }

                {
                    GameObject finisherPrefabSurvive =
                        PrefabManager.Instance.GetPrefab(
                            PrefabGroup.MainObjectiveFinisher,
                            finisherSurviveKey);
                    GameObject finisherObjSurvive = GameObject.Instantiate<GameObject>(
                        finisherPrefabSurvive,
                        starterPos,
                        starterRot,
                        parent);
                    ObjectiveFinisherBase finisherSurvive =
                        finisherObjSurvive.GetComponentInChildren<ObjectiveFinisherBase>();
                    finisherSurvive.SetObjectiveRuntime(objectiveRuntime, curChunk);
                    finishers.Add(finisherSurvive);
                }

                objectiveRuntime.SetupFinishers(finishers);
            }
            else if (kv.m_ChunkPointData.m_PointKind == ChunkPointKind.ProgressObjective)
            {
                ObjectiveRuntime objectiveRuntime = kv.m_ObjectiveRuntime;
                //实例化Starter和Finisher
                for (int i = 0; i < curChunk.m_Markers.Count; ++i)
                {
                    if (curChunk.m_Markers[i].m_ChunkPointData.m_Id == kv.m_ChunkPointData.m_Id)
                    {
                        kv.m_Marker = curChunk.m_Markers[i];
                        break;
                    }
                }
                kv.m_Marker?.OnSelectHide();
                //实例化Starter和Finisher
                string finisherKeyProg = s_ProgFinisherKeys[objectiveRuntime.GetObjectiveData().m_ObjectiveType];
                string starterKeyProg = "ProgressObjectiveStarterEventPass";
                string finisherTimeredKeyProg = "ProgressObjectiveFinisherTimered";
                Vector3 starterPosProg = kv.m_ChunkPointData.m_Pos;
                Quaternion starterRotProg = kv.m_ChunkPointData.m_Rot;
                GameObject starterPrefabProg = PrefabManager.Instance.GetPrefab(PrefabGroup.ProgressObjectiveStarter, starterKeyProg);
                GameObject starterObjProg = GameObject.Instantiate<GameObject>(starterPrefabProg, starterPosProg, starterRotProg, parent);
                ObjectiveStarterBase starterProg = starterObjProg.GetComponentInChildren<ObjectiveStarterBase>();
                starterProg.SetObjectiveRuntime(objectiveRuntime, curChunk);
                objectiveRuntime.SetupStarter(starterProg);
                starterProg.m_Text.text = "[Prog]" + GetChunkNameFromKey(objectiveRuntime.GetObjectiveData().m_ObjectiveType.ToString());
                List<ObjectiveFinisherBase> finishersProg = new List<ObjectiveFinisherBase>();
                Vector3 finisherPosProg = kv.m_ChunkPointData.m_LinkPoses[kv.m_ChunkPointLinkSelected];
                Quaternion finisherRotProg = kv.m_ChunkPointData.m_LinkRots[kv.m_ChunkPointLinkSelected];
                GameObject finisherPrefabProgObj = PrefabManager.Instance.GetPrefab(PrefabGroup.ProgressObjectiveFinisher, finisherKeyProg);
                GameObject finisherObjProg = GameObject.Instantiate<GameObject>(finisherPrefabProgObj, finisherPosProg, finisherRotProg, parent);
                ObjectiveFinisherBase finisherProg = finisherObjProg.GetComponentInChildren<ObjectiveFinisherBase>();
                finisherProg.SetObjectiveRuntime(objectiveRuntime, curChunk);
                finishersProg.Add(finisherProg);
                //附加Finisher：限时
                if (objectiveRuntime.GetObjectiveData().m_TimeLimit > 0)
                {
                    GameObject finisherPrefabTimerProg =
                        PrefabManager.Instance.GetPrefab(
                            PrefabGroup.ProgressObjectiveFinisher,
                            finisherTimeredKeyProg);
                    GameObject finisherObjTimerProg = GameObject.Instantiate<GameObject>(
                        finisherPrefabTimerProg,
                        starterPosProg,
                        starterRotProg,
                        parent);
                    ObjectiveFinisherBase finisherTimerProg =
                        finisherObjTimerProg.GetComponentInChildren<ObjectiveFinisherBase>();
                    finisherTimerProg.SetObjectiveRuntime(objectiveRuntime, curChunk);
                    finishersProg.Add(finisherTimerProg);
                }

                objectiveRuntime.SetupFinishers(finishersProg);

                MissionRuntime curMissionRuntime = LevelMissionManager.Instance != null
                    ? LevelMissionManager.Instance.GetCurMissionRuntime()
                    : null;

                if (curMissionRuntime != null)
                {
                    curMissionRuntime.StartProgressObjectiveOnChunkLoaded(objectiveRuntime);
                }
                else
                {
                    Debug.LogWarning("[ProgressObjective] 当前 MissionRuntime 为空，未能在 chunk load 时自动 Start。");
                }
            }
            else if (kv.m_ChunkPointData.m_PointKind == ChunkPointKind.SideObjective)
            {
                ObjectiveRuntime objectiveRuntime = kv.m_ObjectiveRuntime;
                //实例化Starter和Finisher
                for (int i = 0; i < curChunk.m_Markers.Count; ++i)
                {
                    if (curChunk.m_Markers[i].m_ChunkPointData.m_Id == kv.m_ChunkPointData.m_Id)
                    {
                        kv.m_Marker = curChunk.m_Markers[i];
                        break;
                    }
                }
                kv.m_Marker?.OnSelectHide();
                //实例化Starter和Finisher
                string finisherKeySide = s_SideFinisherKeys[objectiveRuntime.GetObjectiveData().m_ObjectiveType];
                string starterKeySide = "SideObjectiveStarterAlwaysPass";
                string finisherTimeredKeySide = "SideObjectiveFinisherTimered";
                Vector3 starterPosSide = kv.m_ChunkPointData.m_Pos;
                Quaternion starterRotSide = kv.m_ChunkPointData.m_Rot;
                GameObject starterPrefabSide = PrefabManager.Instance.GetPrefab( PrefabGroup.SideObjectiveStarter, starterKeySide);
                GameObject starterObjSide = GameObject.Instantiate<GameObject>( starterPrefabSide, starterPosSide, starterRotSide, parent);
                ObjectiveStarterBase starterSide = starterObjSide.GetComponentInChildren<ObjectiveStarterBase>();
                starterSide.SetObjectiveRuntime(objectiveRuntime, curChunk);
                starterSide.m_Text.text = "[Side]" + GetChunkNameFromKey( objectiveRuntime.GetObjectiveData().m_ObjectiveType.ToString());
                objectiveRuntime.SetupStarter(starterSide);

                List<ObjectiveFinisherBase> finishersSide = new List<ObjectiveFinisherBase>();
                Vector3 finisherPosSide = kv.m_ChunkPointData.m_LinkPoses[kv.m_ChunkPointLinkSelected];
                Quaternion finisherRotSide = kv.m_ChunkPointData.m_LinkRots[kv.m_ChunkPointLinkSelected];
                GameObject finisherPrefabSideObj = PrefabManager.Instance.GetPrefab( PrefabGroup.SideObjectiveFinisher, finisherKeySide);
                GameObject finisherObjSide = GameObject.Instantiate<GameObject>( finisherPrefabSideObj, finisherPosSide, finisherRotSide, parent);
                ObjectiveFinisherBase finisherSide = finisherObjSide.GetComponentInChildren<ObjectiveFinisherBase>();
                finisherSide.SetObjectiveRuntime(objectiveRuntime, curChunk);
                finishersSide.Add(finisherSide);
                //附加Finisher：限时
                if (objectiveRuntime.GetObjectiveData().m_TimeLimit > 0)
                {
                    GameObject finisherPrefabTimerSide =
                        PrefabManager.Instance.GetPrefab(
                            PrefabGroup.SideObjectiveFinisher,
                            finisherTimeredKeySide);
                    GameObject finisherObjTimerSide = GameObject.Instantiate<GameObject>(
                        finisherPrefabTimerSide,
                        starterPosSide,
                        starterRotSide,
                        parent);
                    ObjectiveFinisherBase finisherTimerSide =
                        finisherObjTimerSide.GetComponentInChildren<ObjectiveFinisherBase>();
                    finisherTimerSide.SetObjectiveRuntime(objectiveRuntime, curChunk);
                    finishersSide.Add(finisherTimerSide);
                }
                objectiveRuntime.SetupFinishers(finishersSide);
                /*
                MissionRuntime curMissionRuntime = LevelMissionManager.Instance != null
                    ? LevelMissionManager.Instance.GetCurMissionRuntime()
                    : null;

                if (curMissionRuntime != null)
                {
                    curMissionRuntime.StartProgressObjectiveOnChunkLoaded(objectiveRuntime);
                }
                else
                {
                    Debug.LogWarning("[ProgressObjective] 当前 MissionRuntime 为空，未能在 chunk load 时自动 Start。");
                }
                */
            }
        }
    }

    //-----------------------------------
    // 对外便捷入口：一次启动整个流程
    //-----------------------------------
    public void PlanChunk(MissionRuntime missionRuntime)
    {
        DataAssetTask md = missionRuntime.GetMissionData();
        if (md == null)
        {
            Debug.LogError("[PlanChunk] MissionData 为空！");
            return;
        }

        ChunkPlanerParam cpp = new ChunkPlanerParam();
        cpp.m_MissionRuntime = missionRuntime;
        cpp.m_SingleChunkParams = new List<ChunkPlanerParam.SingleChunkParam>(md.m_ChunkSlots.Count);

        foreach (DataAssetTask.ChunkSlotConfig slot in md.m_ChunkSlots)
        {
            ChunkPlanerParam.SingleChunkParam sp = new ChunkPlanerParam.SingleChunkParam();
            //sp.m_FixedChunkIndex = slot.m_FixedChunkIndex;
            sp.m_FixedChunkGuid = slot.m_FixedChunkGuid;
            sp.m_MainObjectiveIndices = new List<int>(slot.m_MainObjectiveIndices);
            cpp.m_SingleChunkParams.Add(sp);
        }
        PlanChunks(cpp);
        /*

        ChunkPlanerParam cpp = new ChunkPlanerParam();
        cpp.m_MissionRuntime = missionRuntime;
        cpp.m_SingleChunkParams = new List<ChunkPlanerParam.SingleChunkParam>
    {
        new ChunkPlanerParam.SingleChunkParam
        {
            m_FixedChunkIndex = -1,
            m_MainObjectiveIndices = null
        },
        new ChunkPlanerParam.SingleChunkParam
        {
            m_FixedChunkIndex = -1,
            m_MainObjectiveIndices = null
        },
        new ChunkPlanerParam.SingleChunkParam
        {
            m_FixedChunkIndex = -1,
            m_MainObjectiveIndices = new List<int> { 0, 1 }   // 第0,1个主任务共用一个点
        },
        new ChunkPlanerParam.SingleChunkParam
        {
            m_FixedChunkIndex = -1,
            m_MainObjectiveIndices = null
        },
        new ChunkPlanerParam.SingleChunkParam
        {
            m_FixedChunkIndex = -1,
            m_MainObjectiveIndices = new List<int> { 2 } // 第2个主任务
        },
        //};*/

    }
    private void InternalRemoveChunk(MapChunk chunk)
    {
        if (chunk == null)
        {
            return;
        }
        if (chunk.GetChunkIndex() == 0)
        {
            OnInitialChunkWillRemove(chunk);
        }

        if (chunk.m_ChunkStaticType == ChunkStaticType.Static)
        {
            if (CrystalSeederManager.Instance != null)
            {
                CrystalSeederManager.Instance.UnloadChunkSeeders(chunk);
            }
        }

        chunk.m_PreviousChunk = null;
        chunk.m_NextChunk = null;
        chunk.DeinitializeChunk();

        LevelMapGridManager.Instance.RemoveMapGrid(chunk);
        LevelUnitManager.Instance.DestroyAllUnit();

        // 3) 卸载对应的 subScene（如果是通过 Addressables 加载的）
        Scene scene;
        if (m_ChunkScenes.TryGetValue(chunk, out scene))
        {
            if (chunk.m_ChunkStaticType == ChunkStaticType.Static)
            {
                //开启主场景灯光
                if (m_MainLight != null)
                    m_MainLight.SetActive(true);
                //设置主场景为活动场景
                SceneManager.SetActiveScene(m_MainScene);
            }
            m_ChunkScenes.Remove(chunk);
            SceneManager.UnloadSceneAsync(scene);
            m_TVEManager.gameObject.SetActive(false);
        }
        // 4) 从活动列表移除
        m_Active.Remove(chunk);
    }

    //----------------------------------------------
    // 新增：清理所有块（可选保留初始块）
    //----------------------------------------------
    public void Clear()
    {
        for (int i = m_Active.Count - 1; i >= 0; i--)
        {
            MapChunk chunk = m_Active[i];
            if (chunk == null)
            {
                m_Active.RemoveAt(i);
                continue;
            }
            InternalRemoveChunk(chunk);
        }
        m_Active.Clear();
    }

    //----------------------------------------------
    //（可选）把 ClearAll 调整为调用 Clear(true)
    //----------------------------------------------
    public void ClearAll()
    {
        Clear();
    }

    public static string GetChunkNameFromKey(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return "InvalidKey";
        }
        else if (key == "Reach")
        {
            return "到达";
        }
        else if (key == "Eliminate")
        {
            return "消灭";
        }
        else if (key == "Activate")
        {
            return "激活";
        }
        else if (key == "Search")
        {
            return "到达(搜索)";
        }
        else if (key == "Protect")
        {
            return "保护单位";
        }
        else if (key == "Collect")
        {
            return "搜集";
        }
        else if (key == "Survive")
        {
            return "生存";
        }
        else if (key == "DestroyItem")
        {
            return "销毁物品";
        }
        else if (key == "ProtectItem")
        {
            return "保护物品";
        }

        return "InvalidKey";
    }

    public MissionChunkPlanner GetChunkPlanner()
    {
        return m_MissionChunkPlanner;
    }

    public void LoadNextChunk(MapChunk objectiveChunk)
    {
        List<ChunkPlanerResultData> chunks = LevelChunkManager.Instance.GetChunkPlanner().GetGeneratedPathInfo();

        GameMain.Instance.StartCoroutine(
        CreateChunkCoroutine(chunks, objectiveChunk.GetChunkIndex() + 1, objectiveChunk, (mapChunk) =>
        {
            if (mapChunk)
            {
                UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
                HoverTrainSubSystem trainSys = train.GetHoverTrainSubSystem();
                trainSys.PreSetNextSpline(mapChunk.m_Spline);

                if (objectiveChunk.m_ChunkStaticType == ChunkStaticType.Connection)
                {
                    LevelChunkManager.Instance.ConnectCurrentConnectionChunkInstance(objectiveChunk, mapChunk, true);
                    //TODO：LevelChunkManager.Instance.ConnectCurrentConnectionChunkInstance(m_Chunk, mapChunk);
                    //m_Chunk是连接块，mapChunk是新加载的主块，需要把m_Chunk的出口连接到mapChunk的入口上
                }
            }
        }));
    }

    //-----------------------------------
    // 初始块入口封闭物：创建时机
    //-----------------------------------
    private void OnInitialChunkReady(MapChunk initialChunk)
    {
        ChunkSocket entrance = initialChunk.GetEntrance();
        Vector3 startPos = entrance.m_Point.position;
        Quaternion rot = initialChunk.GetEntrance().GetDirectionRotation();

        // 你在这里创建“墙”或特殊 prefab
        // 并把 prefab 放到 startPos / startRot
        GameObject prefab = PrefabManager.Instance.GetPrefab(PrefabGroup.Common, "InitialChunkPreEnterWall");
        m_PreEnterObj = GameObject.Instantiate(prefab, startPos, rot);
    }

    //-----------------------------------
    // 初始块入口封闭物：清理时机
    //-----------------------------------
    private void OnInitialChunkWillRemove(MapChunk initialChunk)
    {
        ChunkSocket entrance = initialChunk.GetEntrance();
        Vector3 startPos = entrance.m_Point.position;
        Quaternion startRot = entrance.m_Point.rotation;

        // 你在这里销毁/回收对应 prefab
        if(m_PreEnterObj)
            GameObject.Destroy(m_PreEnterObj);
    }

    private void ChunkReadyForRuntime(MapChunk chunk)
    {
        MissionRuntime missionRuntime = LevelMissionManager.Instance.GetCurMissionRuntime();
        if (missionRuntime == null)
            return;
        int chunkIndex = chunk.GetChunkIndex();
        int keepCount = missionRuntime.GetCrystalSeederKeepCountByChunkIndex(chunkIndex);
        CrystalSeederManager.Instance.LoadChunkSeeders(chunk);
        CrystalSeederManager.Instance.PrepareChunkSeeders(chunk, keepCount);
        CrystalSeederManager.Instance.RefreshStreaming();
    }
}
