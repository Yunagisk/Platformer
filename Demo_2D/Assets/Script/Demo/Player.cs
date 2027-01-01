using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 8.3f;
    [SerializeField] private float jumpSpeed = 15.7f;
    [SerializeField] private float maxFallSpeed = 7.62f;
    [SerializeField] private float jumpBufferTime = 0.1f;
    [SerializeField] private float dashDuration = 0.16f;
    [SerializeField] private float dashDistance = 2f;
    [SerializeField] private float dashCooldown = 0.4f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private LayerMask groundLayer;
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
    private bool isDashing;
    private float jumpBufferUntil = -1f;
    private float coyoteTimeUntil = -1f;
    private float jumpStartTime;
    private float dirX = 0f;
    private float facingDirection = -1f;
    private float dashDirection = 0f;
    private float nextDashTime = 0f;
    float dashSpeed = 0f;
    private int dashStepsRemaining = 0;
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<CapsuleCollider2D>();
        contactFilter.SetLayerMask(groundLayer);
        contactFilter.SetNormalAngle(45f, 135f);
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponentInChildren<Animator>();
    }
    void Update()
    {
        dirX = Input.GetAxisRaw("Horizontal");
        if (dirX != 0)
        {
            facingDirection = dirX;
        }
        jumpHeld = Input.GetKey(KeyCode.Space);
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpBufferUntil = Time.time + jumpBufferTime;
        }
        if (Input.GetKeyDown(KeyCode.LeftShift) && dashStepsRemaining == 0 && !dashRequested && Time.time >= nextDashTime)
        {
            dashRequested = true;
            dashDirection = facingDirection;
        }
        MoveAnimation();
    }
    void FixedUpdate()
    {
        UpdateGroundState();
        if (Move())
        {
            UpdateJump();
        }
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
        }
    }
    bool Move()
    {
        if (dashRequested)
        {
            dashRequested = false;
            if (CanDash())
            {
                StartDash();
            }
        }
        if (TryApplyDashStep()) return false;
        rb.velocity = new Vector2(dirX * moveSpeed, rb.velocity.y);
        spriteRenderer.flipX = facingDirection > 0f;
        return true;
    }
    private bool CanDash()
    {
        bool notDashing = dashStepsRemaining == 0;
        bool cooldownReady = Time.time >= nextDashTime;
        bool hasDashChance = isGrounded || !airDashUsed;
        return notDashing && cooldownReady && hasDashChance;
    }
    private bool TryApplyDashStep()
    {
        if (dashStepsRemaining == 0){
            isDashing = false;
            return false;
        }
        dashStepsRemaining--;
        isDashing = true;
        rb.velocity = new Vector2(dashDirection * dashSpeed, 0f);
        spriteRenderer.flipX = dashDirection > 0f;
        jumpBufferUntil = -1f;
        return true;
    }
    private void StartDash()
    {
        dashStepsRemaining = Mathf.Max(1, Mathf.RoundToInt(dashDuration / Time.fixedDeltaTime));
        dashSpeed = dashDistance / (dashStepsRemaining * Time.fixedDeltaTime);
        nextDashTime = Time.time + dashCooldown;
        if (!isGrounded)
        {
            airDashUsed = true;
        }
    }
    private void UpdateJump()
    {
        if (isGrounded && !jumpUsed)
        {
            coyoteTimeUntil = Time.time + coyoteTime;
        }
        if (jumpBufferUntil > Time.time && coyoteTimeUntil > Time.time)
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpSpeed);
            jumpUsed = true;
            jumpStartTime = Time.time;
            jumpBufferUntil = -1f;
            coyoteTimeUntil = -1f;
        }
        float elapsed = Time.time - jumpStartTime;
        if (jumpUsed && rb.velocity.y > 0f)
        {
            if (elapsed >= 0.08f && !jumpHeld)
            {
                rb.velocity = new Vector2(rb.velocity.x, 0);
            }
            else if (elapsed < 0.2f)
            {
                rb.AddForce(-Physics2D.gravity * rb.gravityScale * rb.mass);
            }
        }
    }
    private void MoveAnimation()
    {
        if (isDashing)
        {
            anim.SetInteger("state", 4); // Dash
            return;
        }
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
    private void LimitFallSpeed()
    {
        if (rb.velocity.y < -maxFallSpeed)
        {
            rb.velocity = new Vector2(rb.velocity.x, -maxFallSpeed);
        }
    }
}

