using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

public class PlayerMovement : MonoBehaviour
{
    public float MoveSpeed = 10f;
    public float JumpSpeed = 20f;
    public float FallSpeed = 20f;
    public float OriginalFallSpeed = 20f;
    public Rigidbody2D rb;
    [SerializeField] private bool canDash = true;
    [SerializeField] private float horizontalDash = 15f;
    [SerializeField] private float verticalDash = 15f;
    [SerializeField] private bool dashOnCooldown = false;
    [SerializeField] private bool cupheadDash = false;
    [SerializeField] private float dashTime = 0.25f;
    [SerializeField] private bool canJump = true;
    [SerializeField] public int hp = 3;
    public GameObject playerAttack;
    private Vector2 inputMovement;
    public bool dashed = false;
    public bool attacked = false;
    public bool flashComplete = false;
    public bool waitingForFlash = false;
    public Animator anim;
    public Animator camAnim;
    public int currentAnim = 0;
    public bool hit = false;
    public bool iFrames = false;
    public SpriteRenderer playerDashSprite;
    public SpriteRenderer playerParry;
    public SpriteRenderer passive;
    public SpriteRenderer active;
    public GameObject winText;
    public bool parry = false;
    public bool isParrying = false;
    public AnimationClip parryClip;
    public int parriesUsed = 0;
    public bool activeAbility = false;
    public GameObject guns;
    public GameObject phantomDissolve;
    [SerializeField] private float hitStunLength = 0.5f;
    [SerializeField] private float iFramesLength = 1.0f;
    private float initialHitStunLength;
    private float initialIFramesLength;
    public bool jump = false;
    public float timeChange;
    public Vector2 aim = Vector2.zero;
    public ScoreTracker scoreTracker;
    public GameObject hitParticle;
    public PlayerInput playerInput;
    private bool controlsLocked = false;
    public AnimationClip introAnim;
    public GameObject phantomSmokeScreen;
    public GameObject stageSelect;
    public int controllerNum;
    InputDevice gamepad;
    public bool stageSelectionHappening = false;

    
    [Header("Wavedash Settings")]
    // How fast the horizontal slide is when you land from an aerial dash
    [SerializeField] private float wavedashSlideSpeed = 22f;
    // How quickly the wavedash slide friction slows you to a stop (higher = faster stop)
    [SerializeField] private float wavedashFriction = 18f;
    // Window in seconds after landing where the wavedash boost is applied
    [SerializeField] private float wavedashLandingWindow = 0.1f;

    // Tracks whether a dash was started while airborne (to know whether to wavedash on land)
    private bool isAerialDashing = false;

    private float dashDirectionX = 1f;

    private bool isWavedashing = false;
    // ────────────────────────────────────────────────────────────────────────────

    [Header("Sound FXs")]
    public AudioClip dashFX;
    public AudioClip jumpFX;
    public AudioClip attackFX;
    public AudioClip gotHitFX;
    public AudioClip deathFX;
    public AudioClip parryFX;
    public AudioClip parryHitFX;
    public AudioSource audioSource;

    public virtual void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        initialHitStunLength = hitStunLength;
        initialIFramesLength = iFramesLength;
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        inputMovement = context.ReadValue<Vector2>();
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

    public void OnJump(InputAction.CallbackContext context)
    {
        jump = context.action.triggered;
    }

    public void Aiming(InputAction.CallbackContext context)
    {
        aim = context.ReadValue<Vector2>();
    }

    public virtual void Update()
    {
        if (scoreTracker == null)
        {
            scoreTracker = GameObject.FindObjectOfType<ScoreTracker>();
        }
        if (anim.GetCurrentAnimatorClipInfo(0)[0].clip == introAnim && !controlsLocked)
        {
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);
            }
            gameObject.GetComponent<PlayerInput>().enabled = false;
            StartCoroutine(WaitForIntroAnim());
        }
        if (iFrames)
        {
            if (!waitingForFlash && !flashComplete)
            {
                StartCoroutine(WaitForFlash());
            }
            else if (flashComplete)
            {
                this.gameObject.GetComponent<SpriteRenderer>().color = Color.gray;
            }
        }
        else if (!flashComplete && iFrames)
        {
           
        }
        else
        {
            this.gameObject.GetComponent<SpriteRenderer>().color = Color.white;
        }
        if (canDash)
        {
            playerDashSprite.color = Color.white;
        }
        if (!hit & !isParrying)
        {
            if (currentAnim != anim.GetCurrentAnimatorStateInfo(0).shortNameHash)
            {
                changeCollider();
            }
            currentAnim = anim.GetCurrentAnimatorStateInfo(0).shortNameHash;

            float inputX = inputMovement.x;
            if (inputX != 0)
            {
                anim.SetBool("Running", true);
            }
            else
            {
                anim.SetBool("Running", false);
            }

           
            if (!isWavedashing)
            {
                if (inputX < 0 && aim == Vector2.zero)
                    this.gameObject.transform.localScale = new Vector3(-1f, 1f, 1f);
                else if (inputX > 0 && aim == Vector2.zero)
                    this.gameObject.transform.localScale = new Vector3(1f, 1f, 1f);

                transform.position += transform.right * inputX * MoveSpeed * Time.deltaTime;
            }
           

            float inputY = inputMovement.y;
            if (rb.linearVelocity.y == 0 && dashOnCooldown == false && canJump == true)
            {
                canDash = true;
                anim.SetBool("Falling", false);
            }
            if (rb.linearVelocity.y == 0 && jump && canJump == true)
            {
                audioSource.PlayOneShot(jumpFX);
                rb.AddForce(transform.up * JumpSpeed, ForceMode2D.Impulse);
            }
            if (rb.linearVelocity.y < -20f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -20f);
            }
            if (rb.linearVelocity.y < -0.05f || rb.linearVelocity.y > 0.05f)
            {
                anim.SetBool("Falling", true);
            }
            if ((canDash == true) & (dashed == true))
            {
                StartCoroutine(Dash());
                anim.SetTrigger("Dashing");
                changeCollider();
            }
        }

        if (hp <= 0 && !stageSelectionHappening)
        {
            audioSource.PlayOneShot(deathFX);
            PlayerMovement[] players = FindObjectsOfType<PlayerMovement>();
            foreach (PlayerMovement player in players)
            {
                stageSelectionHappening = true;
            }
            if (this.gameObject.GetComponent<Rattles>() != null)
            {
                scoreTracker.PhantomPoint();
            }
            else
            {
                scoreTracker.RattlesPoint();
            }
            if (scoreTracker.player1Score >= scoreTracker.firstTo || scoreTracker.player2Score >= scoreTracker.firstTo)
            {
                // game over
            }
            else
            {
                stageSelect.SetActive(true);
            }
            anim.Play("Dead");
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);
            }
            this.enabled = false;
        }

        if (parry && parriesUsed < 1 && !isParrying)
        {
            StartCoroutine(Parry());
        }

        if (iFrames && !hit)
        {
            iFramesLength -= Time.deltaTime;
            if (iFramesLength <= 0f)
            {
                iFrames = false;
                iFramesLength = initialIFramesLength;
                Debug.Log(iFramesLength);
            }
        }
        else if (iFrames && hit)
        {
            hitStunLength -= Time.deltaTime;
            if (hitStunLength <= 0)
            {
                hit = false;
                hitStunLength = initialHitStunLength;
            }
        }
        else
        {
            flashComplete = false;
        }
    }

    private void LateUpdate()
    {
        jump = false;
        dashed = false;
        activeAbility = false;
        parry = false;
    }

    
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isAerialDashing) return;

        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                isAerialDashing = false;
                StopCoroutine(nameof(Dash));          // cut the aerial dash short
                rb.gravityScale = 1f;                 // restore gravity immediately
                dashOnCooldown = false;
                StartCoroutine(WavedashSlide());
                break;
            }
        }
    }
    

    IEnumerator Dash()
    {
        audioSource.PlayOneShot(dashFX);
        playerDashSprite.color = Color.grey;

       
        Vector2 dashDirection = inputMovement;

        
        if (dashDirection.magnitude < 0.2f)
            dashDirection = transform.localScale.x > 0 ? Vector2.right : Vector2.left;

        dashDirection.Normalize();


        dashDirectionX = dashDirection.x >= 0 ? 1f : -1f;

        
        if (Mathf.Abs(dashDirection.x) > 0.1f)
            transform.localScale = new Vector3(dashDirectionX, 1f, 1f);
      

        rb.linearVelocity = Vector2.zero;
        float originalGravity = rb.gravityScale;
        rb.gravityScale = 0f;
        canDash = false;

        bool airborne = !IsGrounded();

        isAerialDashing = airborne && dashDirection.y <= 0f;

        if (!cupheadDash)
        {
            float timer = 0f;
            while (timer < dashTime)
            {
                if (airborne)
                {
                   
                    rb.linearVelocity = new Vector2(
                        dashDirection.x * horizontalDash,
                        dashDirection.y * verticalDash
                    );

                }
                else
                {
                    
                    rb.linearVelocity = new Vector2(dashDirection.x * horizontalDash, dashDirection.y * verticalDash);
                }

                timer += Time.deltaTime;

               
                if (airborne && rb.linearVelocity.y <= 0 && IsGrounded())
                {
                    isAerialDashing = false;

                    StartCoroutine(WavedashSlide());
                    break;
                }

                yield return null;
            }

            rb.gravityScale = originalGravity;
            isAerialDashing = false;
            dashOnCooldown = false;
        }
        else
        {
            GameObject decoy = Instantiate(phantomDissolve, transform.position, Quaternion.identity);
            GetComponent<SpriteRenderer>().enabled = false;
            guns.SetActive(false);
            iFrames = true;

            rb.linearVelocity = new Vector2(
                dashDirection.x * horizontalDash,
                dashDirection.y * verticalDash
            );

            yield return new WaitForSeconds(0.3f);

            iFrames = false;
            isAerialDashing = false;
            GetComponent<SpriteRenderer>().enabled = true;
            guns.SetActive(true);
            rb.gravityScale = originalGravity;

            yield return new WaitForSeconds(0.45f);

            Destroy(decoy);
            dashOnCooldown = false;
            // ─────────────────────────────────────────────────────────────────────
        }
    }

    
    IEnumerator WavedashSlide()
    {
        isWavedashing = true;
        anim.SetBool("Running", true); // keep running anim during slide for feedback

        // Give the burst of horizontal speed
        rb.linearVelocity = new Vector2(dashDirectionX * wavedashSlideSpeed, 0f);

        // Bleed the speed off smoothly using MoveTowards each frame
        while (Mathf.Abs(rb.linearVelocity.x) > 0.1f && IsGrounded())
        {
            float newX = Mathf.MoveTowards(rb.linearVelocity.x, 0f, wavedashFriction * Time.deltaTime);
            rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
            yield return null;
        }

        // Clean stop player retakes full control
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        isWavedashing = false;
        anim.SetBool("Running", false);
    }
    

    bool IsGrounded()
    {
        return rb.linearVelocity.y == 0;
        
    }

    public void changeCollider()
    {
        Destroy(gameObject.GetComponent<PolygonCollider2D>());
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

    public IEnumerator WaitForFlash()
    {
        waitingForFlash = true;
        yield return new WaitForSeconds(0.333f);
        flashComplete = true;
        waitingForFlash = false;
    }

    public IEnumerator Parry()
    {
        isParrying = true;
        parriesUsed = parriesUsed + 1;
        anim.Play("Parry", 0);
        audioSource.PlayOneShot(parryFX);
        yield return new WaitForSeconds(parryClip.length * 2f);
        if (parriesUsed >= 1)
        {
            playerParry.color = Color.red;
        }
        isParrying = false;
    }

    public void iFrameTimer(float iFramesLength)
    {
        Debug.Log(iFramesLength);
        bool running = true;
        while (running)
        {
            
        }
    }

    public IEnumerator Rumble()
    {
        Debug.Log("Tried to Rumble");
        Gamepad controller = Gamepad.current;
        if (controller != null)
        {
            Debug.Log("Found controller");
            controller.SetMotorSpeeds(0.25f, 1f);
        }
        yield return new WaitForSeconds(10f);
        if (controller != null)
        {
            // controller.SetMotorSpeeds(0f, 0f);
        }
    }

    public IEnumerator WaitForIntroAnim()
    {
        controlsLocked = true;
        yield return new WaitForSeconds(anim.GetCurrentAnimatorStateInfo(0).length);
        foreach (Transform child in transform)
        {
            if (child != phantomSmokeScreen.transform)
            {
                child.gameObject.SetActive(true);
            }
        }
        var testing = gameObject.GetComponent<PlayerInput>();
        Debug.Log(testing);
        gameObject.GetComponent<PlayerInput>().enabled = true;
        var gamepads = Gamepad.all;
        gamepad = gamepads[controllerNum];
        Debug.Log(gamepad);
        this.GetComponent<PlayerInput>().SwitchCurrentControlScheme(gamepad);
        controlsLocked = false;
    }

    public IEnumerator RumbleEnd(Gamepad controller, float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        controller.SetMotorSpeeds(0f, 0f);
    }
}