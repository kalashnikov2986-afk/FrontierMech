using UnityEngine;

public class FloatingMotion : MonoBehaviour
{
    [Header("浮动参数")]
    public float frequency = 1f;     // 浮动频率
    public float amplitude = 0.2f;   // 浮动幅度

    [Header("浮动轴向 (默认Y轴)")]
    public Vector3 floatDirection = Vector3.up;

    private Vector3 initialLocalPos;
    private float timer;

    void OnEnable()
    {
        // 记录初始局部位置
        initialLocalPos = transform.localPosition;
        // 随机偏移时间，避免多个物体同步浮动
        timer = Random.Range(0f, 2f * Mathf.PI);
    }

    void Update()
    {
        timer += Time.deltaTime * frequency;

        // 计算正弦偏移
        float offset = Mathf.Sin(timer) * amplitude;
        transform.localPosition = initialLocalPos + floatDirection.normalized * offset;
    }
}
