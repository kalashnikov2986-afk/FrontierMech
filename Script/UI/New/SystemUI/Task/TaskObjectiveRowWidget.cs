//-----------------------------------
// TaskObjectiveRowWidget
//-----------------------------------
using TMPro;
using UnityEngine;

public class TaskObjectiveRowWidget : MonoBehaviour
{
    [SerializeField]
    private GameObject m_Root;

    [SerializeField]
    private TextMeshProUGUI m_Text;

    public void Bind(string text)
    {
        if (m_Root != null)
            m_Root.SetActive(true);

        if (m_Text != null)
            m_Text.text = text;
    }

    public void Hide()
    {
        if (m_Root != null)
            m_Root.SetActive(false);
    }
}