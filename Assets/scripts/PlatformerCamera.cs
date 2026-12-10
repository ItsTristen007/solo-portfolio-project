using UnityEngine;

[RequireComponent(typeof(Camera))]
public class PlatformerCamera : MonoBehaviour
{
    [Header("Target")]
    public Player target;
    [Tooltip("Offset from the player's feet to the point the camera aims at.")]
    public Vector2 offset = new Vector2(0f, 2f);

    [Header("Horizontal")]
    [Tooltip("How far ahead of the player the camera looks in the facing direction.")]
    public float lookAheadDistance = 2.5f;
    [Tooltip("How quickly the look-ahead shifts when you turn (seconds, smaller = faster).")]
    public float lookAheadSmoothTime = 0.35f;
    [Tooltip("Player can move this far sideways from the centre before the camera moves.")]
    public float deadZoneX = 0.75f;
    public float smoothTimeX = 0.15f;

    [Header("Vertical")]
    [Tooltip("Player can move this far vertically from the centre before the camera moves.")]
    public float deadZoneY = 1.5f;
    [Tooltip("Follow speed while the player is standing on the ground.")]
    public float smoothTimeYGrounded = 0.2f;
    [Tooltip("Follow speed while in the air (slower = less bouncing on jumps).")]
    public float smoothTimeYAir = 0.45f;
    [Tooltip("Follow faster when falling so the player never drops off screen.")]
    public float smoothTimeYFalling = 0.12f;
    [Tooltip("Look further down while holding down / ducking.")]
    public float lookDownDistance = 2f;

    [Header("Level bounds (optional)")]
    public bool useBounds = false;
    public Vector2 boundsMin = new Vector2(-20, -10);
    public Vector2 boundsMax = new Vector2(60, 20);

    [Header("Shake")]
    public float shakeDecay = 8f;

    Camera cam;
    Vector2 focus;                 // smoothed point the camera is aiming at
    float lookAhead, lookAheadVel;
    float velX, velY;
    float shakeAmount;
    bool snapNext = true;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void OnEnable()
    {
        if (target != null) target.OnRespawned += OnPlayerRespawn;
    }

    void OnDisable()
    {
        if (target != null) target.OnRespawned -= OnPlayerRespawn;
    }

    void OnPlayerRespawn() => snapNext = true;

    void LateUpdate()
    {
        if (target == null) return;

        Vector2 playerPos = target.transform.position;
        Vector2 aim = playerPos + offset;

        // look ahead in the direction the player faces (and down when ducking)
        float wantedAhead = target.Facing * lookAheadDistance;
        lookAhead = Mathf.SmoothDamp(lookAhead, wantedAhead, ref lookAheadVel, lookAheadSmoothTime);
        aim.x += lookAhead;
        if (target.IsDucking) aim.y -= lookDownDistance;

        if (snapNext)
        {
            focus = aim;
            snapNext = false;
        }
        else
        {
            // horizontal dead zone
            float dx = aim.x - focus.x;
            float targetX = Mathf.Abs(dx) > deadZoneX ? aim.x - Mathf.Sign(dx) * deadZoneX : focus.x;
            focus.x = Mathf.SmoothDamp(focus.x, targetX, ref velX, smoothTimeX);

            // vertical dead zone, with different speeds for ground / air / falling
            float dy = aim.y - focus.y;
            float targetY = Mathf.Abs(dy) > deadZoneY ? aim.y - Mathf.Sign(dy) * deadZoneY : focus.y;
            if (target.IsGrounded) targetY = aim.y; // re-centre vertically when landing

            float smoothY = target.IsGrounded ? smoothTimeYGrounded
                          : target.Speed.y < -1f ? smoothTimeYFalling
                          : smoothTimeYAir;
            focus.y = Mathf.SmoothDamp(focus.y, targetY, ref velY, smoothY);
        }

        Vector2 final = focus;
        if (useBounds) final = Clamp(final);

        // shake
        Vector2 shake = Vector2.zero;
        if (shakeAmount > 0.001f)
        {
            shake = Random.insideUnitCircle * shakeAmount;
            shakeAmount = Mathf.Lerp(shakeAmount, 0f, shakeDecay * Time.deltaTime);
        }

        transform.position = new Vector3(final.x + shake.x, final.y + shake.y, -10f);
    }

    /// <summary>Call from other scripts, e.g. camera.Shake(0.3f) on death.</summary>
    public void Shake(float amount) => shakeAmount = Mathf.Max(shakeAmount, amount);

    /// <summary>Jump straight to the player (use after teleporting).</summary>
    public void Snap() => snapNext = true;

    Vector2 Clamp(Vector2 p)
    {
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        float minX = boundsMin.x + halfW, maxX = boundsMax.x - halfW;
        float minY = boundsMin.y + halfH, maxY = boundsMax.y - halfH;

        // if the level is smaller than the screen, centre it
        p.x = minX > maxX ? (boundsMin.x + boundsMax.x) * 0.5f : Mathf.Clamp(p.x, minX, maxX);
        p.y = minY > maxY ? (boundsMin.y + boundsMax.y) * 0.5f : Mathf.Clamp(p.y, minY, maxY);
        return p;
    }

    void OnDrawGizmosSelected()
    {
        if (!useBounds) return;
        Gizmos.color = Color.cyan;
        Vector3 c = new Vector3((boundsMin.x + boundsMax.x) * 0.5f, (boundsMin.y + boundsMax.y) * 0.5f, 0);
        Vector3 s = new Vector3(boundsMax.x - boundsMin.x, boundsMax.y - boundsMin.y, 0);
        Gizmos.DrawWireCube(c, s);
    }
}
