using UnityEngine;
using System.Collections.Generic;
using System;

[Serializable]
public class AITeam
{
    // 团队成员列表，包含所有团队成员的AI系统
    public List<PawnAISystem> m_Members = new List<PawnAISystem>();

    // 当前团队的长期任务
    protected TeamLongTermTaskBase m_CurTeamLongTermTask;
    private ITeamLongTermTaskParam m_NextTeamLongTermTaskCmd;// 下一个长期任务命令
    private ITeamLongTermTaskParam m_CurTeamLongTermTaskCmd;// 当前长期任务命令
    // 所有长期任务的字典
    public Dictionary<TeamLongTermTaskType, TeamLongTermTaskBase> m_AllTeamLongTermTask = new Dictionary<TeamLongTermTaskType, TeamLongTermTaskBase>();
    
    protected TeamShortTermTaskBase m_CurTeamShortTermTask;
    protected ITeamShortTermTaskParam m_CurTeamShortTermTaskParam;// 当前短期任务参数
    // 所有短期任务的字典
    public Dictionary<TeamShortTermTaskType, TeamShortTermTaskBase> m_AllTeamShortTermTask = new Dictionary<TeamShortTermTaskType, TeamShortTermTaskBase>();

    private Vector3 m_TeamAverageCenter;// 团队成员的平均位置
    private Vector3 m_TeamAverageDir;// 团队成员的平均方向
    private DataAssetTeam m_TeamData;// 团队数据（例如阵营等信息）
    private float m_CurUpdateInterval = 0;// 当前更新时间间隔
    private TeamAISensor m_Sensor;// 团队AI传感器
    private TeamAIBlackboard m_Blackboard;// 团队AI黑板
    private List<TeamMessage> m_TeamMessageList = new List<TeamMessage>();// 团队消息列表

    private bool m_bFirst = true; // 用于检查是否是第一次更新\
    private bool m_bAutoRemoveTeam = false; // 是否自动移除团队

    //----------------------
    public PawnAISystem m_Leader;     // current leader (null = first member)
    public IFormation m_Formation ;   // default shape
    //----------------------

    // AITeam 构造函数，初始化任务、传感器等
    public AITeam(bool AutoRemoveTeam)
    {
        m_bAutoRemoveTeam = AutoRemoveTeam;
        //初始化长期任务
        m_AllTeamLongTermTask.Add(TeamLongTermTaskType.LongTermDefend, new TeamLongTermTaskDefend(this));
        m_AllTeamLongTermTask.Add(TeamLongTermTaskType.LongTermEngage, new TeamLongTermTaskEngage(this));
        m_AllTeamLongTermTask.Add(TeamLongTermTaskType.LongTermPatrol, new TeamLongTermTaskPatrol(this));
        m_AllTeamLongTermTask.Add(TeamLongTermTaskType.LongTermFollow, new TeamLongTermTaskFollow(this));
        m_AllTeamLongTermTask.Add(TeamLongTermTaskType.LongTermIdle, new TeamLongTermTaskIdle(this));
        //初始化短期任务
        m_AllTeamShortTermTask.Add(TeamShortTermTaskType.ShortTermDefend, new TeamShortTermTaskDefend(this));
        m_AllTeamShortTermTask.Add(TeamShortTermTaskType.ShortTermEngage, new TeamShortTermTaskEngage(this));
        m_AllTeamShortTermTask.Add(TeamShortTermTaskType.ShortTermMoveTo, new TeamShortTermTaskMoveTo(this));
        m_AllTeamShortTermTask.Add(TeamShortTermTaskType.ShortTermIdle, new TeamShortTermTaskIdle(this));

        //初始化探测器和记忆黑板
        m_Sensor = new TeamAISensor(this);
        m_Blackboard = new TeamAIBlackboard(this);
        m_Sensor.SetBlackboard(m_Blackboard);

        //m_Formation = FormationFactory.Create(m_TeamData. new LineFormation(); // 默认阵型为直线阵型
    }

    public float GetAveragePreferCombatDistance()
    {
        float d = 0;
        float count = 0;
        for (int i = 0; i < m_Members.Count; i++)
        {
            if (m_Members[i] != null)
            {
                count++;
                d += m_Members[i].GetAIData().m_CombatPreferedDist;
            }
        }
        if(count > 0)
            return d / count;
        return 0;
    }
    public float GetClosetTargetDistance(Vector3 pos)
    {
        float longest = float.MaxValue;
        for (int i = 0; i < GetBlackboard().m_DetectedTargets.Count; ++i)
        {
            if (GetBlackboard().m_DetectedTargets[i] != null)
            {
                float dist = Utility.PlaneDistance(pos, GetBlackboard().m_DetectedTargets[i].m_LastKnownPosition);
                if (longest > dist)
                    longest = dist;
            }
        }
        return longest;
    }
    // 每帧更新，处理任务和其他逻辑
    public void Update()
    {
        if (m_bFirst)
        {
            // 随机初始化更新时间间隔
            m_CurUpdateInterval = UnityEngine.Random.Range(0, GameConstants.TeamAIUpdateInterval);
            m_bFirst = false;
        }
        UpdateEveryFrame();// 每帧更新
        m_CurUpdateInterval += Time.deltaTime; // 累加时间
        if (m_CurUpdateInterval > GameConstants.TeamAIUpdateInterval)
        {
            m_CurUpdateInterval = 0;// 重置更新时间间隔
            UpdateByInterval();// 按照间隔更新
        }
        
    }
    // 每帧更新的逻辑
    private void UpdateEveryFrame()
    {
        // 可以在这里添加每帧需要执行的更新逻辑
    }
    // 按照设定间隔更新的逻辑
    private void UpdateByInterval()
    {
        CalculateTeamCenter();// 计算团队的中心位置
        CalculateTeamAverageDir();// 计算团队的平均方向
        m_Blackboard.ForgetOldTargets();// 忘记旧目标
        m_Sensor.Update(m_Blackboard); // 更新传感器
        m_Blackboard.Update();// 更新黑板
        // 更新长期任务
        if (m_CurTeamLongTermTask != null)
        {
            m_CurTeamLongTermTask.OnUpdateTeamLongTermTask();
        }
        // 更新短期任务
        if (m_CurTeamShortTermTask != null)
        {
            m_CurTeamShortTermTask.OnUpdate();
        }
        // 如果有新的长期任务命令，则分配任务
        if (m_NextTeamLongTermTaskCmd != null)
        {
            AssignTeamLongTermTask(m_NextTeamLongTermTaskCmd);
            m_NextTeamLongTermTaskCmd = null;// 清空下一个任务命令
        }
        // 处理所有团队消息
        for (int i = 0; i < m_TeamMessageList.Count; i++)
        {
            OnTeamMessage(m_TeamMessageList[i]);
        }
        m_TeamMessageList.Clear();// 清空消息列表
    }
    // 添加成员到团队
    public void AddMember(PawnAISystem member)
    {
        m_Members.Add(member);// 将成员添加到团队

        //----------Formation&Leader&Index--------
        if (m_Leader == null) m_Leader = member;
        //----------------------------------------

        member.SetTeam(this);// 设置成员的团队为当前团队
        TeamMessage tmn = new TeamMessage();
        tmn.m_MessageType = TeamMessageEnum.TeamMemberJoined;// 设置消息类型为成员加入
        tmn.m_Member = member;
        PostTeamMessage(tmn); // 发布消息
    }
    // 从团队中移除成员
    public void RemoveMember(PawnAISystem member)
    {
        m_Members.Remove(member);// 从团队成员列表中移除

        //----------Formation&Leader&Index--------
        if (member == m_Leader) 
            m_Leader = m_Members.Count > 0 ? m_Members[0] : null;
        //----------------------------------------

        member.SetTeam(null);// 清空成员的团队设置

        TeamMessage tmn = new TeamMessage();
        tmn.m_MessageType = TeamMessageEnum.TeamMemberLeft;// 设置消息类型为成员离开
        tmn.m_Member = member;
        PostTeamMessage(tmn);// 发布消息
        if (m_Members.Count == 0)// 如果成员数量为0，表示团队全灭
        {
            TeamMessage tm = new TeamMessage();
            tm.m_MessageType = TeamMessageEnum.TeamWipeout;// 设置消息类型为团队全灭
            tm.m_Member = member;
            PostTeamMessage(tm);
        }
        if(m_bAutoRemoveTeam && m_Members.Count == 0)
        {
            LevelTeamManager.Instance.RemoveTeam(this);// 如果自动移除团队，且成员数量为0，移除团队
        }
    }
    // 计算团队的平均位置
    private Vector3 CalculateTeamCenter()
    {
        if (m_Members.Count == 0)
            return Vector3.zero;
        Vector3 center = Vector3.zero;
        foreach (PawnAISystem member in m_Members)
        {

            center += member.GetUnitCore().transform.position;// 累加成员位置
        }
        if (m_Members.Count != 0)
            m_TeamAverageCenter = center / m_Members.Count;// 计算平均位置
        return m_TeamAverageCenter;
    }
    // 计算团队的平均方向
    private Vector3 CalculateTeamAverageDir()
    {
        Vector3 dir = Vector3.zero;
        foreach (PawnAISystem member in m_Members)
        {
            dir += member.GetUnitCore().transform.forward;// 累加成员的前方向
        }
        dir.y = 0;// 保持水平面
        if (m_Members.Count != 0)
            m_TeamAverageDir = dir.normalized;// 计算平均方向
        return m_TeamAverageDir;
    }
    // 获取团队的平均位置
    public Vector3 GetTeamAverageCenter()
    {
        return m_TeamAverageCenter;
    }
    // 获取团队的平均方向
    public Vector3 GetTeamAverageDir()
    {
        return m_TeamAverageDir;
    }
    //------------------------------------------
    // 长期任务
    //------------------------------------------
    // 分配新的长期任务
    private void AssignTeamLongTermTask(ITeamLongTermTaskParam task)
    {
        //Debug.Log($"AssignTeamLongTermTask {m_Members[0].m_UnitCore.name} {task.GetTeamLongTermTaskType()} {task.PrintInfo()}");
        if (m_CurTeamLongTermTask != null)
            m_CurTeamLongTermTask.OnExitTeamLongTermTask(); // 退出当前任务
        m_CurTeamLongTermTask = m_AllTeamLongTermTask[task.GetTeamLongTermTaskType()];
        Debug.Assert(m_CurTeamLongTermTask != null);
        m_CurTeamLongTermTask.StartTeamLongTermTask(task);// 启动新任务
        m_CurTeamLongTermTaskCmd = task;
    }
    // 请求分配一个新的长期任务
    public void RequestAssignTeamTask(ITeamLongTermTaskParam task)
    {
        m_NextTeamLongTermTaskCmd = task;// 设置下一个长期任务命令
    }
    // 立即分配长期任务
    public void ImmeidiateAssignTeamTask(ITeamLongTermTaskParam task)
    {
        m_NextTeamLongTermTaskCmd = task;
        UpdateByInterval();// 立即更新任务
    }
    // 获取当前长期任务命令
    public ITeamLongTermTaskParam GetCurTeamLongTermTaskCmd()
    {
        return m_CurTeamLongTermTaskCmd;
    }
    // 获取当前长期任务
    public TeamLongTermTaskBase GetCurTeamLongTermTask()
    {
        return m_CurTeamLongTermTask;
    }

    //------------------------------------------
    //短期任务
    //------------------------------------------
    // 分配短期任务
    public void AssignTeamShortTermTask(ITeamShortTermTaskParam param)
    {
        if (m_CurTeamShortTermTask != null)
        {
            m_CurTeamShortTermTask.OnExit(TeamShortTermTaskExitReason.AssignNewAbort);// 如果已有任务，退出当前任务
        }

        m_CurTeamShortTermTaskParam = param;// 设置短期任务参数
        m_CurTeamShortTermTask = m_AllTeamShortTermTask[m_CurTeamShortTermTaskParam.GetTeamShortTermTaskType()];// 获取短期任务
        m_CurTeamShortTermTask.StartTeamShortTermTask(m_CurTeamShortTermTaskParam); // 启动短期任务
    }
    // 重新分配短期任务给某个成员
    public void ReassignTeamShortTermTaskToMember(PawnAISystem member)
    {
        //Debug.Assert(m_CurSubTeamTask != null);
        if (m_CurTeamShortTermTask != null)
            m_CurTeamShortTermTask.ReassignToMember(member);// 将短期任务重新分配给指定成员
    }
    // 获取当前短期任务
    public TeamShortTermTaskBase GetCurTeamShortTermTask()
    {
        return m_CurTeamShortTermTask;
    }
    // 清空当前的短期任务
    public void ClearTeamShortTermTask()
    {
        if (m_CurTeamShortTermTask != null)
        {
            m_CurTeamShortTermTask.OnExit(TeamShortTermTaskExitReason.ClearAbort);// 退出当前短期任务
        }
        m_CurTeamShortTermTask = null;// 清空短期任务
    }

    //------------------------------------------
    // 其他功能
    //------------------------------------------

    // 获取团队的阵营
    public GameConstants.Side GetSide()
    { 
        return m_TeamData.m_Side;// 返回团队所属的阵营
    }
    // 处理团队消息
    public void OnTeamMessage(TeamMessage message)
    {
        if(m_CurTeamLongTermTask != null)
        {
            m_CurTeamLongTermTask.OnTeamLongTermTaskMessage(message);// 长期任务消息
        }
        if (m_CurTeamShortTermTask != null)
        {
            m_CurTeamShortTermTask.OnTeamShortTermMessage(message); // 短期任务消息
        }
    }
    // 发布团队消息
    public void PostTeamMessage(TeamMessage message, bool bProcessNow = false)
    {
        if(bProcessNow)
        {
            OnTeamMessage(message);
        }
        else
        {
            m_TeamMessageList.Add(message);// 将消息添加到消息列表
        }
    }
    // 获取团队成员数量
    public int GetMemberCount()
    {
        return m_Members.Count;// 返回团队成员数量
    }
    // 获取团队的最大成员数量
    public int GetMaxMember()
    {
        if(m_TeamData!= null)
            return m_TeamData.GetMaxNumber();// 返回最大成员数量
        return 1;// 如果没有设置团队数据，返回1
    }
    // 获取团队数据
    public DataAssetTeam GetTeamData()
    {
        return m_TeamData; // 返回团队数据
    }
    // 设置团队数据
    public void SetTeamData(DataAssetTeam data)
    {
        m_TeamData = data;// 设置团队数据
        m_Formation = FormationFactory.Create(m_TeamData.m_Formation, m_TeamData.m_Spacing, m_TeamData.m_WidthCols); // 默认阵型为直线阵型
    }
    // 获取团队AI黑板
    public TeamAIBlackboard GetBlackboard()
    {
        return m_Blackboard;// 返回团队AI黑板
    }
    // 获取团队AI传感器
    public TeamAISensor GetSensor()
    {
        return m_Sensor;// 返回团队AI传感器
    }
    // 获取所有成员
    public List<PawnAISystem> GetAllMembers()
    {
        return m_Members;// 返回所有团队成员
    }
    public List<UnitCore> GetAllMemberUnitCores()
    {
        List<UnitCore> ret = new List<UnitCore>();
        for(int i = 0; i < m_Members.Count; ++i)
        {
            if(m_Members[i] != null)
                ret.Add(m_Members[i].GetUnitCore());// 获取所有成员的单位核心
        }
        return ret;
    }
    // 团队全灭时的处理
    public void Dead(bool bPlayFeedback = true)
    {
        List<UnitCore> list = new List<UnitCore>();
        for (int i = 0; i < m_Members.Count; ++i)
        {
            list.Add(m_Members[i].GetUnitCore()); // 获取所有成员的单位
        }
        for (int i = 0; i < list.Count; ++i)
        {
            list[i].GetBasicSystem().Dead(bPlayFeedback, false);// 每个成员的单位执行死亡逻辑
        }
        m_Members.Clear();// 清空团队成员
    }
    // 判断团队是否全部成员死亡
    public bool IsAllDead()
    {
        for (int i = 0; i < m_Members.Count; ++i)
        {
            if (m_Members[i].GetUnitCore() != null && !m_Members[i].GetUnitCore().GetBasicSystem().IsDead())
                return false;// 如果有健康的成员，返回false
        }
        return true;// 如果没有健康成员，返回true
    }
    //---------------------------------------------
    // 判断团队是否已到达目标
    //---------------------------------------------
    public bool HasTeamArrived()
    {
        if(m_CurTeamShortTermTask != null && m_CurTeamShortTermTask.GetTeamShortTermTaskType() == TeamShortTermTaskType.ShortTermMoveTo)
        {
            TeamShortTermTaskMoveTo moveTo = (TeamShortTermTaskMoveTo)m_CurTeamShortTermTask;
            return moveTo.HasTeamArrived();// 判断团队是否到达目标位置
        }
        return false;// 如果不是移动任务，则返回false
    }

    //队员看向点
    public void LookAt(Vector3 pos)
    {
        foreach (PawnAISystem member in m_Members)
        {
            member.SetLookAtPos(pos);
        }
    }

    public bool AllAgentsInSlot()
    {
        foreach (PawnAISystem member in m_Members)
        {
            Vector3 slot = member.GetFormationTarget();
            Vector3 pos = member.GetUnitCore().transform.position;

            if (Vector3.Distance(pos, slot) > member.GetUnitCore().GetUnitData().m_StopDistance)
                return false;
        }
        return true;
    }
    public float GetMaxSlotError(float slotThreshold = 0.3f)
    {
        float maxErr = 0f;
        foreach (PawnAISystem pawn in m_Members)
        {
            // 跳过已死亡/失效单位
            if (pawn == null || pawn.GetUnitCore().GetBasicSystem().IsDead())
                continue;

            Vector3 slot = pawn.GetFormationTarget();
            float d = Vector3.Distance(pawn.GetUnitCore().transform.position, slot);

            // 小于容差就算 0，可避免误差抖动
            if (d < slotThreshold) d = 0f;

            if (d > maxErr) maxErr = d;
        }
        return maxErr;          // 返还全队伍中“最脱队”的那个人距离
    }
    public int IndexOf(UnitCore deadCore)
    {
        return m_Members.IndexOf(deadCore.GetPawnAISystem());
    }
}
