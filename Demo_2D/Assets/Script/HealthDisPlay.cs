using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HealthDisPlay : MonoBehaviour
{
    [SerializeField] private Text HealthText;
    [SerializeField] private PlayerLife playerLife;
    public void UpdateHealth(int currentLives)
    {
        HealthText.text = "Health: " + currentLives + "/3";
    }
    private void OnEnable()
    {
        playerLife.HealthChanged += UpdateHealth;
        UpdateHealth(playerLife.CurrentLives);
    }
    private void OnDisable()
    {
        playerLife.HealthChanged -= UpdateHealth;
    }
}
