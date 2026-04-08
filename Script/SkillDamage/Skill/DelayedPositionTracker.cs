using System.Collections.Generic;
using UnityEngine;
public class DelayedPositionTracker
{
    private List<Vector3> m_Positions = new List<Vector3>();
    private float m_Interval;
    private int m_MaxCount;
    private float m_Timer = 0f;
    private Transform m_Target;

    public void Init(Transform target, float totalDuration = 2.0f, float interval = 0.1f)
    {
        m_Target = target;
        m_Interval = interval;
        m_MaxCount = Mathf.CeilToInt(totalDuration / m_Interval);
        m_Positions.Clear();
        m_Positions.Capacity = m_MaxCount;
    }
    public void Reset()
    {
        m_Target = null;
        m_Interval = 0.1f;
        m_MaxCount = Mathf.CeilToInt(2.0f / m_Interval);
        m_Positions.Clear();
        m_Positions.Capacity = m_MaxCount;
    }

    public void Update(float deltaTime)
    {
        m_Timer += deltaTime;
        if (m_Timer >= m_Interval)
        {
            m_Timer -= m_Interval;
            if(m_Target != null)
            {
                m_Positions.Add(m_Target.position);
                if (m_Positions.Count > m_MaxCount)
                {
                    m_Positions.RemoveAt(0); // maintain max count
                }
            }
        }
    }

    public Vector3 GetDelayedPosition(float delay)
    {
        if (m_Positions.Count == 0) return m_Target.position;

        int index = Mathf.Clamp(m_Positions.Count - 1 - Mathf.FloorToInt(delay / m_Interval), 0, m_Positions.Count - 1);
        return m_Positions[index];
    }
    public Vector3 PredictFuturePosition(float futureTime)
    {
        int count = m_Positions.Count;
        if (count < 2) return m_Target.position;

        Vector3 latest = m_Positions[count - 1];
        Vector3 previous = m_Positions[count - 2];

        // Velocity = (delta pos) / (delta time)
        Vector3 velocity = (latest - previous) / m_Interval;

        // Future position = latest + velocity * future time
        return latest + velocity * futureTime;
    }
}