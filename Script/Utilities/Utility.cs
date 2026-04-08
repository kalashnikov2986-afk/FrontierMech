using FluffyUnderware.Curvy;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class Utility
{
    private static int ignoreRaycast = ~(1 << LayerMask.NameToLayer("Ignore Raycast"));

    public static bool ContainsTransform(Transform target, Transform parent)
    {
        if (target == null)
        {
            return false;
        }
        if (target.Equals(parent))
        {
            return true;
        }
        return ContainsTransform(target.parent, parent);
    }

    public static bool CanSeeObject(Vector3 spotterPos, Vector3 targetPos, float viewDistance)
    {
        Vector3 spotterEye = spotterPos;
        Vector3 targetEye = targetPos;
        Vector3 directionToTarget = (targetEye - spotterEye).normalized;
        float distanceToTarget = Vector3.Distance(spotterEye, targetEye);
        if (viewDistance > 0 && distanceToTarget > viewDistance)
            return false;
        if (!Physics.Raycast(spotterEye, directionToTarget, distanceToTarget, GameConstants.ObstacleLayerMask))
        {
            return true;
        }
        return false;

    }
    public static float GetLocalPitch(Quaternion rotation)
    {
        return NormalizeAnglePitch(rotation.eulerAngles.x);
    }

    // Helper to normalize any angle to [-180, 180] degrees
    public static float NormalizeAnglePitch(float angle)
    {
        angle %= 360f;
        if (angle > 180f)
            angle -= 360f;
        return angle;
    }
    /*
    public static bool CanSeeTarget(UnitCore src, UnitCore target, bool bUseViewAngle, float seeDistance)
    {
        var distance = (src.transform.position - target.transform.position).magnitude;
        if (distance >= seeDistance)
        {
            return false;
        }
        Vector3 Dir = target.GetAIVisual().position - src.GetAIVisual().position;
        float eyeDistance = Dir.magnitude;
        Dir.Normalize();

        RaycastHit[] hits = Physics.RaycastAll(src.GetAIVisual().position, Dir, eyeDistance, GameConstants.AIVisualMask, QueryTriggerInteraction.Collide);
        for (int i = 0; i < hits.Length; ++i)
        {
            if (hits[i].transform.tag == src.transform.tag)
            {
                continue;
            }
            if (ContainsTransform(target.transform, hits[i].transform))
            {
                if (!bUseViewAngle)
                {
                    return true;
                }
                else if (bUseViewAngle && Vector3.Angle(src.transform.forward, target.transform.position - src.transform.position) <= GameConstants.UnitViewAngle)
                {
                    return true; // return the target object meaning it is within sight
                }
            }
            else
            {
                return false;
            }
        }
        if (hits.Length == 0 && VRManager.Instance.GetCurVRSystem() != null)
        {
            if (target == VRManager.Instance.GetCurVRSystem().GetUnitCore())
            {
                if (!bUseViewAngle)
                {
                    return true;
                }
                else if (bUseViewAngle && Vector3.Angle(src.transform.forward, target.transform.position - src.transform.position) <= GameConstants.UnitViewAngle)
                {
                    return true; // return the target object meaning it is within sight
                }
            }
        }
        return false;
    }
    */
    public static T FindComponentInParents<T>(Transform child, int maxLevel) where T : Component
    {
        int currentLevel = 0;

        Transform currentTransform = child;

        while (currentTransform != null && currentLevel < maxLevel)
        {
            T component = currentTransform.GetComponent<T>();
            if (component != null)
            {
                return component;
            }

            currentTransform = currentTransform.parent;
            currentLevel++;
        }

        return null; // Return null if the component is not found within 10 levels
    }

    public static List<GameObject> FindObjectsWithTag(this Transform parent, string tag)
    {
        List<GameObject> taggedGameObjects = new List<GameObject>();

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.tag == tag)
            {
                taggedGameObjects.Add(child.gameObject);
            }
            if (child.childCount > 0)
            {
                taggedGameObjects.AddRange(FindObjectsWithTag(child, tag));
            }
        }
        return taggedGameObjects;
    }

    public static Transform FindDeepChild(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName)
                return child;

            Transform found = FindDeepChild(child, childName);
            if (found != null)
                return found;
        }
        return null;
    }

    public static float CheckGroundHeight(Vector3 Pos)
    {
        RaycastHit hit;
        if (Physics.Raycast(Pos + new Vector3(0, 10f, 0), Vector3.down, out hit, Mathf.Infinity, GameConstants.ObstacleLayerMask | GameConstants.GroundLayerMask))
        {
            return hit.point.y;
        }
        return float.NegativeInfinity;
    }

    public static Quaternion AlignUpwardWithDirection(Vector3 dir)
    {
        dir.Normalize();
        Vector3 forward;
        if (Mathf.Abs(Vector3.Dot(dir, Vector3.up)) < 0.999)
            forward = Vector3.Cross(dir, Vector3.right).normalized;
        else
            forward = Vector3.Cross(dir, Vector3.forward).normalized;
        return Quaternion.LookRotation(forward, dir);
    }

    public static void AlignUpwardWithDirection(Transform transform, Vector3 targetUp)
    {
        // Normalize the target direction to ensure it's a unit vector
        targetUp.Normalize();

        // Get the local x-axis of the transform
        Vector3 localXAxis = transform.right;

        // Project the targetUp vector onto the plane defined by the transform's x-axis
        Vector3 projectedUp = Vector3.ProjectOnPlane(targetUp, localXAxis).normalized;

        // Check if the projection gives a zero vector (which can happen if targetUp is parallel to the x-axis)
        if (projectedUp.sqrMagnitude < 0.0001f)
        {
            // If the target direction is aligned or opposite to the local x-axis, we cannot align the local y-axis to it by rotating around the x-axis
            return; // Optional: handle this edge case if needed
        }

        // Calculate the rotation needed from the current local y-axis to the projected direction
        Quaternion fromToRotation = Quaternion.FromToRotation(transform.up, projectedUp);

        // Apply the calculated rotation
        transform.rotation = fromToRotation * transform.rotation;
    }
    public static void AlignBackwardWithDirection(Transform transform, Vector3 targetDirection)
    {
        // Normalize the target direction to ensure it's a unit vector
        targetDirection.Normalize();

        // Get the local x-axis of the transform
        Vector3 localXAxis = transform.right;

        // Project the targetDirection vector onto the plane defined by the transform's x-axis
        Vector3 projectedBackward = Vector3.ProjectOnPlane(-targetDirection, localXAxis).normalized;

        // Check if the projection gives a zero vector (which can happen if targetDirection is parallel to the x-axis)
        if (projectedBackward.sqrMagnitude < 0.0001f)
        {
            // If the target direction is aligned or opposite to the local x-axis, we cannot align the local -z-axis to it by rotating around the x-axis
            return; // Optional: handle this edge case if needed
        }

        // Calculate the rotation needed from the current local backward direction (-transform.forward) to the projected direction
        Quaternion fromToRotation = Quaternion.FromToRotation(-transform.forward, projectedBackward);

        // Apply the calculated rotation
        transform.rotation = fromToRotation * transform.rotation;
    }

    public static Vector3 RandomnessToDirection(Vector3 dir, float randomnessStrength)
    {
        // Generate a random vector with components in the range [-1, 1]
        Vector3 randomVector = new Vector3(
            UnityEngine.Random.Range(-1f, 1f),
            UnityEngine.Random.Range(-1f, 1f),
            UnityEngine.Random.Range(-1f, 1f)
        );

        // Scale the random vector by the desired strength of randomness
        randomVector *= randomnessStrength;

        // Add the random vector to the original direction
        Vector3 newDir = dir + randomVector;

        // Normalize the result to ensure it remains a unit vector
        return newDir.normalized;
    }

    public static Vector3 RandomnessToPosition(Vector3 originalPosition, Vector3 maxOffset)
    {
        // Generate random offsets for each axis, assuming symmetry around the original position
        Vector3 randomOffset = new Vector3(
            UnityEngine.Random.Range(-maxOffset.x, maxOffset.x),
            UnityEngine.Random.Range(-maxOffset.y, maxOffset.y),
            UnityEngine.Random.Range(-maxOffset.z, maxOffset.z)
        );

        // Add the random offsets to the original position
        return originalPosition + randomOffset;
    }

    public static Vector3 NormalizeEulerAngles(Vector3 eulerAngles)
    {
        // Normalize each component to be within the range of (-180, 180]
        eulerAngles.x = NormalizeAngle(eulerAngles.x);
        eulerAngles.y = NormalizeAngle(eulerAngles.y);
        eulerAngles.z = NormalizeAngle(eulerAngles.z);
        return eulerAngles;
    }

    public static float NormalizeAngle(float angle)
    {
        // Adjust the angle to be within the range of (-180, 180]
        angle = angle % 360; // Use modulus to loop the angle within a full circle
        if (angle > 180)
            angle -= 360; // If the angle is in the upper half circle, shift it into the lower half
        else if (angle <= -180)
            angle += 360; // Optional: Adjust for negative rotations if needed
        return angle;
    }

    public static List<Vector3> GetReachablePositions(Vector3 targetPosition, float distance, float targetheight)
    {
        List<Vector3> reachablePositions = new List<Vector3>();
        NavMeshHit hit;

        // Sample positions around the player within the given distance
        for (int angle = 0; angle < 360; angle += 60)
        {
            Vector3 direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;
            Vector3 possiblePos = targetPosition + direction * distance;
            if (NavMesh.SamplePosition(possiblePos, out hit, distance, NavMesh.AllAreas))
            {
                reachablePositions.Add(hit.position);
            }
        }

        return reachablePositions;
    }

    public static float GetPathDistance(Vector3 startPoint, Vector3 endPoint)
    {
        return PlaneDistance(startPoint, endPoint);
        /*NavMeshPath path = new NavMeshPath();
        if (NavMesh.CalculatePath(startPoint, endPoint, NavMesh.AllAreas, path))
        {
            if(path.status != NavMeshPathStatus.PathComplete)
            {
                return float.MaxValue; // Return a large value if the path could not be calculated
            }
            return CalculatePathLength(path);
        }
        return float.MaxValue; // Return a large value if the path could not be calculated*/
    }

    private static float CalculatePathLength(NavMeshPath path)
    {
        float length = 0.0f;

        if (path.corners.Length < 2)
        {
            return length;
        }

        for (int i = 0; i < path.corners.Length - 1; i++)
        {
            length += Vector3.Distance(path.corners[i], path.corners[i + 1]);
        }

        return length;
    }

    public static Vector3 GetGroundNavPos(Vector3 pos, Vector3 defaultPos, float height = GameConstants.GetGroundPosDistance)
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(pos, out hit, height, NavMesh.AllAreas))
        {
            //Debug.Log("GetGroundPos1");
            return hit.position;
        }
        else
        {
            //Debug.Log("GetGroundPos2");
            return defaultPos;
        }
    }
    public static Vector3 GetGroundPosCompound(Vector3 pos, Vector3 defaultPos)
    {
        Ray ray = new Ray(pos + Vector3.up * 500.0f, Vector3.down);
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, GameConstants.ObstacleLayerMask))
        {
            if (hit.collider.gameObject.layer == GameConstants.GroundLayerIndex)
            {
                NavMeshHit hitNav;
                if (NavMesh.SamplePosition(hit.point, out hitNav, 1.0f, NavMesh.AllAreas))
                {
                    //Debug.Log("GetGroundPos1");
                    return hitNav.position;
                }
            }
        }
        return defaultPos;
    }
    public static Vector3 GetGroundPosRaycast(Vector3 pos, Vector3 defaultPos)
    {
        // Raycast from sky to ground
        Ray ray = new Ray(pos + Vector3.up * 500.0f, Vector3.down);
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, GameConstants.ObstacleLayerMask))
        {
            if (hit.collider.gameObject.layer == GameConstants.GroundLayerIndex)
            {
                return hit.point;
            }
        }
        return defaultPos;
    }

    public static Vector3 GetGroundPosRaycastEditor(Vector3 pos, Vector3 defaultPos)
    {
        // Raycast from sky to ground
        Ray ray = new Ray(pos + Vector3.up * 500.0f, Vector3.down);


        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, 1 << LayerMask.NameToLayer("Ground") | 1 << LayerMask.NameToLayer("Obstacle")))
        {
            if (hit.collider.gameObject.layer == LayerMask.NameToLayer("Ground"))
            {
                return hit.point;
            }
        }
        return defaultPos;
    }

    public static Vector3 RandomPos(Vector3 pos, float range)
    {
        return pos + new Vector3(
            UnityEngine.Random.Range(-range, range),
            0,
            UnityEngine.Random.Range(-range, range)
        );
    }

    public static bool IsFacingTarget(Transform node, DamageTarget dt, float allowedAngle)
    {
        if (dt == null)
            return false;
        Vector3 targetDirection = PlaneDirectionAtoB3D(node.position, dt.transform.position);
        Vector3 forward = node.forward;
        forward.y = 0;
        forward.Normalize();
        float angle = Vector3.SignedAngle(forward, targetDirection, Vector3.up);
        if (Mathf.Abs(angle) <= allowedAngle)
        {
            return true;
        }
        return false;
    }

    public static float PlaneDistance(Vector3 A, Vector3 B)
    {
        A.y = B.y;
        return Vector3.Distance(A, B);
    }
    public static Vector3 PlaneDirection(Vector3 dir)
    {
        dir.y = 0;
        dir.Normalize();
        return new Vector3(dir.x, 0, dir.z);
    }
    /*
    public static Vector2 PlaneDirectionAtoB(Vector3 A, Vector3 B)
    {
        Vector3 dir = B - A;
        dir.y = 0;
        dir.Normalize();
        return new Vector2(dir.x, dir.z);
    }
    */
    public static Vector3 PlaneDirectionAtoB3D(Vector3 A, Vector3 B)
    {
        Vector3 dir = B - A;
        dir.y = 0;
        dir.Normalize();
        return dir;
    }
    public static int GetSquareRowNumber(int totalCount)
    {
        return (int)Mathf.Ceil(Mathf.Sqrt(totalCount));
    }

    public static Vector3 GetValidPosition(Vector3 pos)
    {
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, GameConstants.SampleDistance, NavMesh.AllAreas))
        {
            return hit.position;
        }
        return pos;
    }
    public static Vector3 GetRandomUnitVectorXZ()
    {
        // Generate a random angle in radians between 0 and 2 * PI
        float randomAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

        // Calculate the X and Z components using cosine and sine
        float x = Mathf.Cos(randomAngle);
        float z = Mathf.Sin(randomAngle);

        // Return the unit vector in the XZ plane
        return new Vector3(x, 0f, z);
    }

    public static void SetLayerRecursively(GameObject parent, int layer)
    {
        // Set the layer of the parent object
        parent.layer = layer;

        // Recursively set the layer of all children
        foreach (Transform child in parent.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }
    public static bool IsTargetVisible(Vector3 spotter, Vector3 target)
    {
        Vector3 spotterEye = spotter;
        Vector3 targetPoint = target;

        Vector3 dirToTarget = targetPoint - spotterEye;
        float distToTarget = dirToTarget.magnitude;

        // —— 3. 射线遮挡检测 ——
        dirToTarget.Normalize();
        bool blocked = Physics.Raycast(
            spotterEye,                 // 射线起点
            dirToTarget,                // 方向
            distToTarget,               // 射程
            GameConstants.ObstacleLayerMask, // 只检测可能挡视线的层
            QueryTriggerInteraction.Ignore   // 忽略触发器碰撞体
        );

        return !blocked; // 没挡住 => 可见
    }

    public static float RaycastGroundDistance(Vector3 position, Vector3 forward, LayerMask layerMask)
    {
        RaycastHit hit;
        if (Physics.Raycast(position, forward, out hit, float.PositiveInfinity, layerMask))
        {
            return hit.distance;
        }
        return 1.0f;
    }
    // 从 spline 上按距离获取位置和朝向
    public static bool TryGetTransformAtDistance(
    CurvySpline spline,
    float distance,
    out Vector3 position,
    out Quaternion rotation,
    bool removeRoll = false,
    Vector3? worldUpOverride = null)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        if (spline == null)
            return false;

        float length = spline.Length;
        if (length <= 0f || distance < 0f || distance > length)
            return false;

        float tf = spline.DistanceToTF(distance);
        if (float.IsNaN(tf))
            return false;

        position = spline.Interpolate(tf, Space.World);

        Quaternion rawRot = spline.GetOrientationFast(tf, false, Space.World);

        if (!removeRoll)
        {
            rotation = rawRot;
            return true;
        }

        Vector3 worldUp = worldUpOverride ?? Vector3.up;

        Vector3 forward = rawRot * Vector3.forward;

        // 极端情况：forward 几乎平行 worldUp，会导致 LookRotation 不稳定
        if (Vector3.Cross(forward, worldUp).sqrMagnitude < 1e-8f)
        {
            rotation = rawRot; // 或者给一个兜底 yaw
            return true;
        }

        // 保留 forward（含pitch），强制 up=worldUp => 去掉 roll
        rotation = Quaternion.LookRotation(forward, worldUp);
        return true;
    }

    //-----------------------------------
    // 单点版本（使用世界Up）
    //-----------------------------------
    public static Vector3 LocalToWorld(
        Vector3 local,
        Vector3 centerPt,
        Vector3 dir)
    {
        Vector3 fwd = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.forward;
        Vector3 up = Vector3.up;

        if (Mathf.Abs(Vector3.Dot(fwd, up)) > 0.999f)
        {
            Vector3 alt = Mathf.Abs(fwd.x) < 0.9f ? Vector3.right : Vector3.forward;
            up = Vector3.Normalize(Vector3.Cross(Vector3.Cross(alt, fwd), fwd));
        }

        Quaternion rot = Quaternion.LookRotation(fwd, up);
        return centerPt + rot * local;
    }
    public static bool CanDamage(GameConstants.Side attackerSide, DamageTarget dt)
    {
        if (dt == null) return false;
        if (dt.IsDestroyed()) return false;

        GameConstants.Side targetSide = GameConstants.Side.Neutral;
        if (dt.GetUnitCore() != null)
            targetSide = dt.GetUnitCore().GetBasicSystem().GetSide();
        if(attackerSide != GameConstants.Side.Neutral && attackerSide != targetSide)
        {
            return true;
        }
        else if(attackerSide == GameConstants.Side.Neutral && attackerSide == targetSide)
        {
            return true;
        }
        return false;
    }

    public static DamageTarget GetVailideDamageTargetFromGameObject(GameConstants.Side attackerSide, GameObject other)
    {
        DamageTarget dt = other.GetComponent<DamageTarget>();
        DamageTargetLink dtl = other.GetComponent<DamageTargetLink>();
        if (dt == null && dtl != null)
            dt = dtl.m_DamageTarget;
        if (CanDamage(attackerSide, dt))
        {
            return dt;
        }
        return null;
    }

    public static void GetCardinalAnimXY(Vector3 dashDir, out float speedX, out float speedY)
    {
        const float kCardEps = 1e-4f;
        float absX = Mathf.Abs(dashDir.x);
        float absZ = Mathf.Abs(dashDir.z);

        if (absX >= absZ)
        {
            speedX = (absX > kCardEps) ? (dashDir.x >= 0f ? 1f : -1f) : 0f;
            speedY = 0f;
        }
        else
        {
            speedY = (absZ > kCardEps) ? (dashDir.z >= 0f ? 1f : -1f) : 0f;
            speedX = 0f;
        }
    }
    public static void GetRelativeCardinalAnimXY(
        Vector3 worldDir, Transform reference,
        out float speedX, out float speedY)
    {
        const float kEps = 1e-4f;

        // 只看水平
        worldDir.y = 0f;
        float mag = worldDir.magnitude;
        if (mag < kEps || reference == null)
        {
            speedX = 0f; speedY = 0f;
            return;
        }
        worldDir /= mag;

        // 参考“前/右”只取 Yaw
        Vector3 refFwd = reference.forward;
        refFwd.y = 0f;
        if (refFwd.sqrMagnitude < kEps) refFwd = Vector3.forward;
        refFwd.Normalize();

        Vector3 refRight = Vector3.Cross(Vector3.up, refFwd).normalized;

        // 投影到本地坐标轴
        float x = Vector3.Dot(worldDir, refRight); // 右为正
        float y = Vector3.Dot(worldDir, refFwd);   // 前为正

        // 选绝对值更大的轴，离散到 ±1 / 0
        if (Mathf.Abs(x) >= Mathf.Abs(y))
        {
            speedX = (x >= 0f) ? 1f : -1f;
            speedY = 0f;
        }
        else
        {
            speedY = (y >= 0f) ? 1f : -1f;
            speedX = 0f;
        }
    }
    public static int GenerateSeedFromGuid()
    {
        Guid guid = Guid.NewGuid();
        int seed = guid.GetHashCode();

        // 避免极小概率得到 0，顺便处理一下
        if (seed == 0)
        {
            seed = 1;
        }

        return seed;
    }


}
[Serializable]
public struct IntRange
{
    public int m_Min;
    public int m_Max;
    public IntRange(int min, int max)
    {
        m_Min = min;
        m_Max = max;
    }
    public int Clamp(int v)
    {
        if (v < m_Min) return m_Min;
        if (v > m_Max) return m_Max;
        return v;
    }
    public int Roll(System.Random rng)
    {
        int min = m_Min;
        int max = m_Max;
        if (max < min) { int tmp = min; min = max; max = tmp; }
        // Random.Next upper bound is exclusive
        return rng.Next(min, max + 1);
    }
}
