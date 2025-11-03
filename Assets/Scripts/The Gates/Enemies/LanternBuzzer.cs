using System.Collections;
using UnityEngine;

public class LanternBuzzer : MonoBehaviour
{
    [SerializeField] private GameObject shockweb;
    [SerializeField] private GameObject movementRoom;
    private Player player;
    public float activationDistance = 3f;
    private bool isAggressive = false;
    private bool isSchocking = false;
    private Transform initialPosition;

    public float speed;
    private Coroutine attackCoroutine;
    private Coroutine idleMovementCoroutine;
    private Animator animator;
    [SerializeField] private ParticleSystem warnParticles;
    [SerializeField] private ParticleSystem shockParticles;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        animator = GetComponent<Animator>();
        player = GameObject.FindGameObjectWithTag("Player").GetComponent<Player>();
        initialPosition = transform;
    }

    // Update is called once per frame
    void Update()
    {
        Ai();
        if (isSchocking)
        {
             Vector2 randomPoint = Random.insideUnitCircle * 2f;
            Vector3 targetPosition = movementRoom.transform.position + new Vector3(randomPoint.x, randomPoint.y, 0);
            shockweb.transform.position = Vector3.MoveTowards(transform.position, targetPosition, Time.deltaTime * speed*10);
        }
    }

    private IEnumerator AttackPattern()
    {
        while (isAggressive)
        {
            animator.SetBool("Shock", true);
            warnParticles.Play();
            yield return new WaitForSeconds(1.4f); // Delay before shock
            warnParticles.Stop();
            shockweb.SetActive(true);
            isSchocking = true;
            shockParticles.Play();
            yield return new WaitForSeconds(1f); // Shock duration
            shockParticles.Stop();
            shockweb.SetActive(false);
            animator.SetBool("Shock", false);
            isSchocking = false;
            yield return new WaitForSeconds(4f); // Wait for 2 seconds before next attack
        }
    }

    private IEnumerator IdleMovement()
    {
        // Moves within the movementRoom boundaries when not aggressive
        while (!isAggressive)
        {
            Vector2 randomPoint = Random.insideUnitCircle * 2f;
            Vector3 targetPosition = movementRoom.transform.position + new Vector3(randomPoint.x, randomPoint.y, 0);
            // ease into target position
            while (Vector3.Distance(transform.position, targetPosition) > 0.1f && !isAggressive)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetPosition, Time.deltaTime * speed);
                yield return null;
            }
            yield return new WaitForSeconds(1.5f); // Move to a new position every 3 seconds
        }
    }
    
    private void Ai()
    {
        if (!Mathf.Approximately(transform.position.x, initialPosition.position.x) ||
            !Mathf.Approximately(transform.position.y, initialPosition.position.y))
        {
            transform.position = Vector3.MoveTowards(transform.position, initialPosition.position, Time.deltaTime * speed);
        }
        if (Vector3.Distance(transform.position, player.graphics.transform.position) <= activationDistance)
        {
            
            idleMovementCoroutine = null;
            isAggressive = true;
            activationDistance *= 2;
            if (attackCoroutine == null)
            {
                attackCoroutine = StartCoroutine(AttackPattern());
            }
        }
        else
        {
            isAggressive = false;
            shockweb.SetActive(false);
            isSchocking = false;
            if (attackCoroutine != null)
            {
                StopCoroutine(attackCoroutine);
                attackCoroutine = null;
            }
            if (idleMovementCoroutine == null)
            {
                idleMovementCoroutine = StartCoroutine(IdleMovement());
            }
        }
    }
}
