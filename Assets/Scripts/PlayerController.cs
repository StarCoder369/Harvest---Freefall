
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public InputActionReference moveInputRef;
    public InputActionReference jumpInputRef;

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

    public int stompDmg = 1;
    public float stompBounceVel = 16f;
    public float stompMinFallSpeed = 2f;

    public float stompHitstop = 0.05f;
    public float stompShake = 0.6f;

    public bool grounded;
    public bool inGap;

    float moveInput;
    bool jumpHeld;
    bool isJumping;
    float jumpBufferTimer;
    float coyoteTimer;
    float preStepVelocityY;
    float facing = 1f;

    void OnEnable()
    {
        moveInputRef.action.Enable();
        jumpInputRef.action.Enable();
    }

    void OnDisable()
    {
        moveInputRef.action.Disable();
        jumpInputRef.action.Disable();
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

        if (moveInput > 0.01f)
        {
            facing = 1f;
        }
        else if (moveInput < -0.01f)
        {
            facing = -1f;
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
        }
        else
        {
            coyoteTimer -= Time.fixedDeltaTime;
        }

        float targetSpeed = moveInput * runSpeed;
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

        if (inGap)
        {
            rb.gravityScale = 0f;

            vel.y = Mathf.MoveTowards(
                vel.y,
                -gapFallSpeed,
                gapFallAcceleration * Time.fixedDeltaTime
            );
        }
        else
        {
            if (vel.y > 0f)
            {
                if (isJumping && !jumpHeld)
                {
                    rb.gravityScale = gravityUp * jumpCutMult;
                }
                else
                {
                    rb.gravityScale = gravityUp;
                }
            }
            else
            {
                isJumping = false;
                rb.gravityScale = gravityDown;
            }

            vel.y = Mathf.Max(vel.y, -maxFallSpeed);
        }

        rb.linearVelocity = vel;
        preStepVelocityY = vel.y;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        Stompable target =
            collision.collider.GetComponentInParent<Stompable>();

        if (target == null)
        {
            return;
        }

        if (preStepVelocityY > -stompMinFallSpeed)
        {
            return;
        }

        ContactPoint2D contact = collision.GetContact(0);

        if (contact.normal.y < 0.5f)
        {
            return;
        }

        Stomp(target);
    }

    void Stomp(Stompable target)
    {
        Vector2 velocity = rb.linearVelocity;
        velocity.y = stompBounceVel;
        rb.linearVelocity = velocity;

        isJumping = false;
        coyoteTimer = 0f;

        target.TakeStomp(stompDmg);

        TimeManager.Instance.Hitstop(stompHitstop);
        ScreenShake.Instance.Shake(stompShake);
    }
}
