using System;
using System.Collections.Generic;
using UnityEngine;
//-----------------------------------
//µØÍ¼¿é¼ÓÔØ´¥·¢Æ÷
//---------------------------------
public class ChunkTrigger : MonoBehaviour
{
    private bool m_Triggered = false;
    public enum ChunkType
    {
        LoadNext,
        ReleasePrivous
    }
    [SerializeField]
    private ChunkType m_ChunkType = ChunkType.LoadNext;

    [SerializeField]
    private CardinalDir m_Direction;
    [SerializeField]
    private int m_Index;
    [SerializeField]
    private MapChunk m_Chunk;
    protected void Awake()
    {
        // nothing needed here unless preload logic
    }
    private void OnTriggerEnter(Collider other)
    {
        if (m_Triggered) 
            return;

        InteractorTrigger interactor = other.GetComponent<InteractorTrigger>();
        if (interactor)
        {
            if(m_ChunkType == ChunkType.LoadNext)
            {
                m_Triggered = true;

                LevelChunkManager.Instance.LoadNextChunk(m_Chunk);
            }
            else if(m_ChunkType == ChunkType.ReleasePrivous)
            {
                m_Triggered = true;
                LevelChunkManager.Instance.RemoveChunk(m_Chunk.GetPreviousChunk());
            }
        }
    }
}
