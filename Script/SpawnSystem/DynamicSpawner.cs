using System;
using UnityEngine;
//-----------------------------------
//  动态生成敌人
//----------------------------------
public static class DynamicSpawner
{
    private static float s_RaycastStartHeight = 200f;
    private static float s_HeightOffset = 0.2f;
    private static float s_MaxSlopeAngle = 60f;
    private static float s_SearchRadius = 10f;

    //-----------------------------------
    // 随机生成一个队伍的空投
    //-----------------------------------
    public static void SpawnTeamDrop(
        DataAssetTeam teamData,
        GameObject dropPod,
        Vector3 pt,
        Vector3 forward,
        Action<AITeam> callback = null)
    {
        if (teamData == null || dropPod == null)
        {
            Debug.LogError("[SimpleTeamDropSpawner] 参数无效。");
            return;
        }

        // 敌对阵营 → 报告战斗
        if (teamData.m_Side == GameConstants.Side.SideB || teamData.m_Side == GameConstants.Side.SideC)
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetGamePlayPhase().ReportCombat();

        // 在中心点附近多次尝试，直到找到合法 Ground 点
        for (int i = 0; i < 8; i++) // 最多尝试 8 次
        {
            Vector3 randomOffset = RandomPointInCircleXZ(s_SearchRadius);
            Vector3 tryPos = pt + randomOffset;

            if (!RaycastDownToGround(tryPos, out RaycastHit hit))
                continue;

            // 必须是 Ground 层
            if (hit.collider.gameObject.layer != GameConstants.GroundLayerIndex)
                continue;

            // 限制坡度
            float angle = Vector3.Angle(hit.normal, Vector3.up);
            if (angle > s_MaxSlopeAngle)
                continue;

            // 最终位置和旋转
            Vector3 finalPos = hit.point + hit.normal * s_HeightOffset;
            // —— 将世界点转换为局部偏移（以 pt 为原点，forward 为前向，世界Up为上）——
            Quaternion basis = BuildBasis(forward, Vector3.up);           // 若想贴坡面，把 Vector3.up 换成 hit.normal
            Vector3 localOffset = Quaternion.Inverse(basis) * (finalPos - pt);


            // 调用管理器生成
            LevelTeamManager.Instance.SpawnTeamDrop(
                teamData,
                dropPod,
                pt,
                forward,
                new System.Collections.Generic.List<Vector3> { localOffset },
                callback);

            return;
        }

        Debug.LogWarning("[SimpleTeamDropSpawner] 找不到合适的 Ground 落点。");
    }
    private static Quaternion BuildBasis(Vector3 forward, Vector3 up)
    {
        Vector3 fwd = forward.sqrMagnitude > 1e-8f ? forward.normalized : Vector3.forward;
        Vector3 wup = up.sqrMagnitude > 1e-8f ? up.normalized : Vector3.up;

        // 避免 forward 与 up 近乎平行导致不稳定
        if (Mathf.Abs(Vector3.Dot(fwd, wup)) > 0.999f)
        {
            Vector3 alt = Mathf.Abs(fwd.x) < 0.9f ? Vector3.right : Vector3.forward;
            wup = Vector3.Normalize(Vector3.Cross(Vector3.Cross(alt, fwd), fwd));
        }
        return Quaternion.LookRotation(fwd, wup);
    }
    //-----------------------------------
    // 工具：圆内随机点
    //-----------------------------------
    private static Vector3 RandomPointInCircleXZ(float radius)
    {
        float r = radius * Mathf.Sqrt(UnityEngine.Random.value);
        float t = UnityEngine.Random.value * Mathf.PI * 2f;
        return new Vector3(r * Mathf.Cos(t), 0f, r * Mathf.Sin(t));
    }

    //-----------------------------------
    // 工具：射线贴地（只打 Ground 层）
    //-----------------------------------
    private static bool RaycastDownToGround(Vector3 aroundPos, out RaycastHit hit)
    {
        Vector3 start = new Vector3(aroundPos.x, aroundPos.y + s_RaycastStartHeight, aroundPos.z);
        return Physics.Raycast(
            start,
            Vector3.down,
            out hit,
            Mathf.Infinity,
            GameConstants.GroundLayerMask,   // 只打 Ground
            QueryTriggerInteraction.Ignore);
    }
}
