using UnityEngine;

// Faces the enemy toward its target. Enemy calls PlayAttack() when it hits.
[RequireComponent(typeof(Enemy), typeof(Animator), typeof(SpriteRenderer))]
public class EnemyAnimation : MonoBehaviour
{
    public string attackState = "Attack";
    [Tooltip("Tick if the drawn art faces left. The elf faces right.")]
    public bool artFacesLeft = false;

    private Enemy enemy;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    void Awake()
    {
        enemy = GetComponent<Enemy>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (enemy.followTarget == null)
        {
            return;
        }

        float dx = enemy.followTarget.transform.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.05f)
        {
            bool targetOnRight = dx > 0f;
            spriteRenderer.flipX = artFacesLeft ? targetOnRight : !targetOnRight;
        }
    }

    public void PlayAttack()
    {
        if (animator.runtimeAnimatorController != null && animator.HasState(0, Animator.StringToHash(attackState)))
        {
            animator.Play(attackState, 0, 0f);
        }
    }
}
