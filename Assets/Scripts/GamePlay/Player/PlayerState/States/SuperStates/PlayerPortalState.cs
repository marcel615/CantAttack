using UnityEngine;

public class PlayerPortalState : PlayerState
{
    Rigidbody2D rigid;
    Animator animator;
    CapsuleCollider2D playerCollider;
    float remaining;
    int horizontal;
    bool arriving;

    void Awake()
    {
        rigid = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        playerCollider = GetComponent<CapsuleCollider2D>();
    }

    void OnEnable() => MapEvents.OnGetPlayerPos += Arrive;
    void OnDisable() => MapEvents.OnGetPlayerPos -= Arrive;

    public override void Enter()
    {
        var player = FSM.playerController;
        arriving = false;
        remaining = player.portalMoveTime;
        horizontal = player.walkDir switch
        {
            PortalWalkDirection.Left => -1,
            PortalWalkDirection.Right => 1,
            _ => 0
        };

        animator.SetTrigger("isIdle");
        if (horizontal != 0)
        {
            var scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * horizontal;
            transform.localScale = scale;
            player.isHeadToRight = horizontal;
        }
        animator.SetBool("isMoving", horizontal != 0);
        playerCollider.enabled = false;
        player.playerHitBoxCollider.enabled = false;
        CameraEvents.InvokeCameraFollowReset();
    }

    void Arrive(Vector2 position)
    {
        if (FSM.currentState != this) return;
        var player = FSM.playerController;
        arriving = true;
        // 다음 씬의 트리거 재진입 여부와 무관하게 도착 이동을 시작한다.
        rigid.position = position;
        transform.position = position;
        rigid.linearVelocity = Vector2.zero;
        remaining = player.walkDir == PortalWalkDirection.Up ? 0f : player.portalMoveTime;
        playerCollider.enabled = true;
        player.playerHitBoxCollider.enabled = true;
    }

    public override void UpdateState() { }

    public override void FixedUpdateState()
    {
        var player = FSM.playerController;
        if (remaining > 0f)
        {
            float y = player.walkDir == PortalWalkDirection.Up ? player.normalJumpPower : rigid.linearVelocity.y;
            rigid.linearVelocity = new Vector2(horizontal * player.normalSpeed, y);
            remaining -= Time.fixedDeltaTime;
            return;
        }

        if (!arriving)
        {
            rigid.linearVelocity = Vector2.zero;
            return;
        }

        rigid.linearVelocity = new Vector2(0f, rigid.linearVelocity.y);
        InputEvents.InvokeContextUpdate(InputContext.Player);
        if (player.isGrounded) FSM.ChangeState(FSM.groundState);
        else FSM.ChangeState(FSM.inAirState);
    }

    public override void Exit()
    {
        animator.SetBool("isMoving", false);
        playerCollider.enabled = true;
        FSM.playerController.playerHitBoxCollider.enabled = true;
    }

    public override void SetChangeState() { }
    public override bool CanChangeState(PlayerState newState) => false;
}
