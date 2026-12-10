using TMPro;
using UnityEngine;

/// <summary>
/// Shows a message while the player stands inside the zone.
/// Needs a Collider2D with Is Trigger ticked and a TextMeshPro UI text to display on.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class HintZone : MonoBehaviour
{
    [Tooltip("The UI text that shows the message (TextMeshPro - Text (UI)).")]
    public TMP_Text hintText;
    [TextArea(2, 5)]
    public string message = "Press C to jump";
    [Tooltip("Fade speed (higher = faster).")]
    public float fadeSpeed = 6f;
    [Tooltip("Only show the hint the first time the player enters.")]
    public bool showOnce = false;

    bool inside, shown;
    static HintZone active;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void Start()
    {
        if (hintText != null)
        {
            Color c = hintText.color; c.a = 0f; hintText.color = c;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<Player>() == null) return;
        if (showOnce && shown) return;
        inside = true;
        shown = true;
        active = this;
        if (hintText != null) hintText.text = message;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<Player>() == null) return;
        inside = false;
        if (active == this) active = null;
    }

    void Update()
    {
        if (hintText == null) return;

        // only the most recently entered zone drives the text; others don't fight over it
        if (active != null && active != this) return;

        Color c = hintText.color;
        c.a = Mathf.MoveTowards(c.a, inside ? 1f : 0f, fadeSpeed * Time.deltaTime);
        hintText.color = c;
    }
}
