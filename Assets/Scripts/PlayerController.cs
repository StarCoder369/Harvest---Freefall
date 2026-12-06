using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour, IHittable
{
    public InputActionReference moveInputRef;
    public InputActionReference jumpInputRef;
    public InputActionReference dashInputRef;

    [Header("Sounds")]
    public AudioSource jumpSound;
    public float jumpMinVol = 0.17f;
    public float jumpMaxVol = 0.22f;

    public PlayerCombat combat;
    public Rigidbody2D rb;
    public Transform visual;
    public Transform feetPoint;
    public SpriteRenderer sprite;
    public Vector2 gndCheckSize = new(0.7f, 0.1f);
    public LayerMask gndLayer;
    public LayerMask gapLayer;

    public float runSpeed = 11f;
    public float gndAcceleration = 90f;
    public float gndDeceleration = 70f;
    public float airAcceleration = 60f;
    public float airDeceleration = 25f;

    public float jumpVelocity = 17f;
    public float gravityUp = 4f;
    public float gravityDown = 6f;
    public float jumpCutMult = 2f;
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.12f;
    public float maxFallSpeed = 24f;

    public float gapFallSpeed = 16f;
    public float gapFallAcceleration = 50f;

    public float dashSpeed = 32f;
    public float dashTime = 0.16f;
    public float dashCooldown = 0.35f;
    public float dashEndSpeed = 0.35f;
    public float dashBufferTime = 0.1f;
    public int dashCharges = 2;
    public bool dashInvulnerable;

    [Header("Health")]
    public float baseMaxHealth = 10f;
    public float invulnTime = 0.9f;
    public float hurtDrag = 18f;
    public float health;
    public float maxHealth;
    public bool dead;

    public bool grounded;
    public bool inGap;
    public bool dashing;
    public bool lockFacing;
    public float facing = 1f;
    public float moveMult = 1f;
    public float fallMult = 1f;
    public float jumpMult = 1f;
    public float forcedFallSpeed;
    public float preStepVelocityY;

    public System.Action<float, float> HealthChanged;
    public System.Action Died;

    float moveInput;
    bool jumpHeld;
    bool isJumping;
    float jumpBufferTimer;
    float coyoteTimer;
    float dashBufferTimer;
    float dashTimer;
    float dashCooldownTimer;
    int dashesLeft;
    Vector2 dashDir;

    float hurtTimer;
    float invulnTimer;
    float damageReduction;
    float armorMoveMult = 1f;
    int armorDashBonus;

    public int MaxDashes
    {
        get
        {
            return dashCharges + armorDashBonus;
        }
    }

    public int DashesLeft
    {
        get
        {
            return dashesLeft;
        }
    }

    public bool CoyoteActive
    {
        get
        {
            return coyoteTimer > 0f;
        }
    }

    void Awake()
    {
        maxHealth = baseMaxHealth;
        health = maxHealth;
        dashesLeft = dashCharges;

        if (sprite == null && visual != null)
        {
            sprite = visual.GetComponentInChildren<SpriteRenderer>();
        }
    }

    void Start()
    {
        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.Changed += RefreshArmor;
        }

        RefreshArmor();
        health = maxHealth;
        HealthChanged?.Invoke(health, maxHealth);
    }

    void OnDestroy()
    {
        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.Changed -= RefreshArmor;
        }
    }

    void OnEnable()
    {
        moveInputRef.action.Enable();
        jumpInputRef.action.Enable();
        dashInputRef.action.Enable();
    }

    void OnDisable()
    {
        moveInputRef.action.Disable();
        jumpInputRef.action.Disable();
        dashInputRef.action.Disable();
    }

    public void RefreshArmor()
    {
        ArmorData a = PlayerInventory.Instance != null ? PlayerInventory.Instance.armor : null;
        float newMax = baseMaxHealth + (a != null ? a.bonusHealth : 0f);

        if (!Mathf.Approximately(newMax, maxHealth))
        {
            health = Mathf.Clamp(health + (newMax - maxHealth), 1f, newMax);
            maxHealth = newMax;
        }

        damageReduction = a != null ? a.damageReduction : 0f;
        armorMoveMult = a != null ? a.moveSpeedMult : 1f;
        armorDashBonus = a != null ? a.extraDashes : 0;
        HealthChanged?.Invoke(health, maxHealth);
    }

    // ---------- Health ----------

    public void HitByEnemy(EnemyHit hit)
    {
        if (dead || invulnTimer > 0f || (dashing && dashInvulnerable))
        {
            return;
        }

        float dmg = Mathf.Max(0f, hit.damage * (1f - damageReduction));
        health = Mathf.Max(0f, health - dmg);
        invulnTimer = invulnTime;
        hurtTimer = Mathf.Clamp(hit.stun, 0.12f, 0.5f);

        if (dashing)
        {
            dashing = false;
            dashCooldownTimer = dashCooldown;
        }

        if (combat != null)
        {
            combat.CancelAction();
        }

        // knockback is applied here AND protected from the movement code for hurtTimer seconds
        isJumping = false;
        rb.linearVelocity = hit.knockback;

        HealthChanged?.Invoke(health, maxHealth);

        if (health <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (dead)
        {
            return;
        }

        health = Mathf.Min(maxHealth, health + amount);
        HealthChanged?.Invoke(health, maxHealth);
    }

    public void Kill()
    {
        if (dead)
        {
            return;
        }

        health = 0f;
        HealthChanged?.Invoke(health, maxHealth);
        Die();
    }

    void Die()
    {
        dead = true;
        dashing = false;
        Died?.Invoke();
    }

    // ---------- Update ----------

    void Update()
    {
        moveInput = moveInputRef.action.ReadValue<Vector2>().x;
        jumpHeld = jumpInputRef.action.IsPressed();

        if (jumpInputRef.action.WasPressedThisFrame())
        {
            jumpBufferTimer = jumpBufferTime;
        }
        else
        {
            jumpBufferTimer -= Time.unscaledDeltaTime;
        }

        if (dashInputRef.action.WasPressedThisFrame())
        {
            dashBufferTimer = dashBufferTime;
        }
        else
        {
            dashBufferTimer -= Time.unscaledDeltaTime;
        }

        if (!lockFacing && !dashing && hurtTimer <= 0f)
        {
            if (moveInput > 0.01f)
            {
                facing = 1f;
            }
            else if (moveInput < -0.01f)
            {
                facing = -1f;
            }
        }

        Vector3 scale = visual.localScale;
        scale.x = Mathf.Abs(scale.x) * facing;
        visual.localScale = scale;

        if (invulnTimer > 0f)
        {
            invulnTimer -= Time.deltaTime;
        }

        if (sprite != null)
        {
            sprite.enabled = invulnTimer <= 0f || dead || ((int)(Time.time * 20f) % 2 == 0);
        }
    }

    void FixedUpdate()
    {
        Vector2 vel = rb.linearVelocity;
        float dt = Time.fixedDeltaTime;

        inGap = Physics2D.OverlapPoint(rb.position, gapLayer) != null;

        grounded = vel.y <= 0.01f && Physics2D.OverlapBox(feetPoint.position, gndCheckSize, 0f, gndLayer) != null;

        if (hurtTimer > 0f)
        {
            hurtTimer -= dt;
        }

        if (grounded)
        {
            coyoteTimer = coyoteTime;
            isJumping = false;
            dashesLeft = MaxDashes;
        }
        else
        {
            coyoteTimer -= dt;
        }

        dashCooldownTimer -= dt;

        if (!dashing && hurtTimer <= 0f && dashBufferTimer > 0f && dashesLeft > 0 && dashCooldownTimer <= 0f)
        {
            StartDash();
        }

        if (dashing)
        {
            dashTimer -= dt;
            rb.gravityScale = 0f;
            vel = dashDir * dashSpeed;

            if (dashTimer <= 0f)
            {
                dashing = false;
                dashCooldownTimer = dashCooldown;
                vel = dashDir * dashSpeed * dashEndSpeed;
            }

            rb.linearVelocity = vel;
            preStepVelocityY = vel.y;
            return;
        }

        if (hurtTimer > 0f)
        {
            // knockback phase: no steering, only drag
            vel.x = Mathf.MoveTowards(vel.x, 0f, hurtDrag * dt);
        }
        else
        {
            float targetSpeed = moveInput * runSpeed * moveMult * armorMoveMult;
            float accel;

            if (Mathf.Abs(moveInput) > 0.01f)
            {
                accel = grounded ? gndAcceleration : airAcceleration;
            }
            else
            {
                accel = grounded ? gndDeceleration : airDeceleration;
            }

            vel.x = Mathf.MoveTowards(vel.x, targetSpeed, accel * dt);

            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                vel.y = jumpVelocity * jumpMult;
                isJumping = true;

                if (jumpSound != null)
                {
                    jumpSound.volume = Random.Range(jumpMinVol, jumpMaxVol);
                    jumpSound.Play();
                }

                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
            }
        }

        if (forcedFallSpeed > 0f)
        {
            rb.gravityScale = 0f;
            vel.y = -forcedFallSpeed;
        }
        else if (inGap && hurtTimer <= 0f)
        {
            rb.gravityScale = 0f;
            vel.y = Mathf.MoveTowards(vel.y, -gapFallSpeed * fallMult, gapFallAcceleration * dt);
        }
        else
        {
            float grav;

            if (vel.y > 0f)
            {
                if (isJumping && !jumpHeld)
                {
                    grav = gravityUp * jumpCutMult;
                }
                else
                {
                    grav = gravityUp;
                }
            }
            else
            {
                isJumping = false;
                grav = gravityDown;
            }

            rb.gravityScale = grav * fallMult;
            vel.y = Mathf.Max(vel.y, -maxFallSpeed);
        }

        rb.linearVelocity = vel;
        preStepVelocityY = vel.y;
    }

    void StartDash()
    {
        Vector2 dir = combat.aimDir;

        if (grounded && dir.y < 0f)
        {
            dir = new Vector2(dir.x >= 0f ? 1f : -1f, 0f);
        }

        dashDir = dir.normalized;
        dashing = true;
        dashTimer = dashTime;
        dashBufferTimer = 0f;
        dashesLeft--;
        isJumping = false;
        facing = dashDir.x >= 0f ? 1f : -1f;

        combat.CancelAction();
    }

    public void Bounce(float velY)
    {
        Vector2 vel = rb.linearVelocity;
        vel.y = velY;
        rb.linearVelocity = vel;

        isJumping = false;
        coyoteTimer = 0f;
        dashesLeft = MaxDashes;
    }

    public void SetVelocity(Vector2 vel)
    {
        rb.linearVelocity = vel;
    }

    public void SetVelocityX(float x)
    {
        Vector2 vel = rb.linearVelocity;
        vel.x = x;
        rb.linearVelocity = vel;
    }

    public void AddImpulse(Vector2 delta)
    {
        rb.linearVelocity += delta;
    }

    public void ClearJumpBuffer()
    {
        jumpBufferTimer = 0f;
    }
}
