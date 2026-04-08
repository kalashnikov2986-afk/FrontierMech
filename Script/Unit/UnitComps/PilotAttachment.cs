using System.Collections.Generic;
using UnityEngine;

public class PilotAttachment : MonoBehaviour
{
    [Header("腰部瞄准点")]
    public Transform m_AimingPoint;

    [Header("腰部瞄准虚拟点")]
    public Transform m_AimingVirtualNode;

    [Header("LeftHandIK")]
    public Transform m_LeftHandIK;
    [Header("RightHandIK")]
    public Transform m_RightHandIK;
}
