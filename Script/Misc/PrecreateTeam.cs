//-----------------------------------
// PrecreateTeam
// - 启动时为该单位创建所属阵营小队并下发长期任务（如防守）
// - 做法：取 UnitCore → LevelTeamManager 建队 → 加入 PawnAI → 设置队伍数据 → 分配任务
//-----------------------------------
using UnityEngine;

public class PrecreateTeam : MonoBehaviour
{
    [SerializeField] private GameConstants.Side m_Side;

    private bool m_Initialized = false;

    //-----------------------------------
    // Start：一次性建队并配置（加空判防 NRE）
    //-----------------------------------
    void Start()
    {
        if (m_Initialized) return;
        m_Initialized = true;

        // 取 UnitCore
        UnitCore unit;
        if (!gameObject.TryGetComponent<UnitCore>(out unit))
        {
            Debug.LogWarning("[PrecreateTeam] Missing UnitCore on GameObject.", this);
            return;
        }

        // 取管理器
        if (LevelTeamManager.Instance == null)
        {
            Debug.LogWarning("[PrecreateTeam] LevelTeamManager.Instance is null.", this);
            return;
        }
        if (LevelCombatLevelManager.Instance == null)
        {
            Debug.LogWarning("[PrecreateTeam] LevelCombatLevelManager.Instance is null.", this);
            return;
        }

        // 建队（允许重复场景中多处调用时返回有效对象）
        AITeam team = LevelTeamManager.Instance.CreateTeam(m_Side, true);
        if (team == null)
        {
            Debug.LogWarning("[PrecreateTeam] CreateTeam returned null.", this);
            return;
        }

        // 加成员（PawnAISystem 可能为空）
        var pawnAI = unit.GetPawnAISystem();
        if (pawnAI != null)
        {
            team.AddMember(pawnAI);
        }
        else
        {
            Debug.LogWarning("[PrecreateTeam] Unit has no PawnAISystem.", this);
        }

        // 设置队伍数据模板（模板判空）
        var template = LevelCombatLevelManager.Instance.m_PlayerTeamDataTemplate;
        if (template != null)
        {
            team.SetTeamData(template);
        }
        else
        {
            Debug.LogWarning("[PrecreateTeam] TeamData template is null.", this);
        }

        // 分配长期任务：防守当前点（朝向 forward，半径 50）
        ITeamLongTermTaskParam taskParam =
            TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(
                    unit.transform.position, unit.transform.forward, 50.0f));

        if (taskParam != null)
        {
            team.RequestAssignTeamTask(taskParam);
        }
        else
        {
            Debug.LogWarning("[PrecreateTeam] CreateTeamLongTermTaskWithParams returned null.", this);
        }
    }
}
