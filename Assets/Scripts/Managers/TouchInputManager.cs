/**
 *  Script adapted from Generalist Programmer's Unity 2D platformer movement script tutorial:
 *  https://generalistprogrammer.com/tutorials/unity-2d-platformer-movement-script-complete-tutorial
 */

/// <summary>
/// Touch input handler for mobile platforms
/// Provides virtual controls with haptic feedback and responsive design
/// </summary>
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class TouchInputHandler : MonoBehaviour
{
    [Header("Touch Control Settings")]
    public Canvas touchCanvas;
    public RectTransform leftControlArea;
    public RectTransform rightControlArea;
    public Button jumpButton;
    public Button dashButton;
    public Button interactButton;
    
    [Header("Visual Feedback")]
    public Image leftArrow;
    public Image rightArrow;
    public Image jumpButtonImage;
    public Image dashButtonImage;
    public Image interactButtonImage;
    
    [Header("Touch Sensitivity")]
    [Range(0.1f, 2f)]
    public float touchSensitivity = 1f;
    public float doubleTapThreshold = 0.3f;
    public bool enableHapticFeedback = true;
    
    // Touch input state
    private Vector2 moveInput;
    private bool jumpInput;
    private bool dashInput;
    private bool interactInput;
    
    // Touch tracking
    private Dictionary<int, TouchInfo> activeTouches = new Dictionary<int, TouchInfo>();
    private float lastTapTime;
    private Vector2 lastTapPosition;
    
    // Visual feedback
    private Color normalColor = Color.white;
    private Color pressedColor = Color.yellow;
    
    struct TouchInfo
    {
        public Vector2 startPosition;
        public Vector2 currentPosition;
        public TouchControlType controlType;
        public float startTime;
    }
    
    enum TouchControlType
    {
        None,
        Movement,
        Jump,
        Dash,
        Interact
    }
    
    void Start()
    {
        InitializeTouchControls();
        SetTouchUIActive(Application.isMobilePlatform);
    }
    
    void InitializeTouchControls()
    {
        // Setup button events
        if (jumpButton != null)
        {
            jumpButton.onClick.AddListener(() => OnButtonPressed(TouchControlType.Jump));
        }
        
        if (dashButton != null)
        {
            dashButton.onClick.AddListener(() => OnButtonPressed(TouchControlType.Dash));
        }
        
        if (interactButton != null)
        {
            interactButton.onClick.AddListener(() => OnButtonPressed(TouchControlType.Interact));
        }
        
        // Initialize visual feedback colors
        normalColor = Color.white;
        pressedColor = new Color(1f, 1f, 0.5f, 1f); // Light yellow
    }
    
    void Update()
    {
        if (Application.isMobilePlatform)
        {
            HandleTouchInput();
        }
        UpdateVisualFeedback();
    }
    
    void HandleTouchInput()
    {
        // Reset input state
        moveInput = Vector2.zero;
        jumpInput = false;
        dashInput = false;
        interactInput = false;
        
        // Process all active touches
        foreach (Touch touch in Input.touches)
        {
            ProcessTouch(touch);
        }
        
        // Handle double-tap for special actions
        HandleDoubleTap();
    }
    
    void ProcessTouch(Touch touch)
    {
        int touchId = touch.fingerId;
        Vector2 screenPosition = touch.position;
        
        switch (touch.phase)
        {
            case TouchPhase.Began:
                HandleTouchBegan(touchId, screenPosition);
                break;
                
            case TouchPhase.Moved:
            case TouchPhase.Stationary:
                HandleTouchMoved(touchId, screenPosition);
                break;
                
            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                HandleTouchEnded(touchId);
                break;
        }
    }
    
    void HandleTouchBegan(int touchId, Vector2 screenPosition)
    {
        TouchControlType controlType = GetTouchControlType(screenPosition);
        
        activeTouches[touchId] = new TouchInfo
        {
            startPosition = screenPosition,
            currentPosition = screenPosition,
            controlType = controlType,
            startTime = Time.time
        };
        
        // Trigger haptic feedback
        if (enableHapticFeedback && controlType != TouchControlType.None)
        {
            TriggerHapticFeedback(HapticFeedbackType.LightImpact);
        }
    }
    
    void HandleTouchMoved(int touchId, Vector2 screenPosition)
    {
        if (!activeTouches.ContainsKey(touchId)) return;
        
        TouchInfo touchInfo = activeTouches[touchId];
        touchInfo.currentPosition = screenPosition;
        activeTouches[touchId] = touchInfo;
        
        if (touchInfo.controlType == TouchControlType.Movement)
        {
            UpdateMovementInput(touchInfo);
        }
    }
    
    void HandleTouchEnded(int touchId)
    {
        if (activeTouches.ContainsKey(touchId))
        {
            TouchInfo touchInfo = activeTouches[touchId];
            
            // Handle tap gestures
            float touchDuration = Time.time - touchInfo.startTime;
            if (touchDuration < 0.2f) // Quick tap
            {
                HandleTapGesture(touchInfo);
            }
            
            activeTouches.Remove(touchId);
        }
    }
    
    TouchControlType GetTouchControlType(Vector2 screenPosition)
    {
        // Convert screen position to canvas space
        Vector2 localPosition;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            touchCanvas.transform as RectTransform, 
            screenPosition, 
            touchCanvas.worldCamera, 
            out localPosition))
        {
            // Check which control area was touched
            if (IsPointInRectTransform(leftControlArea, screenPosition) ||
                IsPointInRectTransform(rightControlArea, screenPosition))
            {
                return TouchControlType.Movement;
            }
            else if (IsPointInRectTransform(jumpButton.transform as RectTransform, screenPosition))
            {
                return TouchControlType.Jump;
            }
            else if (IsPointInRectTransform(dashButton.transform as RectTransform, screenPosition))
            {
                return TouchControlType.Dash;
            }
            else if (IsPointInRectTransform(interactButton.transform as RectTransform, screenPosition))
            {
                return TouchControlType.Interact;
            }
        }
        
        return TouchControlType.None;
    }
    
    void UpdateMovementInput(TouchInfo touchInfo)
    {
        Vector2 deltaPosition = touchInfo.currentPosition - touchInfo.startPosition;
        
        // Determine movement direction based on touch position
        if (IsPointInRectTransform(leftControlArea, touchInfo.currentPosition))
        {
            moveInput = new Vector2(-1, 0) * touchSensitivity;
        }
        else if (IsPointInRectTransform(rightControlArea, touchInfo.currentPosition))
        {
            moveInput = new Vector2(1, 0) * touchSensitivity;
        }
    }
    
    void HandleTapGesture(TouchInfo touchInfo)
    {
        switch (touchInfo.controlType)
        {
            case TouchControlType.Jump:
                jumpInput = true;
                break;
            case TouchControlType.Dash:
                dashInput = true;
                break;
            case TouchControlType.Interact:
                interactInput = true;
                break;
        }
    }
    
    void HandleDoubleTap()
    {
        // Check for double-tap anywhere on screen for special actions
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                float timeSinceLastTap = Time.time - lastTapTime;
                float distanceFromLastTap = Vector2.Distance(touch.position, lastTapPosition);
                
                if (timeSinceLastTap < doubleTapThreshold && distanceFromLastTap < 100f)
                {
                    // Double-tap detected - trigger dash
                    dashInput = true;
                    if (enableHapticFeedback)
                    {
                        TriggerHapticFeedback(HapticFeedbackType.MediumImpact);
                    }
                }
                
                lastTapTime = Time.time;
                lastTapPosition = touch.position;
            }
        }
    }
    
    void OnButtonPressed(TouchControlType controlType)
    {
        switch (controlType)
        {
            case TouchControlType.Jump:
                jumpInput = true;
                break;
            case TouchControlType.Dash:
                dashInput = true;
                break;
            case TouchControlType.Interact:
                interactInput = true;
                break;
        }
        
        if (enableHapticFeedback)
        {
            TriggerHapticFeedback(HapticFeedbackType.LightImpact);
        }
    }
    
    void UpdateVisualFeedback()
    {
        // Update movement arrows
        if (leftArrow != null)
        {
            leftArrow.color = moveInput.x < -0.1f ? pressedColor : normalColor;
        }
        
        if (rightArrow != null)
        {
            rightArrow.color = moveInput.x > 0.1f ? pressedColor : normalColor;
        }
        
        // Update button colors
        if (jumpButtonImage != null)
        {
            jumpButtonImage.color = jumpInput ? pressedColor : normalColor;
        }
        
        if (dashButtonImage != null)
        {
            dashButtonImage.color = dashInput ? pressedColor : normalColor;
        }
        
        if (interactButtonImage != null)
        {
            interactButtonImage.color = interactInput ? pressedColor : normalColor;
        }
    }
    
    bool IsPointInRectTransform(RectTransform rectTransform, Vector2 screenPosition)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(
            rectTransform, 
            screenPosition, 
            touchCanvas.worldCamera
        );
    }
    
    void TriggerHapticFeedback(HapticFeedbackType feedbackType)
    {
        #if UNITY_ANDROID
            switch (feedbackType)
            {
                case HapticFeedbackType.LightImpact:
                    Handheld.Vibrate();
                    break;
                case HapticFeedbackType.MediumImpact:
                    // For stronger vibration, you might need a plugin
                    Handheld.Vibrate();
                    break;
            }
        #elif UNITY_IOS
            // iOS haptic feedback would require native plugin
            switch (feedbackType)
            {
                case HapticFeedbackType.LightImpact:
                    Handheld.Vibrate();
                    break;
                case HapticFeedbackType.MediumImpact:
                    Handheld.Vibrate();
                    break;
            }
        #endif
    }
    
    public void SetTouchUIActive(bool active)
    {
        if (touchCanvas != null)
        {
            touchCanvas.gameObject.SetActive(active);
        }
    }
    
    // Public interface methods
    public Vector2 GetMoveInput() => moveInput;
    public bool GetJumpInput() => jumpInput;
    public bool GetDashInput() => dashInput;
    public bool GetInteractInput() => interactInput;
    
    enum HapticFeedbackType
    {
        LightImpact,
        MediumImpact,
        HeavyImpact
    }
}
