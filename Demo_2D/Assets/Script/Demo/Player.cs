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
    private Rigidbody2D rb;
    private CapsuleCollider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private ContactFilter2D contactFilter;
    private Animator anim;

    private bool isGrounded;
    private bool jumpUsed;
    private float jumpBufferUntil=-1f;
    private float coyoteTimeUntil=-1f;
    private float dirX = 0f;
    void Start()
    {
        rb= GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<CapsuleCollider2D>();
        contactFilter.SetLayerMask(groundLayer);
        contactFilter.SetNormalAngle(45f, 135f);
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponentInChildren<Animator>();
    }
    void Update()
    {
        dirX = Input.GetAxisRaw("Horizontal");
        if(Input.GetKeyDown(KeyCode.Space))
        {
            jumpBufferUntil = Time.time + jumpBufferTime;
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
        bool wasGrounded = isGrounded;
        isGrounded=bodyCollider.IsTouching(contactFilter);
        if(isGrounded&&(!wasGrounded||rb.velocity.y<=0.01f))
        {
            jumpUsed = false;
        }
        if(isGrounded&&!jumpUsed)
        {
            coyoteTimeUntil = Time.time + coyoteTime;
        }
        if(jumpBufferUntil > Time.time && coyoteTimeUntil > Time.time)
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpSpeed);
            jumpUsed = true;
            jumpBufferUntil=-1f;
            coyoteTimeUntil=-1f;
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

