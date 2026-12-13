using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Grows a card or button a little while the mouse is over it (works while the game is paused).
public class UIHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float hoverScale = 1.06f;
    public float speed = 14f;

    private bool over;
    private Selectable selectable;

    void Awake()
    {
        selectable = GetComponent<Selectable>();
    }

    void OnDisable()
    {
        over = false;
        transform.localScale = Vector3.one;
    }

    public void OnPointerEnter(PointerEventData eventData) => over = true;

    public void OnPointerExit(PointerEventData eventData) => over = false;

    void Update()
    {
        bool grow = over && (selectable == null || selectable.interactable);
        float target = grow ? hoverScale : 1f;
        float current = transform.localScale.x;
        float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        transform.localScale = new Vector3(next, next, 1f);
    }
}
