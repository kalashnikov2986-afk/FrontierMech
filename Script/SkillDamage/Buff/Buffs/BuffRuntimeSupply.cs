using System.Collections.Generic;
using UnityEngine;

public class BuffRuntimeSupply : BuffRuntimeBase
{
    private BuffSupplyEffectData m_EffectData;

    public BuffRuntimeSupply(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffSupplyEffectData;
    }
    public override void StartBuff()
    {
        base.StartBuff();

        UnitCore uc = LevelUnitManager.Instance.GetWanderMech();
        Vector3 center = uc.GetPosition();

        float radius = 15.0f; // Íâ¾¶°ë¾¶£¨Äã×Ô¼ºÌî£©
        float angle = UnityEngine.Random.value * Mathf.PI * 2.0f; // 0..2pi :contentReference[oaicite:1]{index=1}

        Vector3 dropPt = center + new Vector3(Mathf.Cos(angle), 0.0f, Mathf.Sin(angle)) * radius;
        dropPt = Utility.GetGroundNavPos(dropPt, dropPt);

        LevelCombatLevelManager.Instance.m_LevelCombatSpawn.SpawnSupplyDrop(
            m_EffectData.m_SupplyID,
            LevelCombatLevelManager.Instance.m_SupplyDropPrefab,
            dropPt,
            (supply) => { });
    }
    public override void EndBuff()
    {
        base.EndBuff();

    }
}
