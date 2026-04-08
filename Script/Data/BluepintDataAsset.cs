using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// BlueprintDataAsset
//-----------------------------------
[CreateAssetMenu(menuName = "ScriptableObjects/Workshop/BlueprintDataAsset")]
public class BlueprintDataAsset : ScriptableObject
{
    [Header("ID")]
    public string m_BlueprintGuid;
    public string m_TargetRecipeGuid;
}
