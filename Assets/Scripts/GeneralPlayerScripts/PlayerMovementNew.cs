using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

public class PlayerMovementNew : MonoBehaviour
{
    // Movement
    public float MoveSpeed = 10f;
    public float JumpSpeed = 20f;
    public float FallSpeed = 20f;
    public float OriginalFallSpeed = 20f;
    public Rigidbody2D rb;

    
    // Dash
    
    [SerializeField] private bool canDash = true;
    [SerializeField] private float horizontalDash = 15f;
    [SerializeField] private float verticalDash = 15f;
    [SerializeField] private bool dashOnCooldown = false;
    [SerializeField] private bool cupheadDash = false;

    
    // Health / Combat
    
    [SerializeField] public int hp = 3;
    [SerializeField] private float hitStunLength = 0.5f;
    [SerializeField] private float iFramesLength = 1.0f;

    private float initialHitStunLength;
    private float initialIFramesLength;

    public bool hit = false;
    public bool iFrames = false;
    public bool isParrying = false;
    public int parriesUsed = 0;

    
    // Input State (one-frame flags)
    
    private Vector2 inputMovement;
    public Vector2 aim = Vector2.zero;
    public bool jump;
    public bool dashed;
    public bool parry;
    public bool activeAbility;

    
    // Animation / Visuals
    
    public Animator anim;
    public Animator camAnim;
    public SpriteRenderer playerDashSprite;
    public SpriteRenderer playerParry;
    public AnimationClip parryClip;
    public AnimationClip introAnim;

    private int currentAnim;

    
    // Objects / Effects
    
    public GameObject guns;
    public GameObject phantomDissolve;
    public GameObject phantomSmokeScreen;
    public GameObject stageSelect;

    
    // Input / Player
    
    public PlayerInput playerInput;
    public int controllerNum;
    private InputDevice gamepad;

    
    // State
    
    private bool controlsLocked = false;
    private bool flashComplete = false;
    private bool waitingForFlash = false;
    public bool stageSelectionHappening = false;

    
    // Audio
    
    public AudioSource audioSource;
    public AudioClip dashFX;
    public AudioClip jumpFX;
    public AudioClip gotHitFX;
    public AudioClip deathFX;
    public AudioClip parryFX;

    
    // Score
    
    public ScoreTracker scoreTracker;

    // Unity Lifecycle
    public virtual void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        initialHitStunLength = hitStunLength;
        initialIFramesLength = iFramesLength;
    }

    public virtual void Update()
    {
        ResolveScoreTracker();
        HandleIntroLock();
        HandleInvincibilityVisuals();

        if (CanAct())
        {
            HandleMovement();
            HandleJump();
            HandleDash();
        }

        HandleParry();
        HandleTimers();
        HandleDeath();
    }

    private void LateUpdate()
    {
        ResetOneFrameInputs();
    }


    // Input Callbacks

    public void OnMove(InputAction.CallbackContext context)
    {
        inputMovement = context.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        jump = context.action.triggered;
    }

    public void OnDash(InputAction.CallbackContext context)
    {
        dashed = context.action.triggered;
    }

    public void OnParry(InputAction.CallbackContext context)
    {
        parry = context.action.triggered;
    }

    public void OnActive(InputAction.CallbackContext context)
    {
        activeAbility = context.action.triggered;
    }

    public void Aiming(InputAction.CallbackContext context)
    {
        aim = context.ReadValue<Vector2>();
    }


    // Core Logic

    private bool CanAct()
    {
        return !hit && !isParrying;
    }

    private void HandleMovement()
    {
        UpdateColliderIfNeeded();
        UpdateFacing();
        UpdateRunningAnimation();

        transform.position += transform.right * inputMovement.x * MoveSpeed * Time.deltaTime;
    }

    private void HandleJump()
    {
        if (IsGrounded())
        {
            canDash = true;
            anim.SetBool("Falling", false);

            if (jump)
            {
                audioSource.PlayOneShot(jumpFX);
                rb.AddForce(Vector2.up * JumpSpeed, ForceMode2D.Impulse);
            }
        }

        ClampFallSpeed();
        anim.SetBool("Falling", Mathf.Abs(rb.linearVelocity.y) > 0.05f);
    }

    private void HandleDash()
    {
        if (canDash && dashed)
        {
            StartCoroutine(Dash());
            anim.SetTrigger("Dashing");
            changeCollider();
        }
    }

    private void HandleParry()
    {
        if (parry && parriesUsed < 1 && !isParrying)
            StartCoroutine(Parry());
    }

    private void HandleTimers()
    {
        if (iFrames && !hit)
        {
            iFramesLength -= Time.deltaTime;
            if (iFramesLength <= 0f)
                EndIFrames();
        }
        else if (iFrames && hit)
        {
            hitStunLength -= Time.deltaTime;
            if (hitStunLength <= 0f)
                EndHitStun();
        }
        else
        {
            flashComplete = false;
        }
    }

    private void HandleDeath()
    {
        if (hp > 0 || stageSelectionHappening) return;

        stageSelectionHappening = true;
        audioSource.PlayOneShot(deathFX);

        if (GetComponent<Rattles>() != null)
            scoreTracker.PhantomPoint();
        else
            scoreTracker.RattlesPoint();

        stageSelect.SetActive(true);
        anim.Play("Dead");

        foreach (Transform child in transform)
            child.gameObject.SetActive(false);

        enabled = false;
    }

    // Helpers
    private bool IsGrounded()
    {
        return Mathf.Abs(rb.linearVelocity.y) < 0.01f;
    }

    private void ClampFallSpeed()
    {
        if (rb.linearVelocity.y < -20f)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -20f);
    }

    private void UpdateFacing()
    {
        if (aim != Vector2.zero) return;

        if (inputMovement.x < 0)
            transform.localScale = new Vector3(-1, 1, 1);
        else if (inputMovement.x > 0)
            transform.localScale = new Vector3(1, 1, 1);
    }

    private void UpdateRunningAnimation()
    {
        anim.SetBool("Running", inputMovement.x != 0);
    }

    private void UpdateColliderIfNeeded()
    {
        int animHash = anim.GetCurrentAnimatorStateInfo(0).shortNameHash;
        if (currentAnim != animHash)
        {
            changeCollider();
            currentAnim = animHash;
        }
    }

    private void ResolveScoreTracker()
    {
        if (scoreTracker == null)
            scoreTracker = FindObjectOfType<ScoreTracker>();
    }

    private void EndIFrames()
    {
        iFrames = false;
        iFramesLength = initialIFramesLength;
    }

    private void EndHitStun()
    {
        hit = false;
        hitStunLength = initialHitStunLength;
    }

    private void ResetOneFrameInputs()
    {
        jump = false;
        dashed = false;
        parry = false;
        activeAbility = false;
    }

    private void HandleInvincibilityVisuals()
    {
        if (!iFrames)
        {
            GetComponent<SpriteRenderer>().color = Color.white;
            return;
        }

        if (!waitingForFlash && !flashComplete)
            StartCoroutine(WaitForFlash());

        if (flashComplete)
            GetComponent<SpriteRenderer>().color = Color.gray;
    }

    private void HandleIntroLock()
    {
        if (controlsLocked) return;

        if (anim.GetCurrentAnimatorClipInfo(0)[0].clip != introAnim)
            return;

        controlsLocked = true;
        playerInput.enabled = false;

        foreach (Transform child in transform)
            child.gameObject.SetActive(false);

        StartCoroutine(WaitForIntroAnim());
    }

    // Coroutines

    IEnumerator Dash()
    {
        audioSource.PlayOneShot(dashFX);
        dashOnCooldown = true;
        canDash = false;
        playerDashSprite.color = Color.grey;

        rb.linearVelocity = new Vector2(
            inputMovement.x * horizontalDash,
            inputMovement.y * verticalDash
        );

        yield return new WaitForSeconds(cupheadDash ? 0.3f : 0.75f);

        dashOnCooldown = false;
    }

    IEnumerator Parry()
    {
        isParrying = true;
        parriesUsed++;
        anim.Play("Parry", 0);
        audioSource.PlayOneShot(parryFX);

        yield return new WaitForSeconds(parryClip.length * 2f);

        playerParry.color = Color.red;
        isParrying = false;
    }

    IEnumerator WaitForFlash()
    {
        waitingForFlash = true;
        yield return new WaitForSeconds(0.333f);
        flashComplete = true;
        waitingForFlash = false;
    }

    IEnumerator WaitForIntroAnim()
    {
        yield return new WaitForSeconds(anim.GetCurrentAnimatorStateInfo(0).length);

        foreach (Transform child in transform)
            if (child != phantomSmokeScreen.transform)
                child.gameObject.SetActive(true);

        playerInput.enabled = true;
        gamepad = Gamepad.all[controllerNum];
        playerInput.SwitchCurrentControlScheme(gamepad);

        controlsLocked = false;
    }

    // Public API

    public void changeCollider()
    {
        Destroy(GetComponent<PolygonCollider2D>());
        gameObject.AddComponent<PolygonCollider2D>();
    }

    public void Damaged()
    {
        audioSource.PlayOneShot(gotHitFX);

        Gamepad controller = Gamepad.all[controllerNum];
        controller.SetMotorSpeeds(0.3f, 1f);
        StartCoroutine(RumbleEnd(controller, 0.3f));

        iFrames = true;
        hit = true;
        anim.Play("Hit", 0);
        camAnim.SetTrigger("DamageTaken");
    }

    IEnumerator RumbleEnd(Gamepad controller, float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        controller.SetMotorSpeeds(0f, 0f);
    }
}
