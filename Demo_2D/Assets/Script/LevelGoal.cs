using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LevelGoal : MonoBehaviour
{
    private bool isWon = false;
    [SerializeField] private GameObject winPanel;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            if(isWon) return;
            if(collision.gameObject.GetComponent<Collector>().Apples >= 3)
            {
                isWon = true;
                winPanel.SetActive(true);
                Debug.Log("Level Complete!");
            }
            else
            {
                Debug.Log("Collect more apples to complete the level!");
            }
        }
    }
}
