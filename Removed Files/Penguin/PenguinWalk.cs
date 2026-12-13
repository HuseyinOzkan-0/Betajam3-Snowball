using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
public class PenguinWalk : MonoBehaviour
{
    public float speed = 1.2f;

    SpriteRenderer sr;
    Animator anim;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        float x = 0f;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
        }
#else
        x = Input.GetAxisRaw("Horizontal");
#endif
        transform.position += Vector3.right * (x * speed * Time.deltaTime);

        if (x != 0f)
        {
            sr.flipX = x > 0f;          // the art faces left
            anim.speed = 1f;
        }
        else
        {
            anim.Play("Walk", 0, 0f);   // stand on the first frame
            anim.speed = 0f;
        }
    }
}
