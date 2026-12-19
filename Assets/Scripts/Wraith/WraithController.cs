using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class WraithController : MonoBehaviour
{
    public static WraithController instance;

    [Header("references")]
    public Animator anim;
    public SpriteRenderer sr;

    [Header("health")]
    public int health = 100;

    [Header("move settings")]
    public float maxInputSpeed = 8f;
    public float jumpForce = 10f;
    public bool canInputMove = true;
    private float horizontalInput;
    private float verticalInput;
    private bool canDoubleJump = true;
    private bool facingRight = true;
    public bool FacingRight => facingRight;
    private Rigidbody2D rb;

    [Header("snappy movement")]
    public float acceleration = 80f;
    public float deceleration = 100f;
    public float turnAcceleration = 140f;

    [Header("ground check")]
    public LayerMask groundLayer;
    public Transform groundCheck;
    public float groundCheckRadius = 0.1f;
    public bool isGrounded;
    private bool lastGroundedCheck;

    [Header("ledges")]
    public float dropThroughTime = 0.25f;
    private bool isDroppingThrough = false;
    private Collider2D playerCol;

    [Header("getting hit")]
    public float invincibilityDuration = 1f;
    public float upKnockback = 3f;
    private bool isInvincible = false;

    [Header("particles")]
    public ParticleSystem trailParticle;
    public ParticleSystem jumpDustParticle;
    public ParticleSystem jumpParticle;
    public float jumpParticleDuration = 0.4f;
    private Coroutine jumpParticleRoutine;
    private ParticleSystem trailParticleLeft;

    private Interactable currentInteractable;
    private PlayerControls controls;
    
    [Header("SoulLink")]
    public GameObject soulLinkRotator;
    public Animator indicatorAnim;
    public bool indicatorCanMove = true;
    public SoulLink soulLink;
    private bool couldMoveLastFrame = true;
    

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        rb = GetComponent<Rigidbody2D>();
        playerCol = GetComponent<Collider2D>();
        controls = new PlayerControls();

        SetUpTrails();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        controls.Player.Enable();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        controls.Player.Disable();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        //transform.position = Vector3.zero;
    }
    
    private float inputLockUntil;
    public bool CanMove => canInputMove && Time.time >= inputLockUntil;

    public void LockInput(float duration)
    {
        inputLockUntil = Mathf.Max(inputLockUntil, Time.time + duration);
    }
    
    private void Update()
    {
        // pause and interact
        if (controls.Player.Pause.WasPressedThisFrame() && !UIManager.instance.gameIsPaused)
        {
            UIManager.instance.PauseSequence();
        }

        if (currentInteractable != null && controls.Player.Interact.WasPressedThisFrame())
        {
            currentInteractable.Interact();
        }

        if (controls.Player.SoulLink.WasPressedThisFrame())
        {
            soulLink.LookForTarget();
            anim.SetTrigger("Cast");
            indicatorAnim.SetTrigger("Flash");
        }
        Vector2 moveVector = controls.Player.Move.ReadValue<Vector2>();
        horizontalInput = moveVector.x;
        verticalInput = moveVector.y;

        // animation + sprite facing
        anim.SetInteger("hInput", (int)rb.linearVelocity.x);
        if (horizontalInput != 0)
        {
            facingRight = horizontalInput > 0;
            sr.flipX = !facingRight;
            
            
        }
        
        UpdateTrail();

        // track regaining movement BEFORE the early return, or the transition is never seen
        bool canMoveNow = CanMove;
        if (canMoveNow && !couldMoveLastFrame)
            indicatorCanMove = true;
        couldMoveLastFrame = canMoveNow;

        if (!CanMove)
            return;
        
        //SOUL LINK reposition
        if (indicatorCanMove && moveVector != Vector2.zero)
        {
            float angle = Mathf.Atan2(-moveVector.x, moveVector.y) * Mathf.Rad2Deg;
            angle = Mathf.Round(angle / 45f) * 45f;
            soulLinkRotator.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
        
        // jump / double jump
        if (controls.Player.Jump.WasPressedThisFrame())
        {
            if (isGrounded)
            {
                Jump();
            }
            else if (canDoubleJump)
            {
                Jump();
                canDoubleJump = false;
            }
        }

        // drop through ledges
        if (controls.Player.DropThrough.WasPressedThisFrame() && isGrounded && !isDroppingThrough)
        {
            StartCoroutine(DropThroughLedges());
        }
    }

    // two trail systems: one normal, one mirrored
    private void SetUpTrails()
    {
        trailParticleLeft = Instantiate(trailParticle, trailParticle.transform.parent);
        trailParticleLeft.name = trailParticle.name + " (Left)";

        trailParticle.GetComponent<ParticleSystemRenderer>().flip = Vector3.zero;
        trailParticleLeft.GetComponent<ParticleSystemRenderer>().flip = new Vector3(1f, 0f, 0f);

        // world space
        var mainRight = trailParticle.main;
        mainRight.simulationSpace = ParticleSystemSimulationSpace.World;
        var mainLeft = trailParticleLeft.main;
        mainLeft.simulationSpace = ParticleSystemSimulationSpace.World;

        trailParticle.Play();
        trailParticleLeft.Play();
    }

    private void UpdateTrail()
    {
        bool shouldEmit = horizontalInput != 0 && isGrounded;

        var emissionRight = trailParticle.emission;
        var emissionLeft = trailParticleLeft.emission;
        emissionRight.enabled = shouldEmit && facingRight;
        emissionLeft.enabled = shouldEmit && !facingRight;
    }

    private void Jump()
    {
        anim.SetTrigger("jump");
        jumpDustParticle.Play();

        // set velocity directly so jump height is uniform regardless of mass
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

        if (jumpParticleRoutine != null) StopCoroutine(jumpParticleRoutine);
        jumpParticleRoutine = StartCoroutine(JumpParticleCoroutine());
    }

    public void JumpStarParticleCaller(bool useVelocityCheck = true)
    {
        if (jumpParticleRoutine != null) StopCoroutine(jumpParticleRoutine);
        jumpParticleRoutine = StartCoroutine(JumpParticleCoroutine(useVelocityCheck));
    }

    private IEnumerator JumpParticleCoroutine(bool useVelocityCheck = true)
    {
        jumpParticle.Play();

        float timer = 0f;
        while (timer < jumpParticleDuration && (!useVelocityCheck || rb.linearVelocity.y > 0.1f))
        {
            timer += Time.deltaTime;
            yield return null;
        }

        jumpParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        jumpParticleRoutine = null;
    }

    private void FixedUpdate()
    {
        // physics movement
        Vector2 velocity = rb.linearVelocity;

        if (horizontalInput != 0 && CanMove)
        {
            float targetSpeed = Mathf.Sign(horizontalInput) * maxInputSpeed;
            float accelToUse = acceleration;

            // extra snappy when switching directions
            if (Mathf.Sign(velocity.x) != Mathf.Sign(horizontalInput) && Mathf.Abs(velocity.x) > 0.1f)
                accelToUse = turnAcceleration;

            velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed, accelToUse * Time.fixedDeltaTime);
            rb.linearVelocity = velocity;
        }
        else if (isGrounded)
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0f, deceleration * Time.fixedDeltaTime);
            rb.linearVelocity = velocity;
        }

        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        // just landed
        if (isGrounded && !lastGroundedCheck)
        {
            jumpDustParticle.Play();
            canDoubleJump = true;
        }
        lastGroundedCheck = isGrounded;
    }

    private IEnumerator DropThroughLedges()
    {
        Collider2D ledgeCol = Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius + 0.05f,
            LayerMask.GetMask("Ledges")
        );

        if (ledgeCol == null)
            yield break;

        isDroppingThrough = true;
        Physics2D.IgnoreCollision(playerCol, ledgeCol, true);

        yield return new WaitForSeconds(dropThroughTime);

        Physics2D.IgnoreCollision(playerCol, ledgeCol, false);
        isDroppingThrough = false;
    }

    // ---------------- triggers: interactables + getting hit  vvvv

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Interactable interactable = collision.GetComponent<Interactable>();
        if (interactable != null)
            currentInteractable = interactable;

        EnemyBullet hit = collision.GetComponent<EnemyBullet>();
        if (hit == null)
            return;

        TakeHit(hit.damage, hit.knockbackForce, collision.transform.position);
        anim.SetTrigger("hurt");

        if (hit.stunTime > 0)
            StartCoroutine(StunCoroutine(hit.stunTime));

        Destroy(hit.gameObject, 0.1f);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        Interactable interactable = collision.GetComponent<Interactable>();
        if (interactable != null && interactable == currentInteractable)
            currentInteractable = null;
    }

    public void TakeHit(int damage, float knockbackForce, Vector2 hitSourcePos)
    {
        if (isInvincible)
            return;

        health -= damage;
        if (health <= 0)
            Die();

        StartCoroutine(InvincibilityCoroutine());

        // push away from whatever hit, horizontally
        float xDiff = transform.position.x - hitSourcePos.x;
        float knockDirX;
        if (Mathf.Abs(xDiff) > 0.01f)
            knockDirX = Mathf.Sign(xDiff);
        else
            knockDirX = facingRight ? -1f : 1f;

        rb.linearVelocity = Vector2.zero;
        rb.AddForce(new Vector2(knockDirX * knockbackForce, upKnockback), ForceMode2D.Impulse);
    }

    private IEnumerator InvincibilityCoroutine()
    {
        isInvincible = true;
        float flashInterval = 0.08f;
        float timer = 0f;

        while (timer < invincibilityDuration)
        {
            sr.enabled = !sr.enabled;
            yield return new WaitForSecondsRealtime(flashInterval);
            timer += flashInterval;
        }

        sr.enabled = true;
        isInvincible = false;
    }

    private IEnumerator StunCoroutine(float stunTime)
    {
        canInputMove = false;
        yield return new WaitForSeconds(stunTime);
        canInputMove = true;
    }

    public void Die()
    {
        canInputMove = false;
        isInvincible = true;
        UIManager.instance.DieSequence();
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}