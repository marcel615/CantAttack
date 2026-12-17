using UnityEngine;

public class PlayerParryState : PlayerState
{
    //내 컴포넌트
    Rigidbody2D rigid;
    Animator animator;

    //Parry 관련 Controller 변수
    float parryCoolTime;
    float parryTime;
    CircleCollider2D playerParryCollider;
    GameObject parryEffect;
    ShieldDataSO currentShield;
    ParryModeDataSO currentParryMode;

    //Parry 관련 변수
    float parryTimer;
    float prevGravity;
    bool isParrySuccess;
    Vector2 parryActionDir;
    bool isDirSet;
    bool isParryAction;
    float parryActionTimer;

    const float ImpactImpulse = 25f;
    const float ImpactDuration = 0.3f;

    private void Awake()
    {
        rigid = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }
    public override void Enter()
    {
        parryCoolTime = FSM.playerController.parryCoolTime;
        parryTime = FSM.playerController.parryTime;
        playerParryCollider = FSM.playerController.playerParryCollider;
        parryEffect = FSM.playerController.parryEffect;

        parryActionDir = Vector2.zero;
        isDirSet = false;
        isParrySuccess = false;
        isParryAction = false;
        StartParry();
    }
    public override void UpdateState()
    {
    }
    public override void FixedUpdateState()
    {
        if (!isParrySuccess)
        {
            if (parryTimer <= 0f) Finish();
            else
            {
                rigid.linearVelocity = Vector2.zero;
                parryTimer -= Time.fixedDeltaTime;
            }
            return;
        }

        if (!currentShield || !currentParryMode || currentShield.shieldType != ShieldType.Impact ||
            currentParryMode.parryModeType == ParryModeType.Absorb ||
            currentParryMode.parryModeType == ParryModeType.Empty)
        {
            Finish();
            return;
        }

        if (!isDirSet) return;
        if (!isParryAction)
        {
            rigid.AddForce(-parryActionDir * ImpactImpulse, ForceMode2D.Impulse);
            isParryAction = true;
            parryActionTimer = ImpactDuration;
            return;
        }

        parryActionTimer -= Time.fixedDeltaTime;
        if (parryActionTimer <= 0f) Finish();
    }

    void Finish()
    {
        if (FSM.playerController.isGrounded) FSM.ChangeState(FSM.groundState);
        else FSM.ChangeState(FSM.inAirState);
    }

    public override void Exit()
    {
        playerParryCollider.enabled = false;
        parryTimer = 0;
        FSM.playerController.isParrying = false;
        animator.SetBool("isParry", false);

        rigid.gravityScale = prevGravity;
    }
    public override void SetChangeState()
    {
        allowedTransitions.Add(FSM.portalState);
    }

    public override bool CanChangeState(PlayerState newState) => newState == FSM.portalState;

    void StartParry()
    {
        //SFX 재생
        AudioEvents.InvokeSFXRequest(SFXType.Player_Parry, transform);

        FSM.playerController.parryCoolTimer = parryCoolTime;
        FSM.playerController.isParryCoolTime = true;

        parryTimer = parryTime;
        FSM.playerController.isParrying = true;
        FSM.playerController.isParriedInAir = true;

        prevGravity = rigid.gravityScale;
        rigid.gravityScale = 0;
        rigid.linearVelocity = new Vector2(0, 0);
        playerParryCollider.enabled = true;
        animator.SetBool("isParry", true);

        //패리 이펙트 시작
        var Effect = Instantiate(parryEffect, transform.position, Quaternion.identity).GetComponent<ParryCircleEffect>();
        Effect.SetDeleteTime(parryTime);
    }

    //이벤트 구독
    private void OnEnable()
    {
        //PlayerParry가 투사체 패링에 성공했을 때
        PlayerEvents.OnProjectileParried += ProjectileParrySuccess;
        //parryAction의 방향이 정해졌을 때
        PlayerEvents.OnParryActionDirectionSet += DirectionSet;
        //parryAction의 타겟이 정해졌을 때
        PlayerEvents.OnParryActionTargetSet += TargetSet;
    }
    private void OnDisable()
    {
        //PlayerParry가 투사체 패링에 성공했을 때
        PlayerEvents.OnProjectileParried -= ProjectileParrySuccess;
        //parryAction의 방향이 정해졌을 때
        PlayerEvents.OnParryActionDirectionSet -= DirectionSet;
        //parryAction의 타겟이 정해졌을 때
        PlayerEvents.OnParryActionTargetSet -= TargetSet;
    }
    void ProjectileParrySuccess(ProjectileBase prefab, GameObject sender)
    {
        currentShield = FSM.playerController.currentShield;
        currentParryMode = FSM.playerController.currentParryMode;
        isParrySuccess = true;

        playerParryCollider.enabled = false;
        parryTimer = 0;
        FSM.playerController.isParrying = false;
        animator.SetBool("isParry", false);
        rigid.gravityScale = prevGravity;
    }
    void DirectionSet(Vector2 dir)
    {
        isDirSet = true;
        parryActionDir = dir;
    }
    void TargetSet(GameObject gameObject)
    {
        DirectionSet((gameObject.transform.position - transform.position).normalized);
    }
}
