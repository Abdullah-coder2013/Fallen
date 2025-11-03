using System;
using UnityEngine;


    public class ColliderListener : MonoBehaviour
    {
        public delegate void Args(object sender, EventArgs e);
        public delegate void HitArgs(object sender, int amount, bool isEnemy, EventArgs e);
        public event HitArgs Hit;
        public event Args CheckpointReached;
        public event Args CheckpointLeft;
        void Awake()
        {
            // Check if Collider is in another GameObject
            Collider2D collider = GetComponentInChildren<Collider2D>();
            if (collider.gameObject != gameObject)
            {
                ColliderBridge cb = collider.gameObject.AddComponent<ColliderBridge>();
                cb.Initialize(this);
            }
            
        }
        public void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Hazard"))
            {
                Hit?.Invoke(this, 1, false, EventArgs.Empty);
            }
            else if (collision.gameObject.CompareTag("Enemy") && !IsPlayerAttacking())
            {
                Hit?.Invoke(this, 1, true, EventArgs.Empty);
            }
        }

        private bool IsPlayerAttacking()
        {
            if (GameObject.FindGameObjectWithTag("PlayerAttack"))
            {
                return true;
            }
            return false;
        }
        
        public void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject.CompareTag("Checkpoint"))
            {
                print("Checkpoint reached");
                CheckpointReached?.Invoke(this, EventArgs.Empty);
            }

            // Only take damage from enemies if not currently attacking
            if (other.gameObject.CompareTag("Enemy") && !IsPlayerAttacking())
            {
                Hit?.Invoke(this, 1, true, EventArgs.Empty);
            }
            
        }

        public void OnTriggerExit2D(Collider2D other)
        {
            if (other.gameObject.CompareTag("Checkpoint"))
            {
                CheckpointLeft?.Invoke(this, EventArgs.Empty);
            }
        }

        public void OnCollisionExit2D(Collision2D other)
        {
            // if (other.gameObject.CompareTag("Ground"))
            // {
            //     // Access Player component in parent GameObject
            //     Player player = GetComponent<Player>();
            //     if (player != null)
            //     {
            //         player.SetGrounded(false);
            //     }
            // }
        }
    }
    
