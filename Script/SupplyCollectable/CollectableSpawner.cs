/*
using System.Collections.Generic;
using UnityEngine;
//-----------------------------------
//±¦ÏäµôÂäÎïÉú³ÉÆ÷
//---------------------------------
public class CollectableSpawner : MonoBehaviour
{
    public void DoSpawn()
    {
        List<CollectableItemBase> cols = LevelCombatLevelManager.Instance.GenerateCollectables();
        for(int i = 0; i < cols.Count; i++)
        {
            CollectableItemBase col = cols[i];
            if (col != null)
            {
                col.transform.position = transform.position;
                ChestScatterObject cso = col.GetComponent<ChestScatterObject>();
                if (cso)
                {
                    cso.ScatterSelf();
                }
            }
        }
    }
}
*/