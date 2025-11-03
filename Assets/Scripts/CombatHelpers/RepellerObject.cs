using UnityEngine;
using Unity.Cinemachine;

public class RepellerObject : MonoBehaviour
{
    [SerializeField] private CinemachinePositionComposer cinemachinePositionComposer;

    [SerializeField] private GameObject hitEffect;
    [SerializeField] private float repellerForce = 10f;
    [SerializeField] private AudioClip pogoSound;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("PlayerAttack"))
        {
            
            Rigidbody2D playerRb = other.GetComponentInParent<Rigidbody2D>();
            var script = other.GetComponent<PlayerAttackSquare>();
            if (script != null && script.attackDirection == PlayerAttackSquare.AttackDirection.Down && playerRb != null)
            {
                var player = other.GetComponentInParent<Player>();
                player.Pogo(repellerForce);
                player.PlayAudioClip(pogoSound);
                var hitVFX = Instantiate(hitEffect, transform.position, Quaternion.identity);
                Destroy(hitVFX, 0.19f);
                
            }
        }
    }
}
