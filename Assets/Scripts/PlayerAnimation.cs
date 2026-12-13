using UnityEngine;

// Plays the walk animation while the player moves and freezes it on the
// first frame when standing still. Flips the sprite to face the move direction.
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class PlayerAnimation : MonoBehaviour
{
    public string walkState = "Walk";
    [Tooltip("Tick if the drawn art faces left (the penguin does).")]
    public bool artFacesLeft = true;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D body;
    private Vector3 lastPosition;

    void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        lastPosition = transform.position;
    }

    void Update()
    {
        Vector2 velocity;
        if (body != null)
        {
            velocity = body.linearVelocity;
        }
        else
        {
            velocity = Time.deltaTime > 0f ? (Vector2)(transform.position - lastPosition) / Time.deltaTime : Vector2.zero;
        }

        lastPosition = transform.position;

        bool moving = velocity.sqrMagnitude > 0.01f;
        if (moving)
        {
            animator.speed = 1f;
        }
        else
        {
            animator.Play(walkState, 0, 0f);
            animator.speed = 0f;
        }

        if (Mathf.Abs(velocity.x) > 0.01f)
        {
            bool movingRight = velocity.x > 0f;
            spriteRenderer.flipX = artFacesLeft ? movingRight : !movingRight;
        }
    }
}
