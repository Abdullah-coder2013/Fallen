using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

public class ForestCrawler : MonoBehaviour {

    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;
    private Rigidbody2D rb; 
    public float speed = 2f;
    public float jumpDistance = 4f;
    public float detectionDistance = 6f;
    public float jumpForce;
    private Player player;
    private bool isGrounded;
    private Coroutine attackCoroutine;
    public float gravityScale;
    [SerializeField] private GameObject feet;
    private bool aggro;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = Object.FindFirstObjectByType<Player>();
        rb = GetComponent<Rigidbody2D>();
    }

    // Update is called once per frame
    void Update()
    {
        Ai();
        
    }

    private void FixedUpdate()
    {
        CheckGround();
        ManageGravity();
        
    }

    private void MoveIdle() {
        
        transform.position = Vector3.MoveTowards(transform.position, endPoint.position, speed * Time.deltaTime);
        if (Vector3.Distance(transform.position, endPoint.position) < 0.1f) {
            endPoint.position = startPoint.position;
            startPoint.position = transform.position;
        }
    }

    private void ManageGravity()
    {
        if (!isGrounded)
        {
            // Apply gravity only when not grounded
            rb.linearVelocity += Vector2.down * (gravityScale * Time.fixedDeltaTime);
        }
        else if (rb.linearVelocity.y < 0)
        {
            // Reset vertical velocity when grounded and moving downward
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);
        }
    }

    private void Pounce()
    {
        // Calculate direction to player (with some upward component)
        Vector2 toPlayer = player.graphics.transform.position - transform.position;
        Vector2 jumpDirection = new Vector2(toPlayer.x, 1f).normalized;
        
        // Apply a single jump force
        rb.linearVelocity = Vector2.zero; // Reset any existing velocity
        rb.AddForce(jumpDirection * jumpForce, ForceMode2D.Impulse);
        
        // Wait until the crawler is grounded again
        
    }
    
    private void CheckGround()
    {
        // Increase the raycast distance and add multiple raycasts for better detection
        float rayLength = 0.2f; // Increased from 0.1f
        float raySpacing = 0.2f; // Space between raycasts
        int hitCount = 0;
        int totalRays = 3; // Number of rays to cast (center, left, right)
        
        // Cast multiple rays across the width of the crawler
        for (int i = 0; i < totalRays; i++)
        {
            float offset = (i - (totalRays - 1) * 0.5f) * raySpacing;
            Vector2 rayOrigin = new Vector2(
                feet.transform.position.x + offset,
                feet.transform.position.y
            );
            
            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, rayLength, LayerMask.GetMask("Ground"));
            Debug.DrawRay(rayOrigin, Vector2.down * rayLength, Color.red);
            
            if (hit.collider != null)
            {
                hitCount++;
            }
        }
        
        // Consider grounded if at least one ray hit the ground
        isGrounded = hitCount > 0;
    }
    
    private IEnumerator Active()
    {
        while (aggro)
        {
            yield return new WaitUntil(() => isGrounded);
            Pounce();
            Vector2 toPlayer = player.graphics.transform.position - transform.position;
            transform.position = Vector3.MoveTowards(transform.position, -toPlayer, speed * Time.deltaTime);
            yield return new WaitForSeconds(1f);
        }
        
    }

    private void Ai()
    {
        if (rb.linearVelocityY == 0 && !isGrounded)
        {
            isGrounded = true;
        }
            
        if (Vector3.Distance(transform.position, player.graphics.transform.position) <= detectionDistance)
        {
            aggro = true;
            if (attackCoroutine == null)
                attackCoroutine = StartCoroutine(Active());
        }
        else
        {
            if (aggro)
            {
                aggro = true;
                if (attackCoroutine == null)
                    attackCoroutine = StartCoroutine(Active());
            }

            if (aggro) return;
            MoveIdle();
        }
    }
    
    }
