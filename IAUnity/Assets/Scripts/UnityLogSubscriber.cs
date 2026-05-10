using CitosIALib.Tools;
using System;
using UnityEngine;

public class UnityLogSubscriber : MonoBehaviour
{
    private void OnEnable()
    {
        Log.OnLog += HandleLog;
    }

    private void OnDisable()
    {
        Log.OnLog -= HandleLog;
    }

    private void HandleLog(string message, ConsoleColor color)
    {
        Debug.Log(message);
    }
}