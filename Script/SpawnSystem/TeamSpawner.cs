using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

//---------------------------------------------
// TeamSpawner 类：用于生成队伍的实体类
// 负责根据预设数据生成队伍，并提供回调机制
//---------------------------------------------
public class TeamSpawner : EntityBase
{
    public List<Vector3> m_SpawnPoints = new List<Vector3>(); // 可编辑的生成点列表
    //public List<int> m_SelectedPoints = new List<int>(); // 选中的点
    [Range(0.0f, 1.0f)]
    public float m_Probability = 1.0f;
    public LightWeightPath m_Path;
    [Header("Editor Arrange")]
    [Min(0.1f)]
    public float m_ArrangeSpacing = 2.0f; // 方阵格距/圆盘密度间距（本地坐标单位）
    protected override void Awake()
    {
        base.Awake();
        m_Capability = EntityCapability.Grid;
    }

    public override int GetUsageID()
    {
        return (int)GameConstants.EntityGameUsage.TeamSpawner;
    }
    //---------------------------------------------
    // Spawn 方法：生成队伍
    //---------------------------------------------

    public void Spawn(DataAssetTeam teamData, GameObject dropPod = null, Action<AITeam> callback = null, bool bAutoRemoveTeam = true)
    {
        //Debug.Log($"SpawnTeam{teamData.name}");
        if(teamData.m_Side == GameConstants.Side.SideB || teamData.m_Side == GameConstants.Side.SideC)
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetGamePlayPhase().ReportCombat();
        if(dropPod)
            LevelTeamManager.Instance.SpawnTeamDrop(teamData, dropPod, transform.position, transform.forward, m_SpawnPoints, callback, bAutoRemoveTeam);// 调用 LevelTeamManager 生成队伍
        else
            LevelTeamManager.Instance.SpawnTeamInst(teamData, transform.position, transform.forward, m_SpawnPoints, callback, bAutoRemoveTeam);// 调用 LevelTeamManager 生成队伍
    }

    //---------------------------------------------
    // Spawn 方法：生成队伍
    //---------------------------------------------
    public AITeam SpawnInst(DataAssetTeam teamData, bool bAutoRemoveTeam = true)
    {
        AITeam team = LevelTeamManager.Instance.SpawnTeamInst(teamData, transform.position, transform.forward, m_SpawnPoints, null, bAutoRemoveTeam);
        return team;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Texture2D customIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Icons/Icon_Death.Png");
        GUIContent icon = new GUIContent(customIcon);
        GUIStyle style = new GUIStyle();
        style.fixedWidth = 32;
        style.fixedHeight = 32;
        style.stretchWidth = false;
        style.stretchHeight = false;

        Vector3 worldPos2 = transform.position + Vector3.up * 1.0f;
        Vector2 guiPos = HandleUtility.WorldToGUIPoint(worldPos2);

        Handles.BeginGUI();
        GUI.Label(new Rect(guiPos.x - 8, guiPos.y - 8, 16, 16), icon, style);
        Handles.EndGUI();

        Gizmos.color = Color.yellow;
        for (int i = 0; i < m_SpawnPoints.Count; i++)
        {
            Vector3 worldPos = transform.TransformPoint(m_SpawnPoints[i]);
            Gizmos.DrawWireSphere(worldPos, 0.3f);

            Gizmos.color = Color.yellow;
            Gizmos.DrawCube(worldPos, Vector3.one * 0.1f);
        }

        // Add this block to show the transform name
        GUIStyle nameStyle = new GUIStyle();
        nameStyle.normal.textColor = Color.white;
        nameStyle.fontStyle = FontStyle.Bold;
        nameStyle.alignment = TextAnchor.MiddleCenter;
        Handles.Label(transform.position + Vector3.up * 2.8f, transform.name, nameStyle);
    }
#endif
}