using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InitActive : MonoBehaviour
{
    [SerializeField] List<GameObject> m_Actives = new List<GameObject>();
    [SerializeField] List<GameObject> m_Inactives = new List<GameObject>();
    private void Awake()
    {
        for(int i = 0; i < m_Actives.Count; i++)
        {
            m_Actives[i].SetActive(true);
            //CanvasGroup gc = m_Actives[i].GetComponent<CanvasGroup>();
            //if(gc != null)
            //    gc.alpha = 0;
        }
        for (int i = 0; i < m_Inactives.Count; i++)
        {
            CanvasGroup gc = m_Inactives[i].GetComponent<CanvasGroup>();
            if (gc != null)
                gc.alpha = 0;
            m_Inactives[i].SetActive(false);
        }
    }
}
