/**
 *  Script adapted from Generalist Programmer's Unity 2D platformer movement script tutorial:
 *  https://generalistprogrammer.com/tutorials/unity-2d-platformer-movement-script-complete-tutorial
 */

/// <summary>
/// Universal input manager supporting keyboard, gamepad, and mobile touch
/// Provides consistent input interface regardless of input method
/// </summary>
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class UniversalInputManager : MonoBehaviour
{
    public static UniversalInputManager Instance { get; private set; }
    
    [Header("Input Settings")]
    [Tooltip("Deadzone for analog stick inputs")]
    [Range(0.1f, 0.9f)]
    public float analogDeadzone = 0.2f;
    
    [Tooltip("Curve applied to analog inputs for fine control")]
    public AnimationCurve analogResponseCurve = AnimationCurve.Linear(0, 0, 1, 1);
    
    [Tooltip("Enable input buffering for better responsiveness")]
    public bool enableInputBuffering = true;
    
    [Tooltip("Maximum time to buffer inputs")]
    public float inputBufferDuration = 0.1f;
    
    // Input Actions (assign in Inspector or create programmatically)
    [Header("Input Actions")]
    public InputActionAsset inputActions;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction dashAction;
    private InputAction interactAction;
    
    // Current input state
    public Vector2 MoveInput { get; private set; }
    public bool JumpInput { get; private set; }
    public bool JumpInputPressed { get; private set; }
    public bool JumpInputReleased { get; private set; }
    public bool DashInput { get; private set; }
    public bool DashInputPressed { get; private set; }
    public bool InteractInput { get; private set; }
    public bool InteractInputPressed { get; private set; }
    
    // Input device detection
    public InputDevice CurrentInputDevice { get; private set; }
    public bool IsUsingGamepad { get; private set; }
    public bool IsUsingKeyboard { get; private set; }
    public bool IsUsingTouch { get; private set; }
    
    // Input buffering
    private Dictionary<string, float> inputBuffers = new Dictionary<string, float>();
    private bool previousJumpInput;
    private bool previousDashInput;
    private bool previousInteractInput;
    
    // Touch input handling
    private TouchInputHandler touchHandler;
    
    void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeInputSystem();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    void InitializeInputSystem()
    {
        // Initialize input actions
        if (inputActions != null)
        {
            SetupInputActions();
        }
        else
        {
            CreateDefaultInputActions();
        }
        
        // Setup touch input handler
        touchHandler = GetComponent<TouchInputHandler>();
        if (touchHandler == null)
        {
            touchHandler = gameObject.AddComponent<TouchInputHandler>();
        }
        
        // Detect initial input device
        DetectInputDevice();
        
        // Subscribe to device change events
        InputSystem.onDeviceChange += OnDeviceChanged;
    }
    
    void SetupInputActions()
    {
        moveAction = inputActions.FindAction("Move");
        jumpAction = inputActions.FindAction("Jump");
        dashAction = inputActions.FindAction("Dash");
        interactAction = inputActions.FindAction("Interact");
        
        // Enable input actions
        inputActions.Enable();
        
        // Subscribe to performed events for button presses
        if (dashAction != null) dashAction.performed += OnDashPerformed;
        if (interactAction != null) interactAction.performed += OnInteractPerformed;
    }
    
    void CreateDefaultInputActions()
    {
        // Create input actions programmatically if no asset is assigned
        inputActions = ScriptableObject.CreateInstance<InputActionAsset>();
        
        var gameplayActionMap = inputActions.AddActionMap("Gameplay");
        
        // Create move action
        moveAction = gameplayActionMap.AddAction("Move", InputActionType.Value, "<Gamepad>/leftStick");
        moveAction.AddBinding("<Keyboard>/wasd");
        moveAction.AddBinding("<Keyboard>/arrowKeys");
        
        // Create jump action
        jumpAction = gameplayActionMap.AddAction("Jump", InputActionType.Button, "<Gamepad>/buttonSouth");
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Keyboard>/z");
        
        // Create dash action
        dashAction = gameplayActionMap.AddAction("Dash", InputActionType.Button, "<Gamepad>/buttonEast");
        dashAction.AddBinding("<Keyboard>/leftShift");
        dashAction.AddBinding("<Keyboard>/x");
        
        // Create interact action
        interactAction = gameplayActionMap.AddAction("Interact", InputActionType.Button, "<Gamepad>/buttonWest");
        interactAction.AddBinding("<Keyboard>/e");
        interactAction.AddBinding("<Keyboard>/c");
        
        inputActions.Enable();
        
        // Subscribe to events
        dashAction.performed += OnDashPerformed;
        interactAction.performed += OnInteractPerformed;
    }
    
    void Update()
    {
        UpdateInputState();
        UpdateInputBuffers();
        DetectInputDevice();
    }
    
    void UpdateInputState()
    {
        // Store previous input state
        previousJumpInput = JumpInput;
        previousDashInput = DashInput;
        previousInteractInput = InteractInput;
        
        // Update current input state
        if (IsUsingTouch && touchHandler != null)
        {
            // Use touch input
            MoveInput = touchHandler.GetMoveInput();
            JumpInput = touchHandler.GetJumpInput();
            DashInput = touchHandler.GetDashInput();
            InteractInput = touchHandler.GetInteractInput();
        }
        else
        {
            // Use traditional input system
            Vector2 rawMoveInput = moveAction?.ReadValue<Vector2>() ?? Vector2.zero;
            MoveInput = ProcessAnalogInput(rawMoveInput);
            
            JumpInput = jumpAction?.ReadValue<float>() > 0.5f;
            // Note: Dash and Interact use performed events, so we don't read them here
        }
        
        // Detect input press/release events
        JumpInputPressed = JumpInput && !previousJumpInput;
        JumpInputReleased = !JumpInput && previousJumpInput;
        DashInputPressed = DashInput && !previousDashInput;
        InteractInputPressed = InteractInput && !previousInteractInput;
        
        // Update input buffers
        if (JumpInputPressed) inputBuffers["Jump"] = inputBufferDuration;
        if (DashInputPressed) inputBuffers["Dash"] = inputBufferDuration;
        if (InteractInputPressed) inputBuffers["Interact"] = inputBufferDuration;
    }
    
    Vector2 ProcessAnalogInput(Vector2 rawInput)
    {
        // Apply deadzone
        if (rawInput.magnitude < analogDeadzone)
        {
            return Vector2.zero;
        }
        
        // Normalize and apply response curve
        Vector2 normalizedInput = rawInput.normalized;
        float magnitude = analogResponseCurve.Evaluate(rawInput.magnitude);
        
        return normalizedInput * magnitude;
    }
    
    void UpdateInputBuffers()
    {
        if (!enableInputBuffering) return;
        
        var keysToUpdate = new List<string>(inputBuffers.Keys);
        foreach (string key in keysToUpdate)
        {
            inputBuffers[key] -= Time.deltaTime;
            if (inputBuffers[key] <= 0)
            {
                inputBuffers.Remove(key);
            }
        }
    }
    
    void DetectInputDevice()
    {
        // Detect current input device based on recent input
        if (Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame)
        {
            SetInputDevice(Gamepad.current);
        }
        else if (Keyboard.current != null && Keyboard.current.wasUpdatedThisFrame)
        {
            SetInputDevice(Keyboard.current);
        }
        else if (Touchscreen.current != null && Touchscreen.current.wasUpdatedThisFrame)
        {
            SetInputDevice(Touchscreen.current);
        }
    }
    
    void SetInputDevice(InputDevice device)
    {
        if (CurrentInputDevice == device) return;
        
        CurrentInputDevice = device;
        IsUsingGamepad = device is Gamepad;
        IsUsingKeyboard = device is Keyboard;
        IsUsingTouch = device is Touchscreen;
        
        // Notify other systems of input device change
        OnInputDeviceChanged?.Invoke(device);
        
        // Enable/disable touch UI based on input device
        if (touchHandler != null)
        {
            touchHandler.SetTouchUIActive(IsUsingTouch);
        }
    }
    
    void OnDeviceChanged(InputDevice device, InputDeviceChange change)
    {
        switch (change)
        {
            case InputDeviceChange.Added:
                Debug.Log($"Input device added: {device.displayName}");
                break;
            case InputDeviceChange.Removed:
                Debug.Log($"Input device removed: {device.displayName}");
                if (CurrentInputDevice == device)
                {
                    // Find alternative input device
                    DetectInputDevice();
                }
                break;
        }
    }
    
    void OnDashPerformed(InputAction.CallbackContext context)
    {
        DashInput = true;
        DashInputPressed = true;
    }
    
    void OnInteractPerformed(InputAction.CallbackContext context)
    {
        InteractInput = true;
        InteractInputPressed = true;
    }
    
    void LateUpdate()
    {
        // Reset one-frame input flags
        DashInputPressed = false;
        InteractInputPressed = false;
        DashInput = false;
        InteractInput = false;
    }
    
    // Public interface methods
    
    /// <summary>
    /// Check if an input is currently buffered
    /// </summary>
    public bool IsInputBuffered(string inputName)
    {
        return enableInputBuffering && inputBuffers.ContainsKey(inputName);
    }
    
    /// <summary>
    /// Consume a buffered input (removes it from buffer)
    /// </summary>
    public bool ConsumeBufferedInput(string inputName)
    {
        if (inputBuffers.ContainsKey(inputName))
        {
            inputBuffers.Remove(inputName);
            return true;
        }
        return false;
    }
    
    /// <summary>
    /// Get vibration support for current gamepad
    /// </summary>
    public bool SupportsVibration()
    {
        return IsUsingGamepad && Gamepad.current != null;
    }
    
    /// <summary>
    /// Trigger gamepad vibration
    /// </summary>
    public void TriggerVibration(float lowFrequency, float highFrequency, float duration)
    {
        if (SupportsVibration())
        {
            Gamepad.current.SetMotorSpeeds(lowFrequency, highFrequency);
            StartCoroutine(StopVibrationAfterDelay(duration));
        }
    }
    
    IEnumerator StopVibrationAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (Gamepad.current != null)
        {
            Gamepad.current.SetMotorSpeeds(0, 0);
        }
    }
    
    // Events
    public System.Action<InputDevice> OnInputDeviceChanged;
    
    void OnDestroy()
    {
        if (inputActions != null)
        {
            inputActions.Disable();
        }
        
        InputSystem.onDeviceChange -= OnDeviceChanged;
    }
}