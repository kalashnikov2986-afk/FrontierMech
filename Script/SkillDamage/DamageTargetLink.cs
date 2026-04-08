using System.Collections.Generic;
using UnityEngine;
//-----------------------------------
//  伤害体关联器,众多分散的碰撞体管理到一个DamageTarget上作为伤害计算
//----------------------------------
public class DamageTargetLink : MonoBehaviour
{
    public DamageTarget m_DamageTarget;
    public Collider m_Collider;
}