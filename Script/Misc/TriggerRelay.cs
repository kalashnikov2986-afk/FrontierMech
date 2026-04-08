//-----------------------------------
// 挂在触发器物体上的“转发器”
//-----------------------------------
using UnityEngine;
//-----------------------------------
// 定义一个接口：中央脚本实现它来接收转发
//-----------------------------------
public interface ITriggerListener
{
    void OnAreaEnter(Collider other, Collider selfTrigger);
    void OnAreaExit(Collider other, Collider selfTrigger);
}


public class TriggerRelay : MonoBehaviour
{
    //[SerializeField] private MonoBehaviour m_Target; // Inspector 里拖拽中央脚本
    [SerializeField]
    private ObjectiveFinisherBase m_Listener;
    private Collider m_Self;

    private void Awake()
    {
        m_Self = GetComponent<Collider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        m_Listener?.OnAreaEnter(other, m_Self);
    }

    private void OnTriggerExit(Collider other)
    {
        m_Listener?.OnAreaExit(other, m_Self);
    }
}