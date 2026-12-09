using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float speed = 6f;

    [Header("Horizontal Bounds")]
    [SerializeField] private bool useHorizontalBounds;
    [SerializeField] private float minX = -27.76f;
    [SerializeField] private float maxX = 45.76f;

    [Header("Character Components")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody2D rb;

    private Vector2 movement;
    private float xPosLastFrame;
    private bool canMove = true;

    public bool CanMove => canMove;

    private void Start()
    {
        // Get the character's starting position
        xPosLastFrame = transform.position.x;

        // Automatically find the components if they aren't assigned
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }
    }

    private void Update()
    {
        if (!canMove)
        {
            if (animator != null)
            {
                animator.SetBool("IsRunning", false);
            }

            xPosLastFrame = transform.position.x;
            return;
        }

        HandleMovement();
        FlipCharacterX();
    }

    /// <summary>
    /// Enables or pauses horizontal player movement (e.g. during an animal encounter).
    /// </summary>
    public void SetMovementEnabled(bool enabled)
    {
        canMove = enabled;

        if (!canMove)
        {
            movement = Vector2.zero;

            if (rb != null)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }

            if (animator != null)
            {
                animator.SetBool("IsRunning", false);
            }
        }

        xPosLastFrame = transform.position.x;
    }

    /// <summary>
    /// Orients the player sprite toward a world position without moving.
    /// </summary>
    public void FacePosition(Vector3 targetWorldPosition)
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = targetWorldPosition.x < transform.position.x;
        }
    }

    /// <summary>
    /// Safely fires an optional Animator trigger if it exists on the current controller.
    /// </summary>
    public void PlayActionTrigger(string triggerName)
    {
        if (animator == null || string.IsNullOrEmpty(triggerName))
        {
            return;
        }

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == triggerName && param.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(triggerName);
                return;
            }
        }
    }

    /// <summary>
    /// Sets horizontal movement boundaries so the player walks smoothly across the full park without leaving the edges.
    /// </summary>
    public void SetHorizontalBounds(float leftBoundX, float rightBoundX)
    {
        useHorizontalBounds = true;
        minX = Mathf.Min(leftBoundX, rightBoundX);
        maxX = Mathf.Max(leftBoundX, rightBoundX);
    }

    private void HandleMovement()
    {
        // Get horizontal input from the keyboard
        float input = Input.GetAxisRaw("Horizontal");
        bool isRunning = input != 0f;

        // Calculate movement
        movement.x = input * speed * Time.deltaTime;
        movement.y = 0f;

        // Move the character
        transform.Translate(movement);

        // Clamp within park horizontal bounds if configured
        if (useHorizontalBounds)
        {
            Vector3 pos = transform.position;
            float clampedX = Mathf.Clamp(pos.x, minX, maxX);
            if (!Mathf.Approximately(clampedX, pos.x))
            {
                pos.x = clampedX;
                transform.position = pos;
                isRunning = false;
            }
        }

        // Transition between Idle and Run animations
        if (animator != null)
        {
            animator.SetBool("IsRunning", isRunning);
        }
    }

    private void FlipCharacterX()
    {
        // Face right when moving right
        if (transform.position.x > xPosLastFrame)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = false;
            }
        }
        // Face left when moving left
        else if (transform.position.x < xPosLastFrame)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = true;
            }
        }

        // Update the previous position
        xPosLastFrame = transform.position.x;
    }
}
