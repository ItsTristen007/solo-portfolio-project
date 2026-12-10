using UnityEngine;
using UnityEngine.Events;


[RequireComponent(typeof(Collider2D))]
public class Collectible : MonoBehaviour
{
    [Tooltip("How much this is worth.")]
    public int value = 1;
    public GameObject pickupEffect;
    public AudioClip pickupSound;
    public bool bob = true;
    public float bobHeight = 0.15f;
    public float bobSpeed = 2f;

    public UnityEvent onCollected;

    Vector3 startPos;
    bool collected;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        if (!bob) return;
        float offset = Mathf.Sin(Time.time * bobSpeed + startPos.x) * bobHeight;
        transform.position = startPos + Vector3.up * offset;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        Player player = other.GetComponent<Player>();
        if (player == null || player.IsDead) return;

        collected = true;
        CollectibleCounter.Add(value);

        if (pickupEffect != null) Instantiate(pickupEffect, transform.position, Quaternion.identity);
        if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        onCollected?.Invoke();

        Destroy(gameObject);
    }
}