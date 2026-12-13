using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Coin : MonoBehaviour
{
    public int coinValue = 1;
    [Tooltip("How fast the snowball flies to the player when inside the magnet radius.")]
    public float magnetSpeed = 8f;

    private bool collected;
    private Character player;

    void Start()
    {
        player = FindAnyObjectByType<Character>();
    }

    void Update()
    {
        if (collected || player == null || player.pickupRadius <= 0f)
        {
            return;
        }

        Vector3 target = player.transform.position;
        if ((target - transform.position).sqrMagnitude <= player.pickupRadius * player.pickupRadius)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, magnetSpeed * Time.deltaTime);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected)
        {
            return;
        }

        Character character = other.GetComponentInParent<Character>();
        if (character == null)
        {
            return;
        }

        collected = true;
        character.CollectCoin(coinValue);
        Destroy(gameObject);
    }
}
