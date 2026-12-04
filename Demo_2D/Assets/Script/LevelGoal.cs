using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LevelGoal : MonoBehaviour
{
    [SerializeField] private LevelFlow levelFlow;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private Text levelHint;
    private const int requiredApples = 3;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            int appleCount = collision.GetComponent<Collector>().Apples; 
            if(appleCount< requiredApples)
            {
                levelHint.text = "还差 " + (requiredApples - appleCount) + " 个苹果才能完成关卡!";
            }
            else if(appleCount >= requiredApples && levelFlow.TryWin())
            {
                winPanel.SetActive(true);
            }
        }
    }
}
