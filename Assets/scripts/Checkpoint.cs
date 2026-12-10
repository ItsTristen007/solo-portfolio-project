using UnityEngine;

/// <summary>
/// Touch it to set the respawn point. Needs a Collider2D with Is Trigger ticked.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Where the player respawns (feet position). Leave empty to use this object's position.")]
    public Transform respawnPoint;

    [Header("Optional visuals")]
    public SpriteRenderer spriteRenderer;
    public Color inactiveColor = Color.gray;
    public Color activeColor = Color.green;

    static Checkpoint current;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void Start()
    {
        SetVisual(false);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Player player = other.GetComponent<Player>();
        if (player == null || current == this) return;

        Vector2 point = respawnPoint != null ? (Vector2)respawnPoint.position : (Vector2)transform.position;
        player.SetCheckpoint(point);

        if (current != null) current.SetVisual(false);
        current = this;
        SetVisual(true);
    }

    void SetVisual(bool active)
    {
        if (spriteRenderer != null)
            spriteRenderer.color = active ? activeColor : inactiveColor;
    }

    // forget the active checkpoint when a scene reloads
    void OnDestroy()
    {
        if (current == this) current = null;
    }
}
