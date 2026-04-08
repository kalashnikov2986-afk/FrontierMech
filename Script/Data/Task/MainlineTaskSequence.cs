//-----------------------------------
// MainlineTaskSequenceAsset
//-----------------------------------
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MainlineTaskSequence", menuName = "ScriptableObjects/Task/MainlineTaskSequence")]
public class MainlineTaskSequence : ScriptableObject
{
    public List<DataAssetTask> m_Mainline = new List<DataAssetTask>();
}