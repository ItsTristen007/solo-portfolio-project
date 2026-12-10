using System.Collections.Generic;
using UnityEngine;


[RequireComponent(typeof(Player))]
public class DashAfterImage : MonoBehaviour
{
    [Tooltip("Seconds between each afterimage while dashing.")]
    public float spawnInterval = 0.03f;
    [Tooltip("How long each afterimage takes to fade out.")]
    public float fadeTime = 0.3f;
    public Color startColor = new Color(0.4f, 0.8f, 1f, 0.7f);
    [Tooltip("Shrink the afterimage as it fades (1 = no shrinking).")]
    public float endScale = 0.9f;
    [Tooltip("Afterimages are drawn this many sorting steps below the player.")]
    public int orderOffset = -1;
    [Tooltip("Also leave one at the very start and end of the dash.")]
    public bool spawnOnStartAndEnd = true;

    class Ghost
    {
        public Transform t;
        public SpriteRenderer sr;
        public float age;
        public Vector3 baseScale;
    }

    Player player;
    SpriteRenderer source;
    readonly List<Ghost> active = new List<Ghost>();
    readonly Stack<Ghost> pool = new Stack<Ghost>();
    float timer;
    bool wasDashing;

    void Awake()
    {
        player = GetComponent<Player>();
        source = player.spriteRenderer;
    }

    void Update()
    {
        if (source == null) return;

        bool dashing = player.IsDashing && !player.IsDead;

        if (dashing)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f || !wasDashing)
            {
                Spawn();
                timer = spawnInterval;
            }
        }
        else if (wasDashing && spawnOnStartAndEnd)
        {
            Spawn();
        }
        wasDashing = dashing;

        // fade and recycle
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Ghost g = active[i];
            g.age += Time.deltaTime;
            float p = Mathf.Clamp01(g.age / fadeTime);

            Color c = startColor;
            c.a = Mathf.Lerp(startColor.a, 0f, p);
            g.sr.color = c;
            g.t.localScale = g.baseScale * Mathf.Lerp(1f, endScale, p);

            if (p >= 1f)
            {
                g.t.gameObject.SetActive(false);
                active.RemoveAt(i);
                pool.Push(g);
            }
        }
    }

    void Spawn()
    {
        if (source.sprite == null) return;

        Ghost g = pool.Count > 0 ? pool.Pop() : Create();
        g.t.gameObject.SetActive(true);
        g.age = 0f;

        g.t.position = source.transform.position;
        g.t.rotation = source.transform.rotation;
        g.baseScale = source.transform.lossyScale;
        g.t.localScale = g.baseScale;

        g.sr.sprite = source.sprite;
        g.sr.flipX = source.flipX;
        g.sr.flipY = source.flipY;
        g.sr.sortingLayerID = source.sortingLayerID;
        g.sr.sortingOrder = source.sortingOrder + orderOffset;
        g.sr.color = startColor;

        active.Add(g);
    }

    Ghost Create()
    {
        GameObject go = new GameObject("AfterImage");
        go.transform.SetParent(null);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = source.sharedMaterial;
        return new Ghost { t = go.transform, sr = sr };
    }

    void OnDestroy()
    {
        foreach (Ghost g in active) if (g.t != null) Destroy(g.t.gameObject);
        foreach (Ghost g in pool) if (g.t != null) Destroy(g.t.gameObject);
    }
}
