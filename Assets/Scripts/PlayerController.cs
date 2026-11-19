using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public InputActionReference move;
    public InputActionReference jump;

    public Rigidbody2D rb;
    public Transform visual;
    public Transform feetPoint;
    public Vector2 groundCheckSize = new Vector2(0.7f, 0.1f);
    public LayerMask groundLayer;
    public LayerMask gapLayer;

    public float runSpeed = 11f;
    public float groundAcceleration = 90f;
    public float groundDeceleration = 70f;
    public float airAcceleration = 60f;
    public float airDeceleration = 25f;

    public float jumpVelocity = 17f;
    public float gravityUp = 4f;
    public float gravityDown = 6f;
    public float jumpCutMultiplier = 2f;
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.12f;
    public float maxFallSpeed = 24f;

    public float gapFallSpeed = 16f;
    public float gapFallAcceleration = 50f;

    public bool grounded;
    public bool inGap;

    float moveInput;
    bool jumpHeld;
    bool isJumping;
    float jumpBufferTimer;
    float coyoteTimer;
    float facing = 1f;

    void OnEnable()
    {
        move.action.Enable();
        jump.action.Enable();
    }

    void OnDisable()
    {
        move.action.Disable();
        jump.action.Disable();
    }

    void Update()
    {
        moveInput = move.action.ReadValue<Vector2>().x;
        jumpHeld = jump.action.IsPressed();

        if (jump.action.WasPressedThisFrame())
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
        Vector2 velocity = rb.linearVelocity;

        inGap = Physics2D.OverlapPoint(rb.position, gapLayer) != null;
        grounded = velocity.y <= 0.01f && Physics2D.OverlapBox(feetPoint.position, groundCheckSize, 0f, groundLayer) != null;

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
            accel = grounded ? groundAcceleration : airAcceleration;
        }
        else
        {
            accel = grounded ? groundDeceleration : airDeceleration;
        }

        velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed, accel * Time.fixedDeltaTime);

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            velocity.y = jumpVelocity;
            isJumping = true;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }

        if (inGap)
        {
            rb.gravityScale = 0f;
            velocity.y = Mathf.MoveTowards(velocity.y, -gapFallSpeed, gapFallAcceleration * Time.fixedDeltaTime);
        }
        else
        {
            if (velocity.y > 0f)
            {
                if (isJumping && !jumpHeld)
                {
                    rb.gravityScale = gravityUp * jumpCutMultiplier;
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

            velocity.y = Mathf.Max(velocity.y, -maxFallSpeed);
        }

        rb.linearVelocity = velocity;
    }
}
