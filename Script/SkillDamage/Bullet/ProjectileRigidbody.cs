//-----------------------------------
// ProjectileRigidbody (�Ľ��棺Rigidbody���ط���Transform���Ӿ�)
//-----------------------------------
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ProjectileRigidbody : ProjectileBase
{
    [Header("Rigidbody Flight Options")]
    [SerializeField] private bool m_bEnableHoming = false;
    [SerializeField] private bool m_bAlignForwardToVelocity = true;
    private DelayedPositionTracker m_PositionTracker = new DelayedPositionTracker();
    private Transform m_HomingTarget;
    [SerializeField] protected Rigidbody m_Rigidbody;
    private bool m_bInitialized = false;

    [Header("Missile Options")]
    [SerializeField] private bool m_EnableMissileLoftNoise = false;
    [SerializeField] private float m_ExplodeDistance = 2.0f;
    [SerializeField] private float m_TargetLostGrace = 2.0f;
    [SerializeField] private float m_LoftNoiseDuration = 1.0f;
    [SerializeField] private float m_NoiseScale = 0.1f;
    [SerializeField] private AnimationCurve m_RandomCurve = AnimationCurve.Linear(0, 1, 1, 1);
    [SerializeField] private AnimationCurve m_UpCurve = AnimationCurve.Linear(0, 1, 1, 1);
    [SerializeField] private bool m_ExplodeOnTargetLost = false;
    private float m_NoiseSeed;
    private float m_InitTime;
    private bool m_TargetLost;

    public override void Initialize(ProjectileInitParam param)
    {
        base.Initialize(param);
        if (m_Rigidbody == null) return;

        m_Rigidbody.isKinematic = false;
        Vector3 initialVel = param.m_InitialDirection * param.m_InitialSpeed;
        if (param.m_bInheritVec) initialVel += param.m_InitialVelocity;
        m_Rigidbody.linearVelocity = initialVel;
        m_Rigidbody.angularVelocity = Vector3.zero;
        m_Rigidbody.useGravity = (param.m_Gravity != 0);

        m_InitTime = Time.time;
        m_NoiseSeed = Random.Range(0f, 100f);
        m_TargetLost = false;

        m_bInitialized = true;
    }

    private void FixedUpdate()
    {
        if (!m_bInitialized || m_Rigidbody == null || m_Rigidbody.isKinematic) return;

        // ===== 1) Homing�߼� =====
        if (m_bEnableHoming && m_HomingTarget != null && !m_TargetLost)
        {
            if (m_PositionTracker != null)
                m_PositionTracker.Update(Time.fixedDeltaTime);

            Vector3 toTarget = (m_HomingTarget.position - transform.position);
            float dist = toTarget.magnitude;
            if (dist <= m_ExplodeDistance && m_Params.m_DamageRadius > 0f)
            {
                ExplodeHit();
                return;
            }

            if (toTarget.sqrMagnitude > 1e-4f)
            {
                // Ԥ��Ŀ��λ��
                float t = dist / m_Rigidbody.linearVelocity.magnitude;

                Vector3 predictPos = m_PositionTracker.GetDelayedPosition(-t);
                toTarget = (predictPos - transform.position);
                Vector3 desiredDir = toTarget.normalized;

                // ��ȡ��ǰ�ٶȷ���
                Vector3 currentVel = m_Rigidbody.linearVelocity;
                Vector3 currentDir = (currentVel.sqrMagnitude > 1e-4f) ? currentVel.normalized : transform.forward;

                // ̧�� + �����߼�����ѡ��
                if (m_EnableMissileLoftNoise)
                {
                    float t01 = Mathf.Clamp01((Time.time - m_InitTime) / Mathf.Max(0.0001f, m_LoftNoiseDuration));
                    float nX = Mathf.PerlinNoise(m_NoiseSeed, Time.fixedDeltaTime * m_NoiseScale) - 0.5f;
                    float nY = Mathf.PerlinNoise(m_NoiseSeed + 1f, Time.fixedDeltaTime * m_NoiseScale) - 0.5f;
                    Vector3 noiseLocal = new Vector3(nX, nY, 0f).normalized * m_RandomCurve.Evaluate(t01);
                    noiseLocal.y += m_UpCurve.Evaluate(t01);
                    Vector3 noiseWorld = transform.TransformDirection(noiseLocal) * t01;
                    desiredDir = (desiredDir + noiseWorld).normalized;
                }

                // ����ת�����ʣ����ڵ�ǰ���� �� ��������
                float maxRadiansDelta = m_Params.m_TurnSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime;
                Vector3 newDir = Vector3.RotateTowards(currentDir, desiredDir, maxRadiansDelta, 0f);

                // ���¸����ٶȷ��򣨱��ַ�ֵ������������٣�
                float speedMag = currentVel.magnitude;
                if (speedMag < 1e-4f) speedMag = m_Params.m_InitialSpeed; // ����һ��Ĭ��ֵ
                Vector3 newVelocity = newDir * speedMag;
                m_Rigidbody.linearVelocity = newVelocity;

                // ���٣����ٿ��ƣ����·�ֵ��
                ApplySpeedControl(newDir);

                // ��ʧĿ���ж�
                if (Vector3.Dot(currentDir, desiredDir) < 0f && (Time.time - m_InitTime) >= m_TargetLostGrace)
                {
                    m_TargetLost = true;
                    if (m_ExplodeOnTargetLost && m_Params.m_DamageRadius > 0f)
                    {
                        ExplodeHit();
                        return;
                    }
                }
                else
                {
                    m_TargetLost = false;
                }
            }
        }
        else
        {
            // ��Ѱ���Ѷ�ʧ��ֻ�����ٶȣ������߼�
            Vector3 dir = (m_Rigidbody.linearVelocity.sqrMagnitude > 1e-4f) ? m_Rigidbody.linearVelocity.normalized : transform.forward;
            ApplySpeedControl(dir);
        }

        // ===== 2) �Զ����������� =====
        if (m_Rigidbody.useGravity && Mathf.Abs(m_Params.m_Gravity - Physics.gravity.y) > 1e-4f)
        {
            // ϣ���������ո��ܵ��������� m_Params.m_Gravity������ -20��
            float targetGravityY = m_Params.m_Gravity;              // ֱ�������趨��ֵ�������ţ�
            float deltaY = targetGravityY - Physics.gravity.y;      // ������Ҫ���ⲹ���ټ��ٶ�

            Vector3 extraAccel = new Vector3(0f, deltaY, 0f);
            m_Rigidbody.AddForce(extraAccel, ForceMode.Acceleration);
        }

        Vector3 v = m_Rigidbody.linearVelocity;
        if (!float.IsFinite(v.x) || !float.IsFinite(v.y) || !float.IsFinite(v.z))
            Debug.LogError("[Projectile] velocity is NaN/Inf!");
    }
    void LateUpdate()
    {
        //�Ӿ��������ٶȶ��루���Ӿ��� =====
        if (m_bAlignForwardToVelocity)
        {
            Vector3 v = m_Rigidbody.linearVelocity;
            if (v.sqrMagnitude > 1e-4f)
            {
                transform.rotation = Quaternion.LookRotation(v.normalized);
            }
        }
    }

    private void ApplySpeedControl(Vector3 dir)
    {
        if (Mathf.Abs(m_Params.m_Accelerate) > 1e-4f)
        {
            float accel = m_Params.m_Accelerate;
            Vector3 accelVec = dir * accel;
            m_Rigidbody.AddForce(accelVec, ForceMode.Acceleration);

            float maxSpeed = m_Params.m_MaxSpeed;
            float curSpeed = m_Rigidbody.linearVelocity.magnitude;
            if (curSpeed > maxSpeed)
            {
                m_Rigidbody.linearVelocity = m_Rigidbody.linearVelocity.normalized * maxSpeed;
            }
        }

        //if (m_Rigidbody.linearVelocity.sqrMagnitude < 0.05f * 0.05f)
        //    Debug.Log("[Projectile] still applying speed control while almost stopped");
    }

    protected override void OnTrapTimer()
    {
        base.OnTrapTimer();
        if ((m_BulletWorkType & BulletTriggerMode.OnProximityEnter) != 0 && m_Params.m_DamageRadius > 0)
            ExplodeHit();
    }

    protected override void OnLifeTimer()
    {
        if ((m_BulletWorkType & BulletTriggerMode.OnLifetimeEnd) != 0 && m_Params.m_DamageRadius > 0)
            ExplodeHit();
    }

    protected override void PostImpactStage()
    {
        base.PostImpactStage();
        if (m_Rigidbody)
        {
            m_Rigidbody.linearVelocity = Vector3.zero;
            m_Rigidbody.angularVelocity = Vector3.zero;
            m_Rigidbody.isKinematic = true;
        }
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        //Debug.Log($"[Projectile] Collision with {collision.collider.name}, workType={m_BulletWorkType}, dmgR={m_Params.m_DamageRadius}");
        if ((m_BulletWorkType & BulletTriggerMode.OnCollision) == 0) return;

        if (m_Params.m_DamageRadius > 0)
        {
            ProjectileBase otherBullet = collision.gameObject.GetComponent<ProjectileBase>();
            if (otherBullet != null) { otherBullet.BeHitBehavior(); ExplodeHit(); return; }
            ExplodeHit();
        }
        else
        {
            ProjectileBase otherBullet = collision.gameObject.GetComponent<ProjectileBase>();
            if (otherBullet != null) { otherBullet.BeHitBehavior(); DirectHit(null, collision); return; }
            DamageTarget dt = Utility.GetVailideDamageTargetFromGameObject(m_Side, collision.gameObject);
            if (dt != null) DirectHit(dt, collision);
            else NotValidDirectHit(collision);
        }
    }

    public override void SetTarget(Transform target)
    {
        m_HomingTarget = target;
        m_PositionTracker.Init(m_HomingTarget, 2.0f, 0.1f);
    }

    public override void BeHitBehavior()
    {
        if (m_Params.m_DamageRadius > 0) ExplodeHit();
        else NotValidDirectHit(null);
    }
}
