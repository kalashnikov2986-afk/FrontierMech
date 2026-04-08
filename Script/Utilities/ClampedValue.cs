
using UnityEngine;

[System.Serializable]
public struct ClampedValue
{
    [SerializeField] private float m_Max;
    [SerializeField] private float m_Min;
    [SerializeField] private float m_Cur;

    public float Max
    {
        get => m_Max;
        set
        {
            m_Max = value;
            m_Cur = Mathf.Clamp(m_Cur, m_Min, m_Max);
        }
    }

    public float Min
    {
        get => m_Min;
        set
        {
            m_Min = value;
            m_Cur = Mathf.Clamp(m_Cur, m_Min, m_Max);
        }
    }

    public float Cur
    {
        get => m_Cur;
        set => m_Cur = Mathf.Clamp(value, m_Min, m_Max);
    }

    public ClampedValue(float min, float max, float current)
    {
        m_Min = min;
        m_Max = Mathf.Max(min, max); // Ensure max is not less than min.
        m_Cur = Mathf.Clamp(current, m_Min, m_Max);
    }

    public float Rate
    {
        get => m_Max == 0? 0:m_Cur / m_Max;
    }
}