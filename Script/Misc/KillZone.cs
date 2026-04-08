//-----------------------------------
// KillZone
// - 放在地底或地图边界
// - 任何进入的物体若挂有 GenericObjectHandle → 走对象池回收
//-----------------------------------
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class KillZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        GameObject go = other.attachedRigidbody ? other.attachedRigidbody.gameObject : other.gameObject;

        //--- 1) UnitCore
        if ((go.gameObject.layer & (int)GameConstants.UnitLayerMask) != 0)
        {
            go.GetComponent<UnitCore>()?.GetBasicSystem().Dead(false, true);
            return;
        }
        //--- 2) 对象池项（通用 Item / Bullet）
        GenericObjectHandle pooled = go.GetComponentInParent<GenericObjectHandle>();
        if (pooled != null)
        {
            GenericPoolingManager.Instance.RecycleItem(pooled);
            return;
        }

        //--- 3) 其它类型（纯模型/特效等）视需要 Destroy
        //Destroy(go);
    }
}
