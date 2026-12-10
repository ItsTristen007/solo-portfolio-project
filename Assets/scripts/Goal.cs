using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// Touch it to finish the level. Needs a Collider2D with Is Trigger ticked.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Goal : MonoBehaviour
{
    [Tooltip("Scene to load when the player reaches the goal. Leave empty to just fire the event below.")]
    public string nextSceneName;
    [Tooltip("Seconds to wait before loading the next scene.")]
    public float delay = 1.5f;
    [Tooltip("Stop the player from moving once the goal is reached.")]
    public bool freezePlayer = true;
    [Tooltip("Optional: a UI object (e.g. 'Level Complete' text) to switch on.")]
    public GameObject completeUI;
    public UnityEvent onReached;

    bool reached;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void Start()
    {
        if (completeUI != null) completeUI.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (reached) return;
        Player player = other.GetComponent<Player>();
        if (player == null || player.IsDead) return;

        reached = true;
        if (freezePlayer) player.enabled = false;
        if (completeUI != null) completeUI.SetActive(true);
        onReached?.Invoke();

        if (!string.IsNullOrEmpty(nextSceneName))
            Invoke(nameof(LoadNext), delay);
    }

    void LoadNext()
    {
        SceneManager.LoadScene(nextSceneName);
    }
}
