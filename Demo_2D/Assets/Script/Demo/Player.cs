using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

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


    [Header("蹬墙跳尘土（待接入，F 键测试）")]
    [FormerlySerializedAs("dustPrefab")]
    [SerializeField] private DustPuff wallJumpDustPrefab;
    [FormerlySerializedAs("dustOffset")]
    [SerializeField] private Vector2 wallJumpDustOffset = new Vector2(0.4f, -0.1f);
    [Tooltip("1 = 预制体原大小；0.5 = 一半；2 = 两倍")]
    [FormerlySerializedAs("dustScale")]
    [SerializeField] private float wallJumpDustScale = 1f;
    [Header("跑动尘土")]
    [SerializeField] private ParticleSystem runDust;
    [Header("跳跃粒子")]
    [SerializeField] private ParticleSystem jumpDustRight;
    [SerializeField] private ParticleSystem jumpDustLeft;
    [SerializeField] private ParticleSystem jumpTrail;
    [SerializeField] private int jumpDustRightCount = 20;
    [SerializeField] private int jumpDustLeftCount = 20;
    [Tooltip("斜向跳时，在水平移动的反方向额外增加的粒子数量（0 = 不额外增加）")]
    [SerializeField] private int diagonalOppositeDustCount = 8;
    [Tooltip("起跳后拖尾持续发射的时间（秒），越小拖尾越短")]
    [SerializeField] private float jumpTrailDuration = 0.05f;
    [Header("跳跃烟团")]
    [SerializeField] private JumpPuffEffect jumpPuff;
    [Tooltip("烟团相对 Player 脚下的偏移，默认对齐 JumpFx 的 y = -0.35")]
    [SerializeField] private Vector2 jumpPuffOffset = new Vector2(0f, -0.35f);

    [Header("冲刺爆发")]
    [SerializeField] private DashBurstEffect dashBurst;
    [Tooltip("冲刺爆发相对 Player 的位置；x 会自动乘以冲刺方向")]
    [SerializeField] private Vector2 dashBurstOffset = new Vector2(1.67f, -0.22f);
    [Tooltip("冲刺爆发大小；1 = 官方帧贴图原始大小（100 PPU），默认 0.96 约等于官方相对角色的比例")]
    [SerializeField] private float dashBurstScale = 0.96f;
    [Tooltip("动画播放过程中沿冲刺方向额外移动的距离；正值=继续拉开，负值=向角色方向回收，0=固定间距")]
    [SerializeField] private float dashBurstDrift = 0.35f;

    [Header("地面白冲附加特效")]
    [Tooltip("官方 backDashPrefab 里的 Hero Dash Puff；只在接地白冲时生成")]
    [SerializeField] private DashPuffEffect backDashPrefab;
    [Tooltip("Dash Puff 生成位置相对 Player 的偏移；x 会按冲刺方向镜像，正值在冲刺方向前方，负值在身后")]
    [SerializeField] private Vector2 backDashOffset = new Vector2(0.16f, -0.42f);
    [Tooltip("Dash Puff 大小倍率；1 = 贴图 100 PPU 的原始大小，0.74 约等于官方相对角色的比例")]
    [SerializeField] private float backDashScale = 0.74f;

    [Tooltip("官方脚底 Dash Ash 尘土粒子层；白冲期间开启 Emission，冲刺结束关闭")]
    [SerializeField] private ParticleSystem dashAsh;
    [Tooltip("Dash Ash 相对 Player 的位置；x 会按冲刺方向镜像，负值在身后")]
    [SerializeField] private Vector2 dashAshOffset = new Vector2(-0.15f, -0.4f);
    [Tooltip("Dash Ash 整体大小倍率；1 = 预制体自身缩放")]
    [SerializeField] private float dashAshScale = 1f;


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
    private int dashStepsRemaining=0;
    private Vector3 dashAshBaseScale = Vector3.one;
    void Start()
    {
        rb= GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<CapsuleCollider2D>();
        contactFilter.SetLayerMask(groundLayer);
        contactFilter.SetNormalAngle(45f, 135f);
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponentInChildren<Animator>();

        runDust.Play();
        SetRunDustEmission(false);

        if (jumpDustRight != null)
        {
            jumpDustRight.Play();
            SetParticleEmission(jumpDustRight, false);
        }
        if (jumpDustLeft != null)
        {
            jumpDustLeft.Play();
            SetParticleEmission(jumpDustLeft, false);
        }
        if (jumpTrail != null)
        {
            jumpTrail.Play();
            SetJumpTrailEmission(false);
        }
        if (jumpPuff != null)
        {
            jumpPuff.Hide();
        }
        if (dashBurst != null)
        {
            // 槽位里拖入的是预制体资产而不是场景实例时，运行时实例化一份，并作为 Player 的子节点跟随移动
            if (!dashBurst.gameObject.scene.IsValid())
            {
                dashBurst = Instantiate(dashBurst, transform);
                dashBurst.name = "DashBurst";
                dashBurst.transform.localPosition = Vector3.zero;
            }
            else if (dashBurst.transform.parent != transform)
            {
                dashBurst.transform.SetParent(transform, false);
            }
            dashBurst.Hide();
        }

        if (dashAsh != null)
        {
            // 槽位里拖入的是预制体资产时，运行时实例化一份并挂到 Player 下
            // （对应官方把 Dash Ash 挂在 Knight/Effects 下）
            if (!dashAsh.gameObject.scene.IsValid())
            {
                dashAsh = Instantiate(dashAsh, transform);
                dashAsh.name = "DashAsh";
                dashAsh.transform.localPosition = Vector3.zero;
                dashAsh.transform.localRotation = Quaternion.identity;
            }
            else if (dashAsh.transform.parent != transform)
            {
                dashAsh.transform.SetParent(transform, false);
            }

            dashAshBaseScale = dashAsh.transform.localScale;
            dashAsh.Play();
            SetParticleEmission(dashAsh, false);
        }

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

        if (Input.GetKeyDown(KeyCode.F))
        {
            SpawnWallJumpDust();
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

        if (isGrounded && (!wasGrounded || rb.velocity.y <= 0.01f))
        {
            jumpUsed = false;
        }

        if (isGrounded && !wasGrounded)
        {
            airDashUsed = false;
            // 落地尘土之后重做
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
                PlayDashBurst();

                float direction = dashDirection != 0f ? dashDirection : facingDirection;
                // 官方 HeroDash：只有接地且不是黑冲的白冲才额外生成 backDashPrefab
                if (isGrounded)
                {
                    PlayBackDash(direction);
                }
                // 官方白冲：dashParticlesPrefab（Dash Ash）在冲刺期间开启 Emission
                EnableDashAsh(true, direction);
            }

        }
        if(dashStepsRemaining > 0)
        {
            dashStepsRemaining--;
            rb.velocity = new Vector2(dashDirection * dashSpeed,rb.velocity.y);
            spriteRenderer.flipX = dashDirection > 0f;
            // 官方 CancelDash：白冲结束时关闭 Dash Ash 的 Emission
            if (dashStepsRemaining == 0)
            {
                EnableDashAsh(false, dashDirection);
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

            int rightCount = jumpDustRightCount;
            int leftCount = jumpDustLeftCount;

            // 斜向跳：向右跳时在左侧（反方向）多补粒子，向左跳时在右侧多补
            float horizontalVelocity = rb.velocity.x;
            if (horizontalVelocity > 0.01f)
            {
                leftCount += diagonalOppositeDustCount;
            }
            else if (horizontalVelocity < -0.01f)
            {
                rightCount += diagonalOppositeDustCount;
            }

            if (jumpDustRight != null)
                jumpDustRight.Emit(rightCount);
            if (jumpDustLeft != null)
                jumpDustLeft.Emit(leftCount);

            if (jumpTrail != null)
            {
                jumpTrail.Clear();
                SetJumpTrailEmission(true);
            }

            if (jumpPuff != null)
            {
                jumpPuff.transform.position = transform.position + (Vector3)jumpPuffOffset;
                jumpPuff.Play(rb.velocity.x);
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
        if (jumpUsed && (rb.velocity.y <= 0f || elapsed >= jumpTrailDuration))
        {
            SetJumpTrailEmission(false);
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
        bool isRunning = isGrounded && dirX != 0f && dashStepsRemaining == 0;
        SetRunDustEmission(isRunning);
    }
    private void SetRunDustEmission(bool enabled)
    {
        ParticleSystem.EmissionModule emission = runDust.emission;
        emission.enabled = enabled;
    }

    private void SetJumpTrailEmission(bool enabled)
    {
        SetParticleEmission(jumpTrail, enabled);
    }

    private void SetParticleEmission(ParticleSystem system, bool enabled)
    {
        if (system == null)
            return;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = enabled;
    }

    private void SpawnWallJumpDust()
    {
        Vector3 spawnPosition = transform.position + (Vector3)wallJumpDustOffset;
        DustPuff puff = Instantiate(wallJumpDustPrefab, spawnPosition, Quaternion.identity);
        puff.SetSizeMultiplier(wallJumpDustScale);
    }

    private void PlayDashBurst()
    {
        if (dashBurst == null)
            return;

        float direction = dashDirection != 0f ? dashDirection : facingDirection;
        Vector3 localPosition = new Vector3(dashBurstOffset.x * direction, dashBurstOffset.y, 0f);
        dashBurst.Play(localPosition, direction, dashBurstScale, dashBurstDrift);
    }

    private void PlayBackDash(float direction)
    {
        if (backDashPrefab == null)
            return;

        Vector3 spawnPosition = transform.position
            + new Vector3(backDashOffset.x * direction, backDashOffset.y, 0f);
        DashPuffEffect puff = Instantiate(backDashPrefab, spawnPosition, Quaternion.identity);
        puff.Play(direction, backDashScale);
    }

    private void EnableDashAsh(bool enabled, float direction)
    {
        if (dashAsh == null)
            return;

        if (enabled)
        {
            dashAsh.transform.localPosition = new Vector3(dashAshOffset.x * direction, dashAshOffset.y, 0f);
            dashAsh.transform.localScale = dashAshBaseScale * Mathf.Abs(dashAshScale);
            dashAsh.Clear(true);
            if (!dashAsh.isPlaying)
                dashAsh.Play(true);
        }
        SetParticleEmission(dashAsh, enabled);
    }

    
    private void LimitFallSpeed()
    {
        if(rb.velocity.y < -maxFallSpeed)
        {
            rb.velocity = new Vector2(rb.velocity.x, -maxFallSpeed);
        }
    }
}

