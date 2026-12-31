using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float normalSpeed = 4.0f;
    public float sneakSpeed = 2.2f;

    public bool IsSneaking { get; private set; }

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Vector2 moveInput;
    private Color originalColor = Color.white;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        sr = GetComponent<SpriteRenderer>();
        if (sr != null) originalColor = sr.color;
    }

    private void Update()
    {
        Vector2 input = Vector2.zero;
        bool sneakHeld = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;

            if (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed)
                sneakHeld = true;
        }

        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.04f)
                input = stick;

            if (Gamepad.current.leftShoulder.isPressed)
                sneakHeld = true;
        }
#else
        input.x = Input.GetAxisRaw("Horizontal");
        input.y = Input.GetAxisRaw("Vertical");
        sneakHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.JoystickButton4);
#endif

        moveInput = input.sqrMagnitude > 1f ? input.normalized : input;
        IsSneaking = sneakHeld;

        if (sr != null)
        {
            Color c = originalColor;
            c.a = IsSneaking ? 0.55f : 1f;
            sr.color = c;
        }
    }

    private void FixedUpdate()
    {
        float currentSpeed = IsSneaking ? sneakSpeed : normalSpeed;
        rb.linearVelocity = moveInput * currentSpeed;
    }
}
