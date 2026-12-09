using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpSpeed = 5.5f;
    [SerializeField] private float jumpBufferTime = 0.1f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private LayerMask groundLayer;
    private CapsuleCollider2D bodyCollider;
    private ContactFilter2D groundFilter;
    private float jumpBufferedUntil = -1;
    private float canJumpUntil = -1;
    private bool jumpUsed;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator anim;

    private bool isGrounded;
    private float dirX = 0f;
    void Start()
    {
        rb= GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponentInChildren<Animator>();
        bodyCollider = GetComponent<CapsuleCollider2D>();
        groundFilter.SetLayerMask(groundLayer);
        groundFilter.SetNormalAngle(45f, 135f);
    }
    void Update()
    {
        dirX = Input.GetAxisRaw("Horizontal");
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpBufferedUntil = Time.time + jumpBufferTime;
        }
        MoveAnimation();
    }
    void FixedUpdate()
    {
        Move();
        UpdateJump();
    }
    void Move()
    {
        rb.velocity = new Vector2(dirX * moveSpeed, rb.velocity.y);

        if (dirX > 0) spriteRenderer.flipX = false;
        if (dirX < 0) spriteRenderer.flipX = true;
    }
    private void UpdateJump()
    {
        bool touchingFloor = bodyCollider.IsTouching(groundFilter);
        if (touchingFloor && rb.velocity.y <= 0.01f)
        {
            jumpUsed = false;
        }
        isGrounded = touchingFloor && !jumpUsed;

        if (isGrounded)
        {
            canJumpUntil = Time.time + coyoteTime;
        }

        bool hasJumpInput = Time.time <= jumpBufferedUntil;
        bool canStillJump = Time.time <= canJumpUntil;

        if (hasJumpInput && canStillJump && !jumpUsed)
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpSpeed);
            jumpUsed = true;
            isGrounded = false;
            jumpBufferedUntil = -1;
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
}

