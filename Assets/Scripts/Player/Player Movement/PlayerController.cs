/**
 *  Script adapted from Generalist Programmer's Unity 2D platformer movement script tutorial:
 *  https://generalistprogrammer.com/tutorials/unity-2d-platformer-movement-script-complete-tutorial
 */

// TODO: uncomment code related to moving platforms & one-way platforms when implemented

using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Configuration")]
    [Tooltip("Maximum horizontal movement speed")]
    public float moveSpeed = 8f;
    
    [Tooltip("Acceleration rate when speeding up")]
    public float acceleration = 50f;
    
    [Tooltip("Deceleration rate when slowing down")]
    public float deceleration = 50f;
    
    [Tooltip("Air acceleration (typically lower than ground)")]
    public float airAcceleration = 30f;
    
    [Tooltip("Air deceleration (typically lower than ground)")]
    public float airDeceleration = 30f;
    
    [Header("Jump Configuration")]
    [Tooltip("Jump action")]
    public InputAction jumpAction;

    [Tooltip("Maximum jump height in Unity units")]
    public float jumpHeight = 4f;
    
    [Tooltip("Time to reach jump apex (affects gravity)")]
    public float jumpTimeToApex = 0.4f;

    [Header("Advanced Jump Settings")]
    [Tooltip("Minimum jump height (short tap)")]
    public float minJumpHeight = 1.5f;
    
    [Tooltip("Maximum time to hold jump for full height")]
    public float maxJumpHoldTime = 0.3f;
    
    [Tooltip("Grace period for jumping after leaving ground")]
    public float coyoteTime = 0.1f;
    
    [Tooltip("Input buffer time for jumps")]
    public float jumpBufferTime = 0.1f;
    
    [Tooltip("Enable double jump ability")]
    public bool allowDoubleJump = false;
    
    [Tooltip("Enable variable jump height based on input duration")]
    public bool allowVariableJumpHeight = true;
    
    [Tooltip("Velocity multiplier when jump is released early")]
    [Range(0.1f, 1f)]
    public float jumpCutoffFactor = 0.5f;
    
    [Header("Physics Configuration")]
    [Tooltip("Gravity multiplier when moving upward")]
    public float gravityScale = 1f;
    
    [Tooltip("Gravity multiplier when falling (makes falling feel snappier)")]
    public float fallGravityScale = 1.5f;
    
    [Tooltip("Maximum falling speed")]
    public float maxFallSpeed = 20f;
    
    [Header("Advanced Features")]
    public bool enableWallJump = true;
    public bool enableLedgeGrab = true;
    public bool enableMovingPlatforms = true;
    public Vector2 wallJumpForce = new Vector2(15f, 18f);
    public float wallSlideSpeed = 2f;
    
    [Header("Collision Detection")]
    [Tooltip("Layers considered as ground")]
    public LayerMask groundLayerMask = 8;

    public LayerMask wallLayerMask = 8;

    [Tooltip("Distance to check for ground below character")]
    public float groundCheckDistance = 0.1f;
    
    [Tooltip("Number of raycasts for ground detection")]
    [Range(1, 5)]
    public int groundCheckRayCount = 3;
    
    [Tooltip("Maximum angle considered as ground (in degrees)")]
    [Range(0f, 90f)]
    public float maxGroundAngle = 45f;

    [Header("Debug Settings")]
    [Tooltip("Show debug rays in scene view")]
    public bool showDebugRays = true;
    
    // Core components
    private Rigidbody2D rb2d;
    private BoxCollider2D boxCollider;
    private AdvancedCollisionDetection collisionDetector;
    
    // Movement state
    [Header("Movement State")]
    public Vector2 velocity;
    public bool isGrounded;
    public bool wasGrounded;
    public bool isWallSliding;
    public bool isLedgeGrabbing;
    
    // Jump state
    private float coyoteTimeCounter;
    private float jumpBufferCounter;
    private float jumpHoldTime;
    private bool isHoldingJump;
    private bool hasDoubleJump;
    private float minJumpVelocity;
    
    // Wall interaction
    private int wallDirection;
    private bool isWallJumping;
    private float wallJumpTime;
    
    // Input
    [Header("Input")]
    public Vector2 moveInput;
    public bool jumpInput;
    public bool jumpInputPressed;
    public bool jumpInputReleased;
    
    // Physics calculations
    private float gravity;
    private float jumpVelocity;
    
    // Events
    public System.Action OnJump;
    public System.Action OnLand;
    public System.Action OnWallJump;
    public System.Action OnLedgeGrab;
    
    void Awake()
    {
        InitializeComponents();
        CalculatePhysicsValues();
        ConfigureComponents();
    }
    
    void InitializeComponents()
    {
        rb2d = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        collisionDetector = GetComponent<AdvancedCollisionDetection>();
        jumpAction = InputSystem.actions.FindAction("Jump");
        
        if (collisionDetector == null)
        {
            collisionDetector = gameObject.AddComponent<AdvancedCollisionDetection>();
        }
    }
    
    void CalculatePhysicsValues()
    {
        gravity = -(2 * jumpHeight) / Mathf.Pow(jumpTimeToApex, 2);
        jumpVelocity = Mathf.Abs(gravity) * jumpTimeToApex;
        minJumpVelocity = Mathf.Sqrt(2 * Mathf.Abs(gravity) * minJumpHeight);
    }
    
    void ConfigureComponents()
    {
        rb2d.freezeRotation = true;
        rb2d.gravityScale = 0;
        rb2d.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb2d.interpolation = RigidbodyInterpolation2D.Interpolate;
    }
    
    void Update()
    {
        HandleInput();
        UpdateGroundState();
        UpdateTimers();
        HandleWallInteraction();
        HandleLedgeGrabbing();
    }
    
    void FixedUpdate()
    {
        // Get collision information
        CollisionInfo collisions = collisionDetector.DetectCollisions(velocity, isGrounded);
        
        // Apply movement systems
        if (!isWallJumping && !isLedgeGrabbing)
        {
            ApplyMovement();
        }
        
        ApplyGravity();
        ApplyJump();
        HandleWallJump();
        
        // Handle moving platforms
        /*if (enableMovingPlatforms && collisions.movingPlatform != null)
        {
            velocity += collisions.movingPlatform.GetVelocity();
        }*/
        
        // Apply final velocity
        rb2d.linearVelocity = velocity;
        
        // Update wall jump timing
        if (isWallJumping)
        {
            wallJumpTime -= Time.fixedDeltaTime;
            if (wallJumpTime <= 0)
            {
                isWallJumping = false;
            }
        }
    }
    
    void HandleInput()
    {
        bool previousJumpInput = jumpInput;
        
        // Get input - replace with your input system
        moveInput.x = Input.GetAxisRaw("Horizontal");
        jumpInput = jumpAction.WasPerformedThisFrame();
        
        // Detect input changes
        jumpInputPressed = jumpInput && !previousJumpInput;
        jumpInputReleased = !jumpInput && previousJumpInput;
        
        // Handle jump hold timing
        if (jumpInput)
        {
            if (jumpInputPressed)
            {
                jumpHoldTime = 0f;
                isHoldingJump = true;
                jumpBufferCounter = jumpBufferTime;
            }
            else if (isHoldingJump)
            {
                jumpHoldTime += Time.deltaTime;
            }
        }
        else
        {
            isHoldingJump = false;
        }
    }
    
    void UpdateGroundState()
    {
        wasGrounded = isGrounded;
        isGrounded = collisionDetector.IsGrounded();
        
        if (isGrounded && !wasGrounded)
        {
            hasDoubleJump = allowDoubleJump;
            OnLand?.Invoke();
        }
    }
    
    void UpdateTimers()
    {
        // Coyote time
        if (isGrounded)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }
        
        // Jump buffer
        jumpBufferCounter -= Time.deltaTime;
    }
    
    void HandleWallInteraction()
    {
        if (!enableWallJump) return;
        
        wallDirection = collisionDetector.GetWallDirection();
        
        // Wall sliding
        bool canWallSlide = wallDirection != 0 && !isGrounded && velocity.y < 0;
        isWallSliding = canWallSlide;
        
        if (isWallSliding && velocity.y < -wallSlideSpeed)
        {
            velocity.y = -wallSlideSpeed;
        }
    }
    
    void HandleLedgeGrabbing()
    {
        // Ledge grab logic would go here
        // Implementation depends on your specific game requirements
    }
    
    void ApplyMovement()
    {
        if (isWallJumping) return;
        
        float targetVelocityX = moveInput.x * moveSpeed;
        float accel = isGrounded ? acceleration : airAcceleration;
        float decel = isGrounded ? deceleration : airDeceleration;
        
        bool accelerating = (Mathf.Sign(targetVelocityX) == Mathf.Sign(velocity.x)) || 
                           Mathf.Approximately(velocity.x, 0);
        
        float rate = accelerating ? accel : decel;
        
        if (!Mathf.Approximately(targetVelocityX, 0))
        {
            velocity.x = Mathf.MoveTowards(velocity.x, targetVelocityX, rate * Time.fixedDeltaTime);
        }
        else
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0, rate * Time.fixedDeltaTime);
        }
    }
    
    void ApplyGravity()
    {
        if (isLedgeGrabbing) return;
        
        float gravityMultiplier = velocity.y > 0 ? gravityScale : fallGravityScale;
        velocity.y += gravity * gravityMultiplier * Time.fixedDeltaTime;
        
        if (velocity.y < -maxFallSpeed)
        {
            velocity.y = -maxFallSpeed;
        }
    }
    
    void ApplyJump()
    {
        bool canJump = (coyoteTimeCounter > 0) || (allowDoubleJump && hasDoubleJump);
        bool wantsToJump = jumpBufferCounter > 0;
        
        if (canJump && wantsToJump)
        {
            velocity.y = jumpVelocity;
            
            if (coyoteTimeCounter > 0)
            {
                coyoteTimeCounter = 0;
            }
            else if (allowDoubleJump && hasDoubleJump)
            {
                hasDoubleJump = false;
            }
            
            jumpBufferCounter = 0;
            OnJump?.Invoke();
        }
        
        // Variable jump height
        if (isHoldingJump && velocity.y > 0 && jumpHoldTime < maxJumpHoldTime)
        {
            float holdMultiplier = 1f - (jumpHoldTime / maxJumpHoldTime);
            velocity.y += gravity * gravityScale * holdMultiplier * 0.5f * Time.fixedDeltaTime;
        }
        
        if (allowVariableJumpHeight && jumpInputReleased && velocity.y > minJumpVelocity)
        {
            velocity.y = Mathf.Max(velocity.y * jumpCutoffFactor, minJumpVelocity);
        }
    }
    
    void HandleWallJump()
    {
        if (!enableWallJump || !isWallSliding) return;
        
        if (jumpBufferCounter > 0)
        {
            velocity.x = wallJumpForce.x * -wallDirection;
            velocity.y = wallJumpForce.y;
            
            isWallJumping = true;
            isWallSliding = false;
            wallJumpTime = 0.2f; // Brief period where horizontal input is ignored
            
            jumpBufferCounter = 0;
            OnWallJump?.Invoke();
        }
    }
    
    // Public interface methods
    public void SetMoveInput(Vector2 input) => moveInput = input;
    public void SetJumpInput(bool pressed, bool held)
    {
        bool previousJump = jumpInput;
        jumpInput = held;
        jumpInputPressed = pressed && !previousJump;
        jumpInputReleased = !held && previousJump;
        
        if (jumpInputPressed)
        {
            jumpBufferCounter = jumpBufferTime;
        }
    }
    
    public MovementState GetMovementState()
    {
        return new MovementState
        {
            isGrounded = this.isGrounded,
            isJumping = velocity.y > 0.1f && !isGrounded,
            isFalling = velocity.y < -0.1f && !isGrounded,
            isWallSliding = this.isWallSliding,
            isLedgeGrabbing = this.isLedgeGrabbing,
            horizontalSpeed = Mathf.Abs(velocity.x),
            facingDirection = moveInput.x != 0 ? Mathf.Sign(moveInput.x) : 1f,
            wallDirection = this.wallDirection
        };
    }
}

/// <summary>
/// Extended movement state with all advanced features
/// </summary>
[System.Serializable]
public struct MovementState
{
    public bool isGrounded;
    public bool isJumping;
    public bool isFalling;
    public bool isWallSliding;
    public bool isLedgeGrabbing;
    public float horizontalSpeed;
    public float facingDirection;
    public int wallDirection;
}
