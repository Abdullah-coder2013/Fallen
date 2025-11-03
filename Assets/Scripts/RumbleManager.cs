using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class RumbleManager : MonoBehaviour
{
    public static RumbleManager instance;
    private Gamepad pad;

    private Coroutine stopRumble;
    
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    private void OnApplicationQuit()
    {
        if (pad != null)
        {
            pad.SetMotorSpeeds(0f, 0f);
        }
    }

    public void Rumble(float lowFrequency, float highFrequency, float duration)
    {
        if (Gamepad.current != null)
        {
            print("RRRRRUMBLE");
            pad = Gamepad.current;
            pad.SetMotorSpeeds(lowFrequency, highFrequency);
            if (stopRumble != null)
            {
                StopCoroutine(stopRumble);
            }
            stopRumble = StartCoroutine(StopRumbleCoroutine(duration, pad));
        }
    }
    
    private IEnumerator StopRumbleCoroutine(float waitTime, Gamepad pad)
    {
        float elapsedTime = 0f;
        while (elapsedTime < waitTime)
        {
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        if (pad != null)
        {
            pad.SetMotorSpeeds(0f, 0f);
        }
    }
    
}
