using UnityEngine;
//-----------------------------------
//自动系统音乐音效
//-----------------------------------
public class AudioPlayer : MonoBehaviour
{
    [SerializeField] private string m_AudioName;
    [SerializeField] private bool m_bMusic;
    // Start is called before the first frame update
    void Start()
    {
        GlobalAudioManager.Instance.PlayAudioByName(m_AudioName, m_bMusic);
    }
}
