using UnityEngine;
//-------------------------------------------------------------
// ProjectileCamFollow���ع��棩
// - ������� + ��ҵ������ӵ���ͷ�������/�ֱ�΢��������
// - ͳһ���� ProjectileBase �ļ�ʱ/����/�����뷴������
// - ����/��ը���������գ��ɱ���β�̣�����ͨ�� PostImpactStage() �ر�������������ʱ�˳��ӵ���ͷ
//-------------------------------------------------------------
[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class ProjectileCamFollow : ProjectileBase
{
    [Header("Player Steering (Bullet Cam)")]
    [SerializeField] private bool m_EnablePlayerSteer = true;  // �Ƿ�������ҵ���
    [SerializeField] private float m_PlayerSteerScale = 0.03f; // ���������ȣ��ٶ������߶ȣ�
    [SerializeField] private bool m_OnlyWhenBulletCam = true;  // ���� BulletCam ����ʱ������ҵ���

    [Header("Speed Control")]
    [SerializeField] private bool m_AlignForwardToVelocity = true; // �Ƿ񽫳������ٶȶ��루���и���Ȼ��

    [SerializeField] private Rigidbody m_Rigidbody;

    protected override void Awake()
    {
        base.Awake();
        if (!m_Rigidbody) m_Rigidbody = GetComponent<Rigidbody>();
        if (!m_Collider) m_Collider = GetComponent<Collider>();
        m_Collider.isTrigger = false;
        m_Collider.enabled = true;
    }

    public override void Initialize(ProjectileInitParam param)
    {
        base.Initialize(param);

        // �趨���ٶȣ��ɼ̳з���ƽ̨�ٶȣ�
        if (m_Rigidbody)
        {
            m_Rigidbody.isKinematic = false;
            Vector3 v0 = param.m_InitialDirection * param.m_InitialSpeed;
            if (param.m_bInheritVec) v0 += param.m_InitialVelocity;
            m_Rigidbody.linearVelocity = v0;
            m_Rigidbody.angularVelocity = Vector3.zero;
            m_Rigidbody.useGravity = (param.m_Gravity != 0);
        }
    }

    private void FixedUpdate()
    {
        if (IsDamageApplied() || m_Rigidbody == null || m_Rigidbody.isKinematic)
            return;

        // 1) �����ٶ��� MaxSpeed �ƽ�������ԭ�ű�һ�µġ���ֵ�ƽ�����
        float currentSpeed = m_Rigidbody.linearVelocity.magnitude;
        float step = Mathf.Abs(m_Params.m_Accelerate) * Time.fixedDeltaTime;
        float newSpeed = (m_Params.m_MaxSpeed <= currentSpeed)
                           ? Mathf.Max(currentSpeed - step, m_Params.m_MaxSpeed)
                           : Mathf.Min(currentSpeed + step, m_Params.m_MaxSpeed);
        Vector3 dir = (m_Rigidbody.linearVelocity.sqrMagnitude > 1e-6f) ? m_Rigidbody.linearVelocity.normalized : transform.forward;
        m_Rigidbody.linearVelocity = dir * newSpeed;

        // 2) ��ҵ������ӵ���ͷ����ʱ�������/�ֱ�΢��������
        if (m_EnablePlayerSteer && (!m_OnlyWhenBulletCam || LevelCameraManager.Instance.IsBulletCamActive()))
        {
            Vector2 inputDelta = GlobalInputManager.Instance.m_MouseDelta + GlobalInputManager.Instance.m_JoystickDelta;
            Vector3 localSteer = new Vector3(inputDelta.x, inputDelta.y, 0f) * m_PlayerSteerScale;
            Vector3 worldSteer = transform.TransformDirection(localSteer);
            m_Rigidbody.linearVelocity += worldSteer;

            // LMB �ͷ����˳� bullet cam����������߼�һ�£�
            if (!GlobalInputManager.Instance.m_LeftMouseButtonValue)
                LevelCameraManager.Instance.DisableBulletCam();
        }

        // 3) �������ٶȶ��루����Ȼ�ķ��б��֣�
        if (m_AlignForwardToVelocity)
        {
            Vector3 v = m_Rigidbody.linearVelocity;
            if (v.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.LookRotation(v);
        }

        // 4) �Զ������������ӵ�����������ֵ��
        if (m_Rigidbody.useGravity && Mathf.Abs(m_Params.m_Gravity - Physics.gravity.y) > 1e-4f)
        {
            float addValue = (m_Params.m_Gravity - Physics.gravity.y);
            m_Rigidbody.AddForce(Vector3.down * addValue, ForceMode.Acceleration);
        }
    }

    //================ ����/��ʱ�����û������壩 ================//

    /// <summary>����������������ը�ࣩ</summary>
    protected override void OnLifeTimer()
    {
        // �����й淶����һ�£������� OnLifetimeEnd ��Ϊ��ը�ࣨ�а뾶�� �� ����
        if ((m_BulletWorkType & BulletTriggerMode.OnLifetimeEnd) != 0 && m_Params.m_DamageRadius > 0f)
            ExplodeHit();
    }

    /// <summary>����/�ӽ���������ը�ࣩ</summary>
    protected override void OnTrapTimer()
    {
        if ((m_BulletWorkType & BulletTriggerMode.OnProximityEnter) != 0 && m_Params.m_DamageRadius > 0f)
            ExplodeHit();
    }

    /// <summary>��ײ����</summary>
    protected virtual void OnCollisionEnter(Collision collision)
    {
        //base.OnCollisionEnter(collision);

        if ((m_BulletWorkType & BulletTriggerMode.OnCollision) == 0)
            return;

        if (m_Params.m_DamageRadius > 0f)
        {
            // �ӵ�����ײ
            ProjectileBase otherBullet = collision.gameObject.GetComponent<ProjectileBase>();
            if (otherBullet != null) { otherBullet.BeHitBehavior(); ExplodeHit(); return; }

            // ����/��λ���� �� ����
            DamageTarget dt = Utility.GetVailideDamageTargetFromGameObject(m_Side, collision.gameObject);
            ExplodeHit();
        }
        else
        {
            // �ް뾶��ֱ������Чֱ��
            ProjectileBase otherBullet = collision.gameObject.GetComponent<ProjectileBase>();
            if (otherBullet != null) { otherBullet.BeHitBehavior(); DirectHit(null, collision); return; }

            DamageTarget dt = Utility.GetVailideDamageTargetFromGameObject(m_Side, collision.gameObject);
            if (dt != null) DirectHit(dt, collision);
            else NotValidDirectHit(collision);
        }
    }

    public override void BeHitBehavior()
    {
        if (m_Params.m_DamageRadius > 0f) ExplodeHit();
        else NotValidDirectHit(null);
    }


    protected override void PostImpactStage()
    {
        base.PostImpactStage();

        // ֹͣ�����˶� & ��������
        if (m_Rigidbody)
        {
            m_Rigidbody.linearVelocity = Vector3.zero;
            m_Rigidbody.angularVelocity = Vector3.zero;
            m_Rigidbody.isKinematic = true;
        }

        // ��ʱ�˳��ӵ���ͷ������ɰ���Ϊ��ͬ��
        GameMain.Instance.StartDelayedTimeCall(GameConstants.m_BulletTimeSlow * 0.5f,
            () => LevelCameraManager.Instance.DisableBulletCam());
    }
}
