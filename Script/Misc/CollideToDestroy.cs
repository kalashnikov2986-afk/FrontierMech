using System;
using UnityEngine;
//-----------------------------------
//可被碰撞摧毁物体
//---------------------------------
public class CollideToDestroy : MonoBehaviour
{
    public Rigidbody m_Rigidbody;  // Drag the Rigidbody component here
    public float m_TorqueForce = 500f;  // Customize this to control how fast the tree rotates and falls
    public float m_DisappearDelay = 3f;  // How long until the tree disappears
    [SerializeField]
    private FeedbackPlayer m_FalldownFeedback;
    private bool m_Fallen = false;
    private bool m_bCollide = false;
    [SerializeField]
    private bool m_bFall = true;
    void Start()
    {
        if (m_Rigidbody != null)
        {
            if(m_bFall)
                m_Rigidbody.isKinematic = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Transform otherObj = null;
        bool bUseForward = false;
        if(other.CompareTag("Player") || other.CompareTag("Boss"))
        {
            bUseForward = false;
            otherObj = other.transform;
        }
        else if(other.CompareTag("Bullet"))
        {
            bUseForward = true;
            ProjectileBase bullet = other.GetComponent<ProjectileBase>();
            if(bullet && bullet.m_Params.m_BulletDamageType == GameConstants.BulletDamageType.Explosion)
                otherObj = other.transform;
        }
        if (otherObj && !m_Fallen)  // Ensure it's the player that enters the trigger
        {
            Vector3 torqueDirection = (transform.position - otherObj.position).normalized;
            if (bUseForward)
                torqueDirection = otherObj.forward;
            Push(torqueDirection);
        }
    }

    public void Push(Vector3 torqueDirection)
    {
        if(!m_Fallen)
        {
            Vector3 rotatedTorqueDirection = new Vector3(torqueDirection.z, 0, -torqueDirection.x);
            m_Fallen = true;
            m_Rigidbody.isKinematic = false;

            m_Rigidbody.AddTorque(rotatedTorqueDirection * m_TorqueForce, ForceMode.Impulse);

            Invoke("DisappearTree", m_DisappearDelay);
            m_FalldownFeedback?.PlayFeedback(new FeedbackParam());
        }
    }

    public void OnCollide()
    {
        if (!m_bCollide)
        {
            m_bCollide = true;
            Invoke("DisappearTree", m_DisappearDelay);
            m_FalldownFeedback?.PlayFeedback(new FeedbackParam());
        }
    }

    // Function to destroy the tree after it falls
    void DisappearTree()
    {
        Destroy(gameObject);  // Destroys the tree GameObject after delay
    }

    public void OnCollideWithUnit(UnitCore uc)
    {
        Transform otherObj = null;
        bool bUseForward = false;
        GameObject other = uc.gameObject;
        if (other.CompareTag("Player") || other.CompareTag("Boss"))
        {
            bUseForward = false;
            otherObj = other.transform;
        }
        if (otherObj && !m_Fallen && !m_bCollide)  // Ensure it's the player that enters the trigger
        {
            if (m_bFall)
            {
                Vector3 torqueDirection = (transform.position - otherObj.position).normalized;
                if (bUseForward)
                    torqueDirection = otherObj.forward;
                Push(torqueDirection);
            }
            else
            {
                OnCollide();
            }
        }
    }
}
