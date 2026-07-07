/**
 *  Script adapted from Generalist Programmer's Unity 2D platformer movement script tutorial:
 *  https://generalistprogrammer.com/tutorials/unity-2d-platformer-movement-script-complete-tutorial
 */

// TODO: uncomment code related to moving platforms & one-way platforms when implemented

using UnityEngine;

/// <summary>
/// Advanced collision detection system for reliable ground detection
/// </summary>
public class AdvancedCollisionDetection : MonoBehaviour
{
    [Header("Collision Settings")]
    public LayerMask groundLayerMask = 8;
    public LayerMask wallLayerMask = 8;
    public float skinWidth = 0.015f;
    public int horizontalRayCount = 4;
    public int verticalRayCount = 4;
    
    [Header("Ground Detection")]
    public float groundCheckDistance = 0.1f;
    public float maxGroundAngle = 45f;
    public bool enableSlopeHandling = true;
    
    [Header("Moving Platform Support")]
    public bool enableMovingPlatformDetection = true;
    public LayerMask movingPlatformLayerMask = 16;
    
    // Component references
    private BoxCollider2D boxCollider;
    private RaycastOrigins raycastOrigins;
    
    // State tracking
    public CollisionInfo collisions;
    private Transform currentPlatform;
    private Vector3 platformVelocity;
    
    // Ray spacing calculations
    private float horizontalRaySpacing;
    private float verticalRaySpacing;
    
    void Awake()
    {
        boxCollider = GetComponent<BoxCollider2D>();
        CalculateRaySpacing();
    }
    
    /// <summary>
    /// Perform comprehensive collision detection
    /// </summary>
    public CollisionInfo DetectCollisions(Vector3 velocity, bool standingOnPlatform)
    {
        UpdateRaycastOrigins();
        collisions.Reset();
        collisions.velocityOld = velocity;
        
        // Handle horizontal collisions
        if (velocity.x != 0)
        {
            HorizontalCollisions(ref velocity);
        }
        
        // Handle vertical collisions
        if (velocity.y != 0)
        {
            VerticalCollisions(ref velocity);
        }
        
        // Check for moving platforms
        if (enableMovingPlatformDetection)
        {
            // HandleMovingPlatforms(standingOnPlatform);
        }
        
        collisions.velocity = velocity;
        return collisions;
    }
    
    /// <summary>
    /// Detect horizontal collisions (walls)
    /// </summary>
    void HorizontalCollisions(ref Vector3 velocity)
    {
        float directionX = Mathf.Sign(velocity.x);
        float rayLength = Mathf.Abs(velocity.x) + skinWidth;
        
        // If moving very slowly, still check for collisions
        if (rayLength < skinWidth * 2)
        {
            rayLength = skinWidth * 2;
        }
        
        for (int i = 0; i < horizontalRayCount; i++)
        {
            Vector2 rayOrigin = (directionX == -1) ? raycastOrigins.bottomLeft : raycastOrigins.bottomRight;
            rayOrigin += Vector2.up * (horizontalRaySpacing * i);
            
            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.right * directionX, 
                                               rayLength, wallLayerMask);
            
            Debug.DrawRay(rayOrigin, Vector2.right * directionX * rayLength, 
                         hit ? Color.red : Color.white);
            
            if (hit)
            {
                // Check if this is a one-way platform being approached from the wrong side
                /* if (IsOneWayPlatform(hit.collider) && directionX == Mathf.Sign(hit.normal.x))
                {
                    continue; // Skip collision for one-way platforms approached correctly
                }*/
                
                velocity.x = (hit.distance - skinWidth) * directionX;
                rayLength = hit.distance;
                
                collisions.left = directionX == -1;
                collisions.right = directionX == 1;
                
                // Store wall collision info
                collisions.wallAngle = Vector2.Angle(hit.normal, Vector2.up);
                collisions.wallNormal = hit.normal;
                collisions.hitWall = true;
            }
        }
    }
    
    /// <summary>
    /// Detect vertical collisions (ground and ceiling)
    /// </summary>
    void VerticalCollisions(ref Vector3 velocity)
    {
        float directionY = Mathf.Sign(velocity.y);
        float rayLength = Mathf.Abs(velocity.y) + skinWidth;
        
        for (int i = 0; i < verticalRayCount; i++)
        {
            Vector2 rayOrigin = (directionY == -1) ? raycastOrigins.bottomLeft : raycastOrigins.topLeft;
            rayOrigin += Vector2.right * (verticalRaySpacing * i + velocity.x);
            
            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.up * directionY, 
                                               rayLength, groundLayerMask);
            
            Debug.DrawRay(rayOrigin, Vector2.up * directionY * rayLength, 
                         hit ? Color.red : Color.white);
            
            if (hit)
            {
                // Handle one-way platforms
                /*if (IsOneWayPlatform(hit.collider))
                {
                    // Only collide when falling down onto the platform
                    if (directionY == 1 || hit.distance == 0)
                    {
                        continue;
                    }
                }*/
                
                velocity.y = (hit.distance - skinWidth) * directionY;
                rayLength = hit.distance;
                
                collisions.below = directionY == -1;
                collisions.above = directionY == 1;
                
                // Store ground collision info
                if (directionY == -1) // Landing on ground
                {
                    collisions.groundAngle = Vector2.Angle(hit.normal, Vector2.up);
                    collisions.groundNormal = hit.normal;
                    collisions.groundHit = hit;
                    
                    // Handle slopes
                    if (enableSlopeHandling && collisions.groundAngle != 0 && collisions.groundAngle <= maxGroundAngle)
                    {
                        HandleSlopeCollision(ref velocity, hit);
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// Handle collision with sloped surfaces
    /// </summary>
    void HandleSlopeCollision(ref Vector3 velocity, RaycastHit2D hit)
    {
        float slopeAngle = Vector2.Angle(hit.normal, Vector2.up);
        float moveDistance = Mathf.Abs(velocity.x);
        float climbVelocityY = Mathf.Sin(slopeAngle * Mathf.Deg2Rad) * moveDistance;
        
        // Adjust velocity for slope climbing
        if (velocity.x * hit.normal.x < 0) // Moving into the slope
        {
            velocity.y = climbVelocityY;
            velocity.x = Mathf.Cos(slopeAngle * Mathf.Deg2Rad) * moveDistance * Mathf.Sign(velocity.x);
            
            collisions.below = true;
            collisions.climbingSlope = true;
            collisions.slopeAngle = slopeAngle;
        }
    }
    
    /// <summary>
    /// Handle moving platform interactions
    /// </summary>
    /* void HandleMovingPlatforms(bool standingOnPlatform)
    {
        Transform previousPlatform = currentPlatform;
        currentPlatform = null;
        platformVelocity = Vector3.zero;
        
        if (collisions.below)
        {
            // Check if we're standing on a moving platform
            Collider2D platformCollider = collisions.groundHit.collider;
            MovingPlatform movingPlatform = platformCollider.GetComponent<MovingPlatform>();
            
            if (movingPlatform != null)
            {
                currentPlatform = platformCollider.transform;
                platformVelocity = movingPlatform.GetVelocity();
                collisions.movingPlatform = movingPlatform;
                
                // Apply platform velocity to character
                if (standingOnPlatform)
                {
                    transform.Translate(platformVelocity * Time.deltaTime, Space.World);
                }
            }
        }
        
        // Handle platform transitions
        if (currentPlatform != previousPlatform)
        {
            collisions.platformChanged = true;
        }
    }*/
    
    /// <summary>
    /// Check if collider is a one-way platform
    /// </summary>
    /*bool IsOneWayPlatform(Collider2D collider)
    {
        OneWayPlatform oneWay = collider.GetComponent<OneWayPlatform>();
        return oneWay != null;
    }*/
    
    /// <summary>
    /// Update raycast origin points
    /// </summary>
    void UpdateRaycastOrigins()
    {
        Bounds bounds = boxCollider.bounds;
        bounds.Expand(skinWidth * -2);
        
        raycastOrigins.bottomLeft = new Vector2(bounds.min.x, bounds.min.y);
        raycastOrigins.bottomRight = new Vector2(bounds.max.x, bounds.min.y);
        raycastOrigins.topLeft = new Vector2(bounds.min.x, bounds.max.y);
        raycastOrigins.topRight = new Vector2(bounds.max.x, bounds.max.y);
    }
    
    /// <summary>
    /// Calculate spacing between rays
    /// </summary>
    void CalculateRaySpacing()
    {
        Bounds bounds = boxCollider.bounds;
        bounds.Expand(skinWidth * -2);
        
        horizontalRayCount = Mathf.Clamp(horizontalRayCount, 2, int.MaxValue);
        verticalRayCount = Mathf.Clamp(verticalRayCount, 2, int.MaxValue);
        
        horizontalRaySpacing = bounds.size.y / (horizontalRayCount - 1);
        verticalRaySpacing = bounds.size.x / (verticalRayCount - 1);
    }
    
    /// <summary>
    /// Enhanced ground check with angle validation
    /// </summary>
    public bool IsGrounded()
    {
        return collisions.below && collisions.groundAngle <= maxGroundAngle;
    }
    
    /// <summary>
    /// Check if character is against a wall
    /// </summary>
    public bool IsTouchingWall()
    {
        return collisions.left || collisions.right;
    }
    
    /// <summary>
    /// Get wall direction for wall jump mechanics
    /// </summary>
    public int GetWallDirection()
    {
        if (collisions.left) return -1;
        if (collisions.right) return 1;
        return 0;
    }
}

/// <summary>
/// Comprehensive collision information structure
/// </summary>
[System.Serializable]
public struct CollisionInfo
{
    public bool above, below;
    public bool left, right;
    public bool climbingSlope;
    public bool hitWall;
    
    public float groundAngle, wallAngle;
    public float slopeAngle;
    public Vector2 groundNormal, wallNormal;
    
    public Vector3 velocity;
    public Vector3 velocityOld;
    
    public RaycastHit2D groundHit;
    // public MovingPlatform movingPlatform;
    public bool platformChanged;
    
    public void Reset()
    {
        above = below = false;
        left = right = false;
        climbingSlope = false;
        hitWall = false;
        groundAngle = wallAngle = 0;
        slopeAngle = 0;
        platformChanged = false;
        // movingPlatform = null;
    }
}

/// <summary>
/// Raycast origin points for collision detection
/// </summary>
public struct RaycastOrigins
{
    public Vector2 topLeft, topRight;
    public Vector2 bottomLeft, bottomRight;
}
