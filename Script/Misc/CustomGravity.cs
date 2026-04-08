using UnityEngine;
//-----------------------------------
// 程序化重力,子弹不再使用，其他物体可用
//-----------------------------------
[RequireComponent(typeof(Rigidbody))]
public class CustomGravity : MonoBehaviour
{
    public float gravityMultiplier = 2.0f;  // Multiplier for gravity (2.0 means twice the normal gravity)

    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        Vector3 extraGravityForce = (gravityMultiplier - 1) * Physics.gravity * rb.mass;
        rb.AddForce(extraGravityForce);
    }
}
