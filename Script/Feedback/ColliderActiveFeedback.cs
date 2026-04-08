using System.Collections.Generic;
using UnityEngine;

public class ColliderActiveFeedback : FeedbackBase
{
    [Header("Direct Colliders (3D)")]
    [SerializeField]
    private List<Collider> m_EnableColliders = new List<Collider>();
    [SerializeField]
    private List<Collider> m_DisableColliders = new List<Collider>();

    [Header("Direct Colliders (2D)")]
    [SerializeField]
    private List<Collider2D> m_EnableColliders2D = new List<Collider2D>();
    [SerializeField]
    private List<Collider2D> m_DisableColliders2D = new List<Collider2D>();

    [Header("GameObjects (auto find colliders in self/children)")]
    [SerializeField]
    private List<GameObject> m_EnableTargets = new List<GameObject>();
    [SerializeField]
    private List<GameObject> m_DisableTargets = new List<GameObject>();

    [Header("Options")]
    [SerializeField]
    private bool m_bIncludeChildren = true;

    private bool m_bApplied = true;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.ColliderActiveFeedback; // 你需要在 enum 里加这一项
    }

    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;

        base.StartFeedback();

        m_bApplied = false;
        m_TimeElapsed = -m_StartDelay;
        UpdateFeedback(0f);
    }

    public override void StopFeedback()
    {
        // 这里按你的习惯可以留空
        // 如果你希望 Stop 时“回滚”，我也可以给你做一个可选的 RevertOnStop 版本
    }

    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0f || m_bApplied)
            return;

        m_bApplied = true;

        ApplyList3D(m_EnableColliders, true);
        ApplyList3D(m_DisableColliders, false);

        ApplyList2D(m_EnableColliders2D, true);
        ApplyList2D(m_DisableColliders2D, false);

        ApplyTargets(m_EnableTargets, true, m_bIncludeChildren);
        ApplyTargets(m_DisableTargets, false, m_bIncludeChildren);
    }

    //-----------------------------------
    // Helpers
    //-----------------------------------

    private void ApplyList3D(List<Collider> list, bool enabled)
    {
        if (list == null)
            return;

        for (int i = 0; i < list.Count; ++i)
        {
            Collider col = list[i];
            if (col == null)
                continue;

            col.enabled = enabled;
            if (enabled == false)
            {
                ProjectileBase pt = col.GetComponent<ProjectileBase>();
                if(pt)
                {
                    pt.ClearTargets();
                }
            }
        }
        
    }

    private void ApplyList2D(List<Collider2D> list, bool enabled)
    {
        if (list == null)
            return;

        for (int i = 0; i < list.Count; ++i)
        {
            Collider2D col = list[i];
            if (col == null)
                continue;

            col.enabled = enabled;
        }
    }

    private void ApplyTargets(List<GameObject> targets, bool enabled, bool includeChildren)
    {
        if (targets == null)
            return;

        for (int i = 0; i < targets.Count; ++i)
        {
            GameObject go = targets[i];
            if (go == null)
                continue;

            if (includeChildren)
            {
                Collider[] cols = go.GetComponentsInChildren<Collider>(true);
                for (int j = 0; j < cols.Length; ++j)
                {
                    if (cols[j] != null)
                        cols[j].enabled = enabled;
                }

                Collider2D[] cols2D = go.GetComponentsInChildren<Collider2D>(true);
                for (int j = 0; j < cols2D.Length; ++j)
                {
                    if (cols2D[j] != null)
                        cols2D[j].enabled = enabled;
                }
            }
            else
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                    col.enabled = enabled;

                Collider2D col2D = go.GetComponent<Collider2D>();
                if (col2D != null)
                    col2D.enabled = enabled;
            }
        }
    }
}
