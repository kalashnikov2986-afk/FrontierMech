using UnityEngine;

public class AnimatorSwitcher : MonoBehaviour
{
    public enum AnimatorType
    {
        None = -1,
        NPC,
        FPS,
        TPS,
    }
    [SerializeField]
    protected RuntimeAnimatorController m_NPCAnimator;
    [SerializeField]
    protected RuntimeAnimatorController m_FPSAnimator;
    [SerializeField]
    protected RuntimeAnimatorController m_TPSAnimator;
    [SerializeField]
    protected Animator m_Animator;
    private AnimatorType m_AnimatorType = AnimatorType.None;

    private void Awake()
    {
        Debug.Assert(m_Animator != null);
    }
    protected void Start()
    {
        Switch(AnimatorType.NPC);
    }
    public void Switch(AnimatorType type)
    {
        if(m_AnimatorType != type)
        {
            if (type == AnimatorType.NPC)
            {
                m_Animator.runtimeAnimatorController = m_NPCAnimator;
            }
            else if(type == AnimatorType.FPS)
            {
                m_Animator.runtimeAnimatorController = m_FPSAnimator;
            }
            else
            {
                m_Animator.runtimeAnimatorController = m_TPSAnimator;
            }
            m_AnimatorType = type;
        }
    }
    public Animator GetAnimator()
    {
        return m_Animator;
    }
}