using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using Quaternion = UnityEngine.Quaternion;
using Random = UnityEngine.Random;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

public class Player : MonoBehaviour
{
    #region --- Public Fields ---
    public Rigidbody2D rb;
    public float speed = 5f;
    public float jumpForce = 10f;
    public float gravityScale = 2.5f;
    public bool isFacingRight = true;
    public float attackRate = 2f;
    public int heal_number;
    public bool onCheckpoint;
    public Vector3 respawnPoint;
    public bool isImmuneToDamage = false;
    public GameObject graphics;
    #endregion

    #region --- Private Fields ---
    private bool _isGrounded = false;
    private bool _isIdle = true;
    private bool attackCombo = false;
    private bool isDead = false;
    private bool checkPointReached;
    private bool wasOnCheckpoint;
    private bool isMoving;

    private float coyoteTimeCounter;
    private float coyoteTime = 0.2f;
    private float nextAttackTime = 0f;
    private float comboTimer = 0f;

    private InputAction _moveAction;
    private InputAction _jumpAction;
    private InputAction _attackAction;
    private InputAction _healAction;

    private Vector3 _graphicsLastPosition;
    private Vector3 lastSafePosition;

    private Coroutine impactFrameCoroutine;
    private Coroutine healCoroutine;
    private Coroutine respawnCoroutine;
    private Coroutine blackScreenCoroutine;
    private Coroutine stepSoundCoroutine;
    #endregion

    #region --- Serialized Fields ---
    [SerializeField] private Animator _animator;
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private GameObject feet;
    [SerializeField] private GameObject attackSquare;
    [SerializeField] private GameObject attackCOl;
    [SerializeField] private GameObject hitEffect;
    [SerializeField] private GameObject follow;
    [SerializeField] private GameObject healParticles;
    [SerializeField] private GameObject blackScreen;
    [SerializeField] private GameObject CinemachineVirtualCamera;
    [SerializeField] private ParticleSystem _deathParticles;
    [SerializeField] private CameraFollow cameraFollow;
    #endregion
    
    #region --- Audio ---
    [SerializeField] private AudioSource _playerAudioSource;
    [SerializeField] private AudioClip attackSwish;
    [SerializeField] private AudioClip jump;
    [SerializeField] private AudioClip land;
    [SerializeField] private List<AudioClip> steps;
    [SerializeField] private AudioClip takeDamage;
    [SerializeField] private AudioClip attackImpactWall;
    [SerializeField] private AudioClip death;
    [SerializeField] private AudioClip checkpoint;
    #endregion

    #region --- Components ---
    private ColliderListener cl;
    private CinemachinePositionComposer cinemachinePositionComposer;
    private DamageFlash damageFlash;
    #endregion

    #region --- Events ---
    public delegate void Args(object sender, EventArgs e);
    public event Args CheckpointReached;
    public event Args CheckpointWanted;
    public event Args CheckpointLeft;
    #endregion

    #region --- Unity Lifecycle ---
    void Start()
    {
        damageFlash = GetComponent<DamageFlash>();
        cinemachinePositionComposer = CinemachineVirtualCamera.GetComponent<CinemachinePositionComposer>();
        cameraFollow = GameObject.Find("CameraFollow").GetComponent<CameraFollow>();
        cl = GetComponent<ColliderListener>();

        cl.Hit += OnHit;
        cl.CheckpointReached += ClOnCheckpointReached;
        cl.CheckpointLeft += ClOnCheckpointLeft;

        _moveAction = InputSystem.actions.FindAction("Move");
        _jumpAction = InputSystem.actions.FindAction("Jump");
        _attackAction = InputSystem.actions.FindAction("Attack");
        _healAction = InputSystem.actions.FindAction("Heal");

        _moveAction.Enable();
        _jumpAction.Enable();
        _attackAction.Enable();
        _healAction.Enable();

        respawnPoint = transform.position;
        wasOnCheckpoint = false;
        StartCoroutine(WalkVibrations());
        stepSoundCoroutine = StartCoroutine(StepSound());
        _deathParticles.Stop();
    }

    private void Update()
    {
        HandleMovementAndAnimation();
        Attack(_moveAction.ReadValue<Vector2>());
        HandleHealing();
        CheckIfDecorationInFront();
    }

    private void FixedUpdate()
    {
        CheckGrounded();
        ManageGravity();
        HandleHorizontalMovement();
        HandleJumping();
    }

    private void LateUpdate()
    {
        Vector2 moveInput = _moveAction.ReadValue<Vector2>();
        if (moveInput == Vector2.zero)
        {
            HealthFluidScript.instance.isMoving = false;
            rb.linearVelocityX = 0;
        }
        else
        {
            HealthFluidScript.instance.isMoving = true;
        }
    }
    #endregion

    #region --- Event Handlers ---
    private void ClOnCheckpointReached(object sender, EventArgs e)
    {
        CheckpointReached?.Invoke(this, EventArgs.Empty);
        checkPointReached = true;
    }

    private void ClOnCheckpointLeft(object sender, EventArgs e)
    {
        onCheckpoint = false;
        checkPointReached = false;
        CheckpointLeft?.Invoke(this, EventArgs.Empty);
    }

    private void OnHit(object sender, int amount, bool enemy, EventArgs e)
    {
        if (isImmuneToDamage) return;
        
        
        _animator.SetTrigger("Hit");

        if (enemy)
        {
            if (!isFacingRight)
                rb.AddForce(new Vector2(5,0), ForceMode2D.Impulse);
            else
                rb.AddForce(new Vector2(-5,0), ForceMode2D.Impulse);

            ImpactFrameFreeze(0.2f);
            graphics.GetComponent<CapsuleCollider2D>().enabled = true;
        }
        else
        {
            if (HealthFluidScript.instance.activeHearts.Count > 1)
            {
                RumbleManager.instance.Rumble(0.5f, 0.5f, 0.5f);
                blackScreen.GetComponent<Animator>().SetTrigger("BlackOff");
                _animator.StopPlayback();
                isDead = true;
                rb.bodyType = RigidbodyType2D.Static;
                blackScreenCoroutine = StartCoroutine(BlackScreenCoroutine());
            }
        }
        PlayAudioClip(takeDamage);
        HealthFluidScript.instance.Hit(amount);
        isImmuneToDamage = true;
        StartCoroutine(InjureFlashCoroutine(1.5f));
        StartCoroutine(ImmuneToDamageAfterHit());
    }
    #endregion

    #region --- Core Movement & Animation ---
    private void HandleMovementAndAnimation()
    {
        Vector2 moveInput = _moveAction.ReadValue<Vector2>();

        if ((moveInput.x > 0.2 || moveInput.x < -0.2) && _isGrounded)
            _animator.SetBool("isMoving", true);
        else if (moveInput.x != 0 && !_isGrounded)
        {
            _animator.SetBool("isMoving", false);
            _animator.SetBool("isFalling", true);
        }
        else
        {
            _animator.SetBool("isMoving", false);
            _animator.SetBool("isFalling", false);
        }

        if (rb.linearVelocityY > 0 && !_isGrounded)
            _animator.SetBool("isJumping", true);
        else if (rb.linearVelocityY < 0 && !_isGrounded)
        {
            _animator.SetBool("isJumping", false);
            _animator.SetBool("isFalling", true);
        }
        else
        {
            _animator.SetBool("isJumping", false);
            _animator.SetBool("isFalling", false);
        }

        if (_isGrounded && moveInput.y < -0.95 && checkPointReached && !isDead && !onCheckpoint)
        {
            CheckpointWanted?.Invoke(this, EventArgs.Empty);
            wasOnCheckpoint = true;
        }
    }
    
    private IEnumerator StepSound()
    {
        while (true)
        {
            Vector2 moveInput = _moveAction.ReadValue<Vector2>();
        
            // Only play step sound if player is moving, grounded, and not dead
            if (_isGrounded && !isDead && Mathf.Abs(moveInput.x) > 0.1f)
            {
                PlayAudioClip(steps[Random.Range(0, steps.Count)]);
            }
        
            // Wait for a short time before checking again
            yield return new WaitForSeconds(0.2f);
        }
    }

    private void HandleHorizontalMovement()
    {
        Vector2 moveInput = _moveAction.ReadValue<Vector2>();

        if (moveInput != Vector2.zero && !isDead)
        {
            Vector3 pos = transform.position;
            if (moveInput.x > 0.2) pos.x += 1f * speed;
            else if (moveInput.x < -0.2) pos.x -= 1f * speed;
            transform.position = pos;
        }
        isMoving = moveInput != Vector2.zero;

        if (_isGrounded) coyoteTimeCounter = coyoteTime;
        else coyoteTimeCounter -= Time.deltaTime;

        if (moveInput.x > 0 && isFacingRight) Turn();
        else if (moveInput.x < 0 && !isFacingRight) Turn();
    }

    private void HandleJumping()
    {
        if (_jumpAction.WasPressedThisFrame() && coyoteTimeCounter > 0f && !isDead)
        {
            rb.linearVelocityY = jumpForce;
            cinemachinePositionComposer.Damping.y = 1.3f;
            _isGrounded = false;
            PlayAudioClip(jump);
        }

        if (_jumpAction.WasReleasedThisFrame() && rb.linearVelocityY > 0 && !isDead)
        {
            rb.linearVelocityY *= 0.25f * Time.deltaTime;
            cinemachinePositionComposer.Damping.y = 2f;
            coyoteTimeCounter = 0f;
        }
    }
    public void Pogo(float jumpAmount = 10f)
    {
        // lerp the jump amount
        rb.linearVelocityY = Mathf.Lerp(jumpAmount/1.5f, jumpAmount, Time.deltaTime);
        cinemachinePositionComposer.Damping.y = 1.3f;
        HealthFluidScript.instance.IncreaseFluidAmount(10f);
        try
        {
            RumbleManager.instance.Rumble(0.5f, 0.5f, 0.2f);
        }
        catch (Exception e)
        {
            print(e.Message);
        }
    }
    #endregion

    #region --- Combat ---
    private void Attack(Vector2 moveInput)
    {
        if (!_attackAction.triggered || isDead) return;
        if (Time.time < nextAttackTime) return;

        nextAttackTime = Time.time + 1f / attackRate;
        PlayAudioClip(attackSwish);
        if (moveInput.y >= 0.95) UpAttack();
        else if (moveInput.y <= -0.95 && !_isGrounded) DownAttack();
        else SideAttack();
    }

    private void UpAttack()
    {
        _animator.SetTrigger("UpAttack");
        var pos = graphics.transform.position + new Vector3(0f, 0.8f, 0);
        var atk = Instantiate(attackSquare, pos, Quaternion.identity, graphics.transform);
        atk.transform.rotation = Quaternion.Euler(0, 0, -90);
        atk.GetComponent<PlayerAttackSquare>().attackDirection = PlayerAttackSquare.AttackDirection.Up;
        CheckForDirection(Vector2.up);
        Destroy(atk, 0.3f);
    }

    private void DownAttack()
    {
        _animator.SetTrigger("DownAttack");
        var pos = graphics.transform.position + new Vector3(0f, -0.7f, 0);
        var atk = Instantiate(attackSquare, pos, Quaternion.identity, graphics.transform);
        atk.transform.rotation = Quaternion.Euler(0, 0, 90);
        atk.GetComponent<PlayerAttackSquare>().attackDirection = PlayerAttackSquare.AttackDirection.Down;
        CheckForDirection(Vector2.down);
        Destroy(atk, 0.3f);
    }

    private void SideAttack()
    {
        _animator.StopPlayback();
        attackCombo = !attackCombo;
        _animator.SetTrigger(attackCombo ? "Attack" : "AttackCombo");

        Vector3 offset = !isFacingRight ? new Vector3(1f, 0f, 0) : new Vector3(-1f, 0f, 0);
        Quaternion rot = !isFacingRight ? Quaternion.Euler(0, 180, 0) : Quaternion.Euler(0, 0, 0);

        var atk = Instantiate(attackSquare, graphics.transform.position + offset, rot, graphics.transform);
        CheckForDirection(!isFacingRight ? Vector2.right : Vector2.left);
        Destroy(atk, 0.3f);
    }
    #endregion
    #region --- Healing ---
    private void HandleHealing()
    {
        if (_healAction.WasPressedThisFrame() && !isDead)
        {
            healCoroutine ??= StartCoroutine(HealRoutine());
        }
    }

    private IEnumerator HealRoutine()
    {
        healParticles.SetActive(true);
        _animator.SetBool("Heal", true);
        RumbleManager.instance.Rumble(0.1f, 0.1f, 0.1f);
        rb.bodyType = RigidbodyType2D.Static;
        yield return new WaitForSeconds(1f);
        HealthFluidScript.instance.Heal(heal_number);
        rb.bodyType = RigidbodyType2D.Dynamic;
        healParticles.SetActive(false);
        _animator.SetBool("Heal", false);
        healCoroutine = null;
    }
    #endregion

    #region --- Gravity & Physics ---
    private void CheckGrounded()
    {
        // check if the player is grounded by casting a ray downwards from the feet position
        RaycastHit2D hit = Physics2D.Raycast(feet.transform.position, Vector2.down, 0.1f, LayerMask.GetMask("Ground"));
        if (hit.collider != null) 
        {
            if (_isGrounded != true)
            {
                PlayAudioClip(land);
            }
            _isGrounded = true;
        }
        else 
        {        
            RaycastHit2D hit2 = Physics2D.Raycast(feet.transform.position, new Vector2(1,-1), 0.1f, LayerMask.GetMask("Ground"));
            RaycastHit2D hit3 = Physics2D.Raycast(feet.transform.position, new Vector2(-1,-1), 0.1f, LayerMask.GetMask("Ground"));

            if (hit2.collider != null || hit3.collider != null)
            {
                _isGrounded = true;
                return;
            }
            _isGrounded = false;
        }
    }

    private void ManageGravity()
    {
        // the player falls faster for every second he is in the air
        if (!_isGrounded) 
        {
            rb.linearVelocityY -= gravityScale * Time.deltaTime * rb.mass;
        }
        else 
        {
            if (isDead)
            {
                graphics.GetComponent<CapsuleCollider2D>().enabled = false;
            }
            else
            {
                graphics.GetComponent<CapsuleCollider2D>().enabled = true;
            }
            rb.linearVelocityY = 0;
            cinemachinePositionComposer.Damping.y = 2f;
        }
        if (!_isGrounded && rb.linearVelocityY < 0) 
        {
            if (cinemachinePositionComposer.Damping.y > 0.25f)
            {
                cinemachinePositionComposer.Damping.y -= 0.07f;
            }
        }

    }
    #endregion

    #region --- Death, Respawn & Checkpoints ---
    private IEnumerator BlackScreenCoroutine(bool death= false)
    {
        // cancel two instances
        if (blackScreenCoroutine != null)
        {
            StopCoroutine(blackScreenCoroutine);
        }

        if (death)
        {
            yield return new WaitForSeconds(2f);
            blackScreen.GetComponent<Animator>().SetTrigger("BlackOff");
        }
        else
        {
            yield return new WaitUntil(() =>
                blackScreen.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("BlackOnHurt"));
            rb.bodyType = RigidbodyType2D.Dynamic;
            isDead = false;
            graphics.transform.position = FindNearestWithTag("Safe Spot", graphics.transform.position).transform.position;
            graphics.GetComponent<CapsuleCollider2D>().enabled = true;
            // Face in the direction of the last safe position
            if (lastSafePosition.x > transform.position.x)
            {
                isFacingRight = false;
                Turn();
            }
            else
            {
                isFacingRight = true;
                Turn();
            }
        }
    }
    
    public IEnumerator CheckpointSlam()
    {
        yield return new WaitUntil(() => _animator.GetCurrentAnimatorStateInfo(0).IsName("CheckpointIdle"));
        PlayAudioClip(checkpoint);
    }

    private IEnumerator RespawnCoroutine(float waitTime)
    {
        var elapsedTime = 0f;
                while (elapsedTime < waitTime)
                {
                    elapsedTime += Time.deltaTime;
                    yield return null;
                }
                _deathParticles.Stop();
                _deathParticles.Clear();
                // check if coroutine is playing. If not, then play it
                if (stepSoundCoroutine != null)
                {
                    StopCoroutine(stepSoundCoroutine);
                }
                stepSoundCoroutine = StartCoroutine(StepSound());
                if (!Mathf.Approximately(_playerAudioSource.volume, 1))
                    _playerAudioSource.volume /= 1.5f;
                rb.bodyType = RigidbodyType2D.Dynamic;
                graphics.GetComponent<CapsuleCollider2D>().enabled = true;
                var vector3 = transform.position;
                vector3.x = respawnPoint.x;
                vector3.y = respawnPoint.y+0.1f;
                graphics.transform.position = vector3;
                lastSafePosition = vector3;
                isDead = false;
                if (wasOnCheckpoint)
                {
                    onCheckpoint = true;
                    _animator.SetTrigger("Checkpoint");
                }
                else
                {
                    _animator.SetTrigger("Respawn");
                }
                HealthFluidScript.instance.ResetHearts();
    }
    public void Die()
    {
        if (isDead) return; // Prevent multiple deaths

        isDead = true;
        _animator.SetTrigger("Die");
        _deathParticles.Play();
        rb.bodyType = RigidbodyType2D.Static;
        _animator.StopPlayback();
        _playerAudioSource.volume *= 1.5f;
        PlayAudioClip(death);
        if (stepSoundCoroutine != null)
        {
            StopCoroutine(stepSoundCoroutine);
        }

        // Camera + UI feedback
        blackScreen.GetComponent<Animator>().SetTrigger("BlackOn");
        RumbleManager.instance.Rumble(0.6f, 0.6f, 0.5f);

        // Start death sequence
        StartCoroutine(RespawnCoroutine(3f));

        blackScreenCoroutine = StartCoroutine(BlackScreenCoroutine(true));
    }

    #endregion

    #region --- Visual & Feedback Helpers ---
    private float originalTimeScale = 1f;
    private void Turn()
    {
        isFacingRight = !isFacingRight;
        graphics.transform.rotation = Quaternion.Euler(0, isFacingRight ? 0 : 180, 0);
    }

    private void CheckIfDecorationInFront()
    {
        RaycastHit hit;
        if (Physics.Raycast(follow.transform.position, Vector3.forward, out hit, 2f, LayerMask.GetMask("Decoration")))
        if (hit.collider != null)
        {
            var decor = hit.collider.gameObject;
            var spriteRend = decor.GetComponent<SpriteRenderer>();
            if (spriteRend != null)
            {
                var color = spriteRend.color;
                color.a = 0.5f;
                spriteRend.color = color;
            }
        }
    }

    private IEnumerator InjureFlashCoroutine(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            var color = _spriteRenderer.color;
            color.a = Mathf.Lerp(1f, 0f, Mathf.PingPong(elapsed * 5f, 1f));
            _spriteRenderer.color = color;
            elapsed += 0.1f;
            yield return new WaitForSeconds(0.1f);
        }
        var finalColor = _spriteRenderer.color;
        finalColor.a = 1f;
        _spriteRenderer.color = finalColor;
    }

    public void ImpactFrameFreeze(float duration)
    {
        if (impactFrameCoroutine != null) StopCoroutine(impactFrameCoroutine);
        // Ensure time scale is reset before starting new freeze
        Time.timeScale = originalTimeScale;
        impactFrameCoroutine = StartCoroutine(FrameFreeze(duration));
    }

    private IEnumerator FrameFreeze(float duration)
    {
        originalTimeScale = Time.timeScale;
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = originalTimeScale;
    }

    private IEnumerator WalkVibrations()
    {
        while (true)
        {
            if (_isGrounded && Mathf.Abs(rb.linearVelocityX) > 0.1f)
                RumbleManager.instance.Rumble(0.05f, 0.05f, 0.05f);
            yield return new WaitForSeconds(0.2f);
        }
    }
    
    public void PlayAudioClip(AudioClip clip) 
    {
        _playerAudioSource.pitch = Random.Range(0.9f, 1.1f);
        _playerAudioSource.PlayOneShot(clip);
    }

    private void CheckForDirection(Vector2 direction)
    {
        if (direction == Vector2.right || Vector2.left == direction)
        {
            var rayHit = Physics2D.Raycast(follow.transform.position, direction, 1.3f, LayerMask.GetMask("Ground"));
            if (rayHit.collider != null)
            {
                var hitEffectIns = Instantiate(hitEffect, rayHit.point - new Vector2(0f, 0.15f),
                    Quaternion.Euler(0, 0, Random.Range(0, 359)), graphics.transform);
                RumbleManager.instance.Rumble(0.25f, Random.Range(0.25f, 1.75f), 0.1f);
                PlayAudioClip(attackImpactWall);
                Destroy(hitEffectIns, 0.19f);
            }


        }
        else if (direction == Vector2.up)
        {
            var rayHit = Physics2D.Raycast(follow.transform.position, direction, 1f, LayerMask.GetMask("Ground"));
            if (rayHit.collider != null)
            {
                var hitEffectIns = Instantiate(hitEffect, rayHit.point, Quaternion.Euler(0, 0, Random.Range(0, 359)),
                    graphics.transform);
                RumbleManager.instance.Rumble(0.25f, Random.Range(0.25f, 1.75f), 0.1f);
                PlayAudioClip(attackImpactWall);
                Destroy(hitEffectIns, 0.19f);
            }


        }
        else if (direction == Vector2.down)
        {
            var rayHit = Physics2D.Raycast(follow.transform.position, direction, 1.5f, LayerMask.GetMask("Ground"));
            if (rayHit.collider != null)
            {
                var hitEffectIns = Instantiate(hitEffect, rayHit.point, Quaternion.Euler(0, 0, Random.Range(0, 359)),
                    graphics.transform);
                RumbleManager.instance.Rumble(0.25f, Random.Range(0.25f, 1.75f), 0.1f);
                PlayAudioClip(attackImpactWall);
                Destroy(hitEffectIns, 0.19f);
            }

        }
    }
    
    private IEnumerator ImmuneToDamageAfterHit()
    {
        yield return new WaitForSeconds(1.5f);
        isImmuneToDamage = false;
    }

    #endregion

    #region --- Utility Methods ---
    private GameObject FindNearestWithTag(string tagg, Vector3 position)
    {
        GameObject[] objects = GameObject.FindGameObjectsWithTag(tagg);
        if (objects.Length == 0) return null;

        GameObject nearest = null;
        float minDistance = Mathf.Infinity;

        foreach (GameObject obj in objects)
        {
            if (obj == null) continue;
            float distance = Vector3.Distance(position, obj.transform.position);
            if (distance < minDistance)
            {
                minDistance = distance;
                nearest = obj;
            }
        }

        return nearest;
    }
    #endregion
}
