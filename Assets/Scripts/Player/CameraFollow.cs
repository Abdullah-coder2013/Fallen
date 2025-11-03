using System;
using System.Collections;
using UnityEngine;


public class CameraFollow : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private Transform _player;

    [SerializeField] private Player player;
    [Header("Flip Rotation Stats")] [SerializeField]
    private float _flipRotationTime = 0.5f;

    private Coroutine _turnCoroutine;
    
    private bool isFacingRight = true;

    private void Update()
    {
        transform.position = _player.position;
        isFacingRight = player.isFacingRight;
        
    }

    public void CallTurn()
    {
        _turnCoroutine = StartCoroutine(FlipYLerp());
    }
    
    private IEnumerator FlipYLerp() 
    {
        float startRotation = transform.localEulerAngles.y;
        float endRotationAmount = DetermineEndRotation();
        float yRotation = 0f;
        float elepsedTime = 0f;
        while (elepsedTime < _flipRotationTime) 
        {
            yRotation = Mathf.Lerp(startRotation, endRotationAmount, (elepsedTime / _flipRotationTime));
            transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
            elepsedTime += Time.deltaTime;
            yield return null;
        }
    }
    
    private float DetermineEndRotation() 
    {
        if (isFacingRight) 
        {
            
            return 180f;
        }
        else 
        {
            return 0f;
        }
    }
}
