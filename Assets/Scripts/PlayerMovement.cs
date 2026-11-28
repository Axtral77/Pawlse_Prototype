
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float speed = 5f;

    [Header("Character Components")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;

    private Vector2 movement;
    private float xPosLastFrame;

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
    }

    private void Update()
    {
        HandleMovement();
        FlipCharacterX();
    }

    private void HandleMovement()
    {
        // Get horizontal input from the keyboard
        float input = Input.GetAxisRaw("Horizontal");

        // Calculate movement
        movement.x = input * speed * Time.deltaTime;
        movement.y = 0f;

        // Move the character
        transform.Translate(movement);

        // Play walking animation
        if (animator != null)
        {
            animator.SetBool("IsWalking", input != 0);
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
