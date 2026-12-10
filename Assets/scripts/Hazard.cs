using UnityEngine;

/// <summary>
/// Put this on spikes, lava, saws, etc. Kills the player on touch.
/// The object needs a Collider2D with "Is Trigger" ticked.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Hazard : MonoBehaviour
{
    [Tooltip("Tick to only kill when the player is moving into the hazard (like Celeste's spikes).")]
    public bool directional = false;
    [Tooltip("Direction the spikes point (only used when Directional is ticked). Up = (0,1).")]
    public Vector2 pointing = Vector2.up;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other) => TryKill(other);
    void OnTriggerStay2D(Collider2D other) => TryKill(other);

    void TryKill(Collider2D other)
    {
        Player player = other.GetComponent<Player>();
        if (player == null || player.IsDead) return;

        if (directional)
        {
            // Celeste spikes: harmless if the player is moving away from the points
            float into = Vector2.Dot(player.Speed, -pointing.normalized);
            if (into <= 0f && player.Speed != Vector2.zero) return;
        }

        player.Die();
    }
}
