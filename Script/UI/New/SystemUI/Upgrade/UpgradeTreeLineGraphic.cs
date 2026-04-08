using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//-----------------------------------
// UpgradeTreeLineGraphic
//-----------------------------------
public class UpgradeTreeLineGraphic : MaskableGraphic
{
    [System.Serializable]
    public struct Segment
    {
        public Vector2 m_A;
        public Vector2 m_B;
        public Color32 m_Color;
    }

    [SerializeField] private float m_Thickness = 6f;

    private readonly List<Segment> m_Segments = new List<Segment>(256);

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    public void SetSegments(List<Segment> segments)
    {
        m_Segments.Clear();

        if (segments != null)
        {
            int count = segments.Count;
            for (int i = 0; i < count; i++)
                m_Segments.Add(segments[i]);
        }

        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        int count = m_Segments.Count;
        for (int i = 0; i < count; i++)
        {
            AddSegment(vh, m_Segments[i]);
        }
    }

    private void AddSegment(VertexHelper vh, Segment seg)
    {
        Vector2 dir = seg.m_B - seg.m_A;
        if (dir.sqrMagnitude <= 0.0001f)
            return;

        dir.Normalize();
        Vector2 normal = new Vector2(-dir.y, dir.x) * (m_Thickness * 0.5f);

        int startIndex = vh.currentVertCount;

        UIVertex v = UIVertex.simpleVert;
        v.color = seg.m_Color;

        v.position = seg.m_A - normal;
        vh.AddVert(v);

        v.position = seg.m_A + normal;
        vh.AddVert(v);

        v.position = seg.m_B + normal;
        vh.AddVert(v);

        v.position = seg.m_B - normal;
        vh.AddVert(v);

        vh.AddTriangle(startIndex + 0, startIndex + 1, startIndex + 2);
        vh.AddTriangle(startIndex + 0, startIndex + 2, startIndex + 3);
    }
}