using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Animator))]
public class ElfAttack : MonoBehaviour
{
    Animator anim;

    void Awake() => anim = GetComponent<Animator>();

    void Update()
    {
        bool pressed;
#if ENABLE_INPUT_SYSTEM
        pressed = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
               || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
#else
        pressed = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
#endif
        if (pressed && !anim.GetCurrentAnimatorStateInfo(0).IsName("Attack"))
            Attack();
    }

    // Call this from your enemy AI too
    public void Attack() => anim.Play("Attack", 0, 0f);
}
