using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
using UnityEngine.SceneManagement;


public class PlayerLife : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator anim;
    [SerializeField] private float deathY = -10f;
    private int currentLives = 3;
    public int CurrentLives { get { return currentLives; } }
    private bool isDead = false; 
    public event Action<int> HealthChanged;
    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
    }
    private void Update()
    {
        if(transform.position.y < deathY && !isDead)
        {
            Die();
        }
    }
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if(collision.gameObject.CompareTag("Trap")&&!isDead)
        {
           currentLives--;
           if(HealthChanged != null)
           {
                HealthChanged(currentLives);
           }
           if(currentLives <= 0)
            {
                Die();
            }
        }
    }
    private void Die()
    {
        if (isDead) return; 
        isDead = true;
        
        rb.bodyType = RigidbodyType2D.Static;
        anim.SetTrigger("death");
    }
    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
