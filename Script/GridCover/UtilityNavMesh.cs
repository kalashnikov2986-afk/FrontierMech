using UnityEngine;
using UnityEngine.AI;

public static class UtilityNavMesh
{
    // 复用一个 NavMeshPath，减少 GC（Unity 主线程使用一般没问题）
    private static NavMeshPath s_Path;
    //-----------------------------------
    // 是否存在可走通的路径
    // - areaMask：NavMesh Area Mask（不是 LayerMask）
    //-----------------------------------
    public static bool IsPathWalkable(Vector3 startPoint, Vector3 endPoint, float maxDistance, int areaMask, bool logWhenFailed = false)
    {
        NavMeshHit hitStart;
        NavMeshHit hitEnd;

        bool startOnNavMesh = NavMesh.SamplePosition(startPoint, out hitStart, maxDistance, areaMask);
        bool endOnNavMesh = NavMesh.SamplePosition(endPoint, out hitEnd, maxDistance, areaMask);

        if (!startOnNavMesh || !endOnNavMesh)
        {
            if (logWhenFailed)
            {
                Debug.Log("One or both points are not on the NavMesh.");
            }
            return false;
        }

        if (s_Path == null)
        {
            s_Path = new NavMeshPath();
        }
        else
        {
            s_Path.ClearCorners();
        }

        NavMesh.CalculatePath(hitStart.position, hitEnd.position, areaMask, s_Path);
        return s_Path.status == NavMeshPathStatus.PathComplete;
    }

    //-----------------------------------
    // 采样到 NavMesh 上的点（有时你也会用到）
    //-----------------------------------
    public static bool TrySamplePosition(Vector3 point, float maxDistance, int areaMask, out Vector3 sampledPos)
    {
        NavMeshHit hit;
        bool ok = NavMesh.SamplePosition(point, out hit, maxDistance, areaMask);
        sampledPos = ok ? hit.position : point;
        return ok;
    }
}
