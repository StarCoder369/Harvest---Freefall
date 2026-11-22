using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public InputActionReference moveInputRef;
    public InputActionReference jumpInputRef;
    public InputActionReference dashInputRef;

    public PlayerCombat combat;
    public Rigidbody2D rb;
    public Transform visual;
    public Transform feetPoint;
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
    public int dashCharges = 1;

    public bool grounded;
    public bool inGap;
    public bool dashing;
    public bool lockFacing;
    public float facing = 1f;
    public float moveMult = 1f;
    public float fallMult = 1f;
    public float forcedFallSpeed;
    public float preStepVelocityY;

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

    public bool CoyoteActive
    {
        get
        {
            return coyoteTimer > 0f;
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

        if (!lockFacing && !dashing)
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
    }

    void FixedUpdate()
    {
        Vector2 vel = rb.linearVelocity;

        inGap = Physics2D.OverlapPoint(rb.position, gapLayer) != null;

        grounded = vel.y <= 0.01f &&
            Physics2D.OverlapBox(
                feetPoint.position,
                gndCheckSize,
                0f,
                gndLayer
            ) != null;

        if (grounded)
        {
            coyoteTimer = coyoteTime;
            isJumping = false;
            dashesLeft = dashCharges;
        }
        else
        {
            coyoteTimer -= Time.fixedDeltaTime;
        }

        dashCooldownTimer -= Time.fixedDeltaTime;

        if (!dashing && dashBufferTimer > 0f && dashesLeft > 0 && dashCooldownTimer <= 0f)
        {
            StartDash();
        }

        if (dashing)
        {
            dashTimer -= Time.fixedDeltaTime;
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

        float targetSpeed = moveInput * runSpeed * moveMult;
        float accel;

        if (Mathf.Abs(moveInput) > 0.01f)
        {
            accel = grounded ? gndAcceleration : airAcceleration;
        }
        else
        {
            accel = grounded ? gndDeceleration : airDeceleration;
        }

        vel.x = Mathf.MoveTowards(
            vel.x,
            targetSpeed,
            accel * Time.fixedDeltaTime
        );

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            vel.y = jumpVelocity;
            isJumping = true;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }

        if (forcedFallSpeed > 0f)
        {
            rb.gravityScale = 0f;
            vel.y = -forcedFallSpeed;
        }
        else if (inGap)
        {
            rb.gravityScale = 0f;

            vel.y = Mathf.MoveTowards(
                vel.y,
                -gapFallSpeed * fallMult,
                gapFallAcceleration * Time.fixedDeltaTime
            );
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
        dashesLeft = dashCharges;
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
