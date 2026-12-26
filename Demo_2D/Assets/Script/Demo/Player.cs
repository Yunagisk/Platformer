using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 8.3f;
    [SerializeField] private float dashSpeed = 12.5f;
    [SerializeField] private float jumpSpeed = 15.7f;
    [SerializeField] private float maxFallSpeed=7.62f;
    [SerializeField] private float jumpBufferTime = 0.1f;
    [SerializeField] private float dashDuration = 0.16f;
    [SerializeField] private float dashCooldown = 0.4f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private LayerMask groundLayer;

    [Header("特效")]
    [SerializeField] private PlayerVfx vfx;

    [Header("落地判定")]
    [Tooltip("下落持续时间超过该值后落地判为重落地（Hard Land）；否则为轻落地（Soft Land）")]
    [SerializeField] private float hardLandFallTime = 0.45f;

    private Rigidbody2D rb;
    private CapsuleCollider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private ContactFilter2D contactFilter;
    private Animator anim;
    private bool isGrounded;
    private bool jumpUsed;
    private bool airDashUsed;
    private bool jumpHeld;
    private bool dashRequested;
    private float jumpBufferUntil=-1f;
    private float coyoteTimeUntil=-1f;
    private float jumpStartTime;
    private float dirX = 0f;
    private float facingDirection = -1f;
    private float dashDirection = 0f;
    private float nextDashTime = 0f;
    private float fallTime = 0f;
    private int dashStepsRemaining=0;

    void Start()
    {
        rb= GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<CapsuleCollider2D>();
        contactFilter.SetLayerMask(groundLayer);
        contactFilter.SetNormalAngle(45f, 135f);
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponentInChildren<Animator>();

        if (vfx == null)
            vfx = GetComponentInChildren<PlayerVfx>();
    }
    void Update()
    {
        dirX = Input.GetAxisRaw("Horizontal");
        if (dirX != 0)
        {
            facingDirection = dirX;
        }
        jumpHeld = Input.GetKey(KeyCode.Space);
        if(Input.GetKeyDown(KeyCode.Space))
        {
            jumpBufferUntil = Time.time + jumpBufferTime;
        }
        if (Input.GetKeyDown(KeyCode.LeftShift)&& dashStepsRemaining == 0 && !dashRequested&& Time.time >= nextDashTime )
        {
            dashRequested = true;
            dashDirection = facingDirection;
        }

        if (Input.GetKeyDown(KeyCode.F) && vfx != null)
        {
            vfx.SpawnWallJumpDust();
        }

        // 受伤 / 死亡反馈测试（HurtFx / DeathFx 预制体）：只播特效，不接入生命值或关卡流程
        if (Input.GetKeyDown(KeyCode.H) && vfx != null)
        {
            vfx.PlayHurt();
        }

        if (Input.GetKeyDown(KeyCode.K) && vfx != null)
        {
            vfx.PlayDeath();
        }
        
        UpdateRunDust();
        MoveAnimation();
    }
    void FixedUpdate()
    {
        UpdateGroundState();
        Move();
        UpdateJump();
        LimitFallSpeed();
    }
    private void UpdateGroundState()
    {
        bool wasGrounded = isGrounded;
        isGrounded = bodyCollider.IsTouching(contactFilter);

        // 只累计真正下落（向下速度）的时间：起跳上升段不计入，
        // 这样普通完整跳跃不会轻易触发重落地。
        if (!isGrounded)
        {
            if (rb.velocity.y < 0f)
                fallTime += Time.fixedDeltaTime;
            else if (rb.velocity.y > 0.01f)
                fallTime = 0f;
        }

        if (isGrounded && (!wasGrounded || rb.velocity.y <= 0.01f))
        {
            jumpUsed = false;
        }

        if (isGrounded && !wasGrounded)
        {
            airDashUsed = false;

            // fallTime > 0 也用于过滤开局第一帧：出生时 isGrounded 初始为 false，
            // 第一次检测到地面不应误播落地尘土。
            if (fallTime > 0f)
            {
                if (vfx != null)
                    vfx.PlayLand(fallTime >= hardLandFallTime);
                fallTime = 0f;
            }
        }
        else if (isGrounded)
        {
            fallTime = 0f;
        }
    }
    void Move()
    {
        if(dashRequested && dashStepsRemaining == 0)
        {
            dashRequested = false;
            if(isGrounded || !airDashUsed)
            {
                dashStepsRemaining = Mathf.RoundToInt(dashDuration / Time.fixedDeltaTime);
                nextDashTime = Time.time + dashCooldown;
                if(!isGrounded)
                {
                    airDashUsed = true;
                }

                float direction = dashDirection != 0f ? dashDirection : facingDirection;
                if (vfx != null)
                {
                    vfx.PlayDashBurst(direction);
                    // 官方 HeroDash：只有接地且不是黑冲的白冲才额外生成 backDashPrefab
                    if (isGrounded)
                    {
                        vfx.PlayBackDash(direction);
                    }
                    // 官方白冲：dashParticlesPrefab（Dash Ash）在冲刺期间开启 Emission
                    vfx.SetDashAsh(true, direction);
                }
            }

        }
        if(dashStepsRemaining > 0)
        {
            dashStepsRemaining--;
            rb.velocity = new Vector2(dashDirection * dashSpeed,rb.velocity.y);
            spriteRenderer.flipX = dashDirection > 0f;
            // 官方 CancelDash：白冲结束时关闭 Dash Ash 的 Emission
            if (dashStepsRemaining == 0 && vfx != null)
            {
                vfx.SetDashAsh(false, dashDirection);
            }
            return;
        }
        rb.velocity = new Vector2(dirX * moveSpeed, rb.velocity.y);
        spriteRenderer.flipX = facingDirection > 0f;
    }
    private void UpdateJump()
    {
        if(isGrounded&&!jumpUsed)
        {
            coyoteTimeUntil = Time.time + coyoteTime;
        }
        if(jumpBufferUntil > Time.time && coyoteTimeUntil > Time.time)
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpSpeed);
            jumpUsed = true;
            jumpStartTime = Time.time;
            jumpBufferUntil=-1f;
            coyoteTimeUntil=-1f;

            if (vfx != null)
            {
                vfx.PlayJump(rb.velocity.x);
            }
        }
        float elapsed = Time.time - jumpStartTime;
        if(jumpUsed&&rb.velocity.y > 0f)
        {
            if (elapsed >= 0.08f&&!jumpHeld)
            {
                rb.velocity = new Vector2(rb.velocity.x, 0);
            }
            else if(elapsed<0.2f)
            {
                rb.AddForce(-Physics2D.gravity * rb.gravityScale * rb.mass);
            }
        }
        if (jumpUsed && vfx != null)
        {
            vfx.UpdateJumpTrail(elapsed, rb.velocity.y);
        }
    }
    private void MoveAnimation()
    {
        if (isGrounded)
        {
            if (dirX != 0f)
                anim.SetInteger("state", 1); // Run
            else
                anim.SetInteger("state", 0); // Idle
        }
        else
        {
            if (rb.velocity.y > 0.01f)
                anim.SetInteger("state", 2); // Jump
            else
                anim.SetInteger("state", 3); // Fall
        }
    }

    private void UpdateRunDust()
    {
        if (vfx == null)
            return;

        bool isRunning = isGrounded && dirX != 0f && dashStepsRemaining == 0;
        vfx.SetRunDust(isRunning);
    }

    private void LimitFallSpeed()
    {
        if(rb.velocity.y < -maxFallSpeed)
        {
            rb.velocity = new Vector2(rb.velocity.x, -maxFallSpeed);
        }
    }
}