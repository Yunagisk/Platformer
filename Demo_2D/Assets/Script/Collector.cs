using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.UI;

public class Collector : MonoBehaviour
{
    private int apples = 0;
    public int Apples { get { return apples; } }
    public event Action<int> OnAppleCollected;
    [SerializeField] private Text applesText;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Apple"))
        {
            Destroy(collision.gameObject);
            apples++;
            applesText.text = "Apples: " + apples;
        }
    }
    
}
