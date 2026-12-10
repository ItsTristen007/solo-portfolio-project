using TMPro;
using UnityEngine;

/// <summary>
/// Keeps the score and shows it on a TextMeshPro UI text.
/// Put ONE of these in the scene (e.g. on the text object itself).
/// </summary>
public class CollectibleCounter : MonoBehaviour
{
    public TMP_Text label;
    [Tooltip("Text shown before the number, e.g. 'Berries: '")]
    public string prefix = "Collected: ";
    [Tooltip("Show '3 / 10'. Set to 0 to just show the count.")]
    public int totalInLevel = 0;

    public static int Count { get; private set; }
    static CollectibleCounter instance;

    void Awake()
    {
        instance = this;
        Count = 0;
        if (label == null) label = GetComponent<TMP_Text>();
        Refresh();
    }

    void Start()
    {
        // count the collectibles in the scene automatically if no total was set
        if (totalInLevel <= 0)
            totalInLevel = FindObjectsByType<Collectible>(FindObjectsSortMode.None).Length;
        Refresh();
    }

    public static void Add(int amount)
    {
        Count += amount;
        if (instance != null) instance.Refresh();
    }

    void Refresh()
    {
        if (label == null) return;
        label.text = totalInLevel > 0 ? $"{prefix}{Count} / {totalInLevel}" : $"{prefix}{Count}";
    }
}