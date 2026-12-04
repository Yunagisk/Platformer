using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum LevelState
{
    Playing,
    Won,
    Lost
}
public class LevelFlow : MonoBehaviour
{
    [SerializeField] private LevelState currentState = LevelState.Playing;
    public bool TryWin()
    {
        if (currentState == LevelState.Playing)
        {
            currentState = LevelState.Won;
            return true;
        }
        return false;
    }
    public bool TryLose()
    {
        if (currentState == LevelState.Playing)
        {
            currentState = LevelState.Lost;
            return true;
        }
        return false;
    }
}
