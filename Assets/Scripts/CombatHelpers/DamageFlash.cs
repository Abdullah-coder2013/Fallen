using System;
using System.Collections;
using UnityEngine;

public class DamageFlash : MonoBehaviour
{
    [ColorUsage(true,true)]
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashTime = 0.25f;
    
    private SpriteRenderer spriteRenderer;
    private Material material;
    public Coroutine flashCoroutine;

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        material = spriteRenderer.material;
    }

    public void CallDamageFlash()
    {
        flashCoroutine = StartCoroutine(Flash());
    }

    private IEnumerator Flash()
    {
        SetFlashColor();
        float currentFlashAmount = 0f;
        float elapsedTime = 0f;
        while (elapsedTime < flashTime)
        {
            elapsedTime += Time.deltaTime;
            currentFlashAmount = Mathf.Lerp(1f, 0f, elapsedTime / flashTime);
            material.SetFloat("_FlashAmount", currentFlashAmount);
            yield return null;
        }
    }
    
    private void SetFlashColor()
    {
        material.SetColor("_FlashColor", flashColor);
    }
}
