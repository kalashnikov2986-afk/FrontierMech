using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DataAssetWaveSchedule_", menuName = "ScriptableObjects/Spawn/DataAssetWaveSchedule")]
public class DataAssetWaveSchedule : GuidAssetBase
{
    // 按顺序定义每一波
    public List<WaveScheduleDataItem> m_List;

    public bool m_bLoop = false;

    // 循环间隔（只对 m_bLoop = true 时生效）
    public Vector2 m_LoopIntervalTimeRange;
}

[System.Serializable]
public class WaveScheduleDataItem
{
    public bool m_bEnable = true;
    public Vector2 m_TimeRange = new Vector2(0.5f, 1.0f);
    public GameObject m_DropPodObj;
    public GameConstants.BehaviourType m_BehaviourType = GameConstants.BehaviourType.MoveDefendPos;
    public string m_TeamDataGroupID;
    [Header("Kill Gate (per-wave)")]
    [Tooltip(
        "当【本波】剩余单位数 <= 这个数时，才允许【下一波】开始计时。\n" +
        "例如：0 = 必须清光这一波；1 = 至少打掉到只剩 1 个就可以开下一波；\n" +
        "给一个远大于本波单位数的值（例如 999）≈ 近似 TimeOnly 行为。")]
    public int m_KillGateRemainCount = 999;
}