using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GridDataCollection", menuName = "ScriptableObjects/Level/GridDataCollection")]
public class GridDataCollection : ScriptableObject
{
    public List<GridData> gridDataList;
    
}

[System.Serializable]
public class GridData
{
    public Vector2Int m_GridPosition;
    public float m_Height;
    public float m_Value;
    public GridData(Vector2Int gridPos, float height, float value)
    {
        m_GridPosition = gridPos;
        m_Height = height;
        m_Value = value;
    }


    //public void SetString(string text) { m_Text = text; }
    //public string GetString() { return m_Text; }
}

public class GridDataRuntime
{
    public GridData m_GridData;
    public PawnAISystem m_Unit;
    public MapChunk m_Chunk;

    public Vector3 GetWorldNoisedPos()
    {
        if(m_Chunk)
            return m_Chunk.GetWorldWithNoiseByWorldGrid(
                new Vector2Int(m_GridData.m_GridPosition.x + m_Chunk.m_GridOffset.x, 
                m_GridData.m_GridPosition.y + m_Chunk.m_GridOffset.y),
                m_GridData.m_Height);
        else
            return LevelMapGridManager.GetWorldWithNoiseByWorldGrid(null, m_GridData.m_GridPosition, m_GridData.m_Height);
    }
}