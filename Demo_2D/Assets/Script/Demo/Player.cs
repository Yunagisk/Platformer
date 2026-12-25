using System;
using System.Collections;
using System.Collections.Generic;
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


    [Header("尘土")]
    [SerializeField] private DustPuff dustPrefab;
    [SerializeField] private Vector2 dustOffset = new Vector2(0.4f, -0.1f);
    [Tooltip("1 = 预制体原大小；0.5 = 一半；2 = 两倍")]
    [SerializeField] private float dustScale = 1f;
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
            SpawnDust();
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
            }

        }
        if(dashStepsRemaining > 0)
        {
            dashStepsRemaining--;
            rb.velocity = new Vector2(dashDirection * dashSpeed,rb.velocity.y);
            spriteRenderer.flipX = dashDirection > 0f;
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

    private void SpawnDust()
    {
        Vector3 spawnPosition = transform.position + (Vector3)dustOffset;
        DustPuff puff = Instantiate(dustPrefab, spawnPosition, Quaternion.identity);
        puff.SetSizeMultiplier(dustScale);
    }

    
    private void LimitFallSpeed()
    {
        if(rb.velocity.y < -maxFallSpeed)
        {
            rb.velocity = new Vector2(rb.velocity.x, -maxFallSpeed);
        }
    }
}

