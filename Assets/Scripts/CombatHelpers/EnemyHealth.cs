using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public float initialHealth;
    private float health;
    public float hitShare = 3;
    public float knockbackForce = 15f;

    private SpriteRenderer sr;
    private DamageFlash damageFlash;
    [SerializeField] private GameObject hitEffect;

    [SerializeField] private GameObject hitTwoEfect;

    private Coroutine knockBackCor;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        damageFlash = GetComponent<DamageFlash>();
        sr = GetComponent<SpriteRenderer>();
        health = initialHealth;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("PlayerAttack"))
        {
            health -= initialHealth / hitShare;
            HealthFluidScript.instance.IncreaseFluidAmount(10f);
            var hitVFX = Instantiate(hitEffect, transform.position, Quaternion.identity);
            var hitVFX2 = Instantiate(hitTwoEfect, transform.position, Quaternion.identity);
            Destroy(hitVFX, 0.19f);
            
            Destroy(hitVFX2, 0.34f);
            damageFlash.CallDamageFlash();
            RumbleManager.instance.Rumble(UnityEngine.Random.Range(0.15f, 0.25f), UnityEngine.Random.Range(0.15f, 0.25f), 0.15f);
            // knockback enemy strongly away from player
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                Vector2 knockbackDirection = (transform.position - other.transform.position).normalized;
                rb.linearVelocity = Vector2.zero; // Reset velocity for consistent knockback
                var knockbackVector2 = new Vector2(knockbackDirection.x * knockbackForce, knockbackDirection.y * knockbackForce);
                rb.linearVelocity = knockbackVector2;
                if (knockBackCor != null)
                {
                    StopCoroutine(knockBackCor);
                }
                knockBackCor = StartCoroutine(KnockBack());
            }
            // player knockback with transform position
            PlayerKnockback(other.gameObject);
            // freeze player for a short duration
            other.transform.parent.transform.parent.GetComponent<Player>().ImpactFrameFreeze(0.1f);
            
            if (health <= 0)
            {
                Destroy(gameObject);
            }
        }
    }

    private void PlayerKnockback(GameObject playerAttackSquare)
    {
        var direction = playerAttackSquare.GetComponent<PlayerAttackSquare>().attackDirection;
        Rigidbody2D rb = playerAttackSquare.transform.parent.gameObject.GetComponent<Rigidbody2D>();
        // only up, left, right directions, because repeller object does the down knockback
        switch (direction)
        {
            case PlayerAttackSquare.AttackDirection.Up:
                var knockbackVector = new Vector2(0, knockbackForce / 1.5f);
                rb.linearVelocity = Vector2.zero;
                rb.linearVelocity = knockbackVector;
                break;
            case PlayerAttackSquare.AttackDirection.Left:
                var knockbackVectorLeft = new Vector2(0, knockbackForce / 1.5f);
                rb.linearVelocity = Vector2.zero;
                rb.linearVelocity = knockbackVectorLeft;
                break;
            case PlayerAttackSquare.AttackDirection.Right:
                var knockbackVectorRight = new Vector2(0, knockbackForce / 1.5f);
                rb.linearVelocity = Vector2.zero;
                rb.linearVelocity = knockbackVectorRight;
                break;
        }
    }
    
    private IEnumerator KnockBack()
    {
        yield return new WaitForSeconds(0.15f);
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
