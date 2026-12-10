using UnityEngine;
using UnityEngine.InputSystem;
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class Player : MonoBehaviour
{
    // ------------------------------------------------------------------ settings

    [Header("World")]
    [Tooltip("Layer(s) of solid ground / walls.")]
    public LayerMask solidMask;
    [Tooltip("Layer(s) of one-way (jump-through) platforms.")]
    public LayerMask jumpThruMask;

    [Header("Abilities")]
    public int maxDashes = 1;
    public float maxStamina = 110f;

    [Header("Hitbox (units)")]
    public float standWidth = 1f;
    public float standHeight = 1.375f;
    public float duckHeight = 0.75f;

    [Header("Collision")]
    [Tooltip("Gap left between the player and surfaces.")]
    public float skin = 0.02f;
    [Tooltip("How far away still counts as 'touching' for ground / wall checks.")]
    public float contactProbe = 0.06f;
    [Tooltip("Size of one corner-correction nudge.")]
    public float correctionStep = 0.125f;
    [Tooltip("A one-way platform only counts if its top is no higher than this above the feet.")]
    public float jumpThruTolerance = 0.03f;

    [Header("Run")]
    public float maxRun = 11.25f;
    public float runAccel = 125f;
    public float runReduce = 50f;
    public float airMult = 0.65f;

    [Header("Gravity / Falling")]
    public float gravity = 112.5f;
    public float maxFall = 20f;
    public float fastMaxFall = 30f;
    public float fastMaxAccel = 37.5f;
    [Tooltip("Gravity is halved near the top of a held jump while |vertical speed| is below this.")]
    public float halfGravThreshold = 5f;

    [Header("Jump")]
    public float jumpSpeed = 13.125f;
    public float jumpHBoost = 5f;
    public float varJumpTime = 0.2f;
    public float jumpGraceTime = 0.1f;
    public float ceilingVarJumpGrace = 0.05f;
    public float upwardCornerCorrection = 0.5f;
    public float wallSpeedRetentionTime = 0.06f;

    [Header("Wall Jump / Slide")]
    public float wallJumpCheckDist = 0.375f;
    public float wallJumpForceTime = 0.16f;
    public float wallSlideStartMax = 2.5f;
    public float wallSlideTime = 1.2f;

    [Header("Super Jumps")]
    public float superJumpH = 32.5f;
    public float duckSuperJumpXMult = 1.25f;
    public float duckSuperJumpYMult = 0.5f;
    public float superWallJumpSpeed = 20f;
    public float superWallJumpVarTime = 0.25f;
    public float superWallJumpH = 21.25f;

    [Header("Ducking")]
    public float duckFriction = 62.5f;
    public float duckCorrectCheck = 0.5f;
    public float duckCorrectSlide = 6.25f;

    [Header("Dash")]
    public float dashSpeed = 30f;
    public float endDashSpeed = 20f;
    public float endDashUpMult = 0.75f;
    public float dashTime = 0.15f;
    public float dashCooldown = 0.2f;
    public float dashRefillCooldown = 0.1f;
    public float dashAttackTime = 0.3f;
    public float dashFreezeTime = 0.05f;
    public float dodgeSlideSpeedMult = 1.2f;
    public float dashHJumpThruNudge = 0.75f;
    public float dashCornerCorrection = 0.5f;
    public float dashVFloorSnapDist = 0.375f;

    [Header("Climb")]
    public float climbUpCost = 100f / 2.2f;
    public float climbStillCost = 100f / 10f;
    public float climbJumpCost = 110f / 4f;
    public float climbTiredThreshold = 20f;
    public float climbCheckDist = 0.25f;
    public float climbUpCheckDist = 0.25f;
    public float climbNoMoveTime = 0.1f;
    public float climbUpSpeed = 5.625f;
    public float climbDownSpeed = 10f;
    public float climbSlipSpeed = 3.75f;
    public float climbAccel = 112.5f;
    public float climbGrabYMult = 0.2f;
    public float climbHopX = 12.5f;
    public float climbHopY = 15f;
    public float climbHopForceTime = 0.2f;
    public float climbJumpBoostTime = 0.2f;

    [Header("Misc")]
    public float jumpThruAssistSpeed = 5f;
    [Tooltip("How long a button press is remembered (seconds).")]
    public float inputBufferTime = 0.08f;
    [Tooltip("Lock the physics step to 60 Hz like Celeste.")]
    public bool forceSixtyHz = true;

    // ------------------------------------------------------------------ sprites

    [Header("Sprites (all optional)")]
    [Tooltip("SpriteRenderer on a CHILD object. Its pivot should be bottom-centre.")]
    public SpriteRenderer spriteRenderer;
    [Tooltip("Tick if your artwork faces right. Untick if it faces left.")]
    public bool spriteFacesRight = true;
    [Tooltip("Smooths the sprite between 60 Hz physics steps so it looks fluid on high-refresh monitors.")]
    public bool smoothVisuals = true;

    [Tooltip("One sprite = static. Several sprites = animation.")]
    public Sprite[] idleSprites;
    public float idleFps = 6f;
    public Sprite[] runSprites;
    public float runFps = 12f;
    public Sprite[] jumpSprites;
    public float jumpFps = 8f;
    public Sprite[] fallSprites;
    public float fallFps = 8f;
    public Sprite[] wallSlideSprites;
    public float wallSlideFps = 8f;
    public Sprite[] dashSprites;
    public float dashFps = 8f;

    [Header("Death / Respawn")]
    [Tooltip("Seconds between dying and respawning.")]
    public float respawnDelay = 0.5f;
    [Tooltip("Die when falling below Kill Y (bottomless pits).")]
    public bool killBelowY = true;
    public float killY = -30f;
    public event System.Action OnDied;
    public event System.Action OnRespawned;

    [Header("Debug")]
    public bool drawHitbox = true;

    // ------------------------------------------------------------------ public read-only state

    public Vector2 Speed;
    public int Facing = 1;                       // 1 = right, -1 = left
    public int Dashes { get; private set; }
    public float Stamina { get; private set; }
    public bool IsGrounded => onGround;
    public bool IsDucking => ducking;
    public bool IsClimbing => state == StClimb;
    public bool IsDashing => state == StDash;
    public Vector2 DashDir { get; private set; }
    public bool IsDead => dead;
    public Vector2 RespawnPoint { get; set; }

    // ------------------------------------------------------------------ internals

    const int StNormal = 0, StClimb = 1, StDash = 2;
    enum Anim { Idle, Run, Jump, Fall, WallSlide, Dash }

    int state = StNormal;
    Vector2 pos, prevPos;
    bool onGround, wasOnGround;
    int moveX;
    bool ducking;
    bool autoJump;
    float autoJumpTimer;
    float varJumpSpeed, varJumpTimer;
    float jumpGraceTimer;
    int forceMoveX;
    float forceMoveXTimer;
    Vector2 lastAim = Vector2.right;
    float dashCooldownTimer, dashRefillCooldownTimer, dashAttackTimer;
    float wallSlideTimer;
    int wallSlideDir;
    float climbNoMoveTimer;
    float wallSpeedRetentionTimer, wallSpeedRetained;
    int wallBoostDir;
    float wallBoostTimer;
    float currentMaxFall;
    int lastClimbMove;                           // +1 up, -1 down, 0 still
    bool dashStartedOnGround;
    Vector2 beforeDashSpeed;
    int dashStage;
    float dashTimer;
    float freezeTimer;
    bool dead;
    float deadTimer;

    // input
    Vector2 aimRaw;                              // +Y = up
    int inputMoveX, inputMoveY;                  // inputMoveY: +1 up, -1 down
    bool jumpHeld, grabHeld;
    float jumpBuffer, dashBuffer;

    // physics helpers
    BoxCollider2D box;
    Rigidbody2D body;
    ContactFilter2D solidFilter, jtFilter;
    readonly Collider2D[] overlapBuf = new Collider2D[16];
    readonly RaycastHit2D[] castBuf = new RaycastHit2D[16];

    // sprite helpers
    Anim anim = Anim.Idle, lastAnim = Anim.Idle;
    float animTimer;
    Vector3 visualOffset;

    float Width => standWidth;
    float Height => ducking ? duckHeight : standHeight;

    bool JumpPressed => jumpBuffer > 0f;
    bool DashPressed => dashBuffer > 0f;
    float CheckStamina => wallBoostTimer > 0 ? Stamina + climbJumpCost : Stamina;
    bool IsTired => CheckStamina < climbTiredThreshold;
    bool DashAttacking => dashAttackTimer > 0;
    bool CanDash => DashPressed && dashCooldownTimer <= 0 && Dashes > 0;
    float WallJumpHSpeed => maxRun + jumpHBoost;

    static int Sgn(float v) => v > 0f ? 1 : (v < 0f ? -1 : 0);

    // ------------------------------------------------------------------ unity

    void Awake()
    {
        if (forceSixtyHz) Time.fixedDeltaTime = 1f / 60f;

        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.interpolation = RigidbodyInterpolation2D.None;

        box = GetComponent<BoxCollider2D>();
        box.isTrigger = true; // lets hazards / pickups use OnTriggerEnter2D without pushing anything

        solidFilter = new ContactFilter2D { useLayerMask = true, layerMask = solidMask, useTriggers = false };
        jtFilter = new ContactFilter2D { useLayerMask = true, layerMask = jumpThruMask, useTriggers = false };

        if (solidMask.value == 0)
            Debug.LogWarning("CelestePlayer: Solid Mask is empty, the player will fall through everything.", this);

        if (spriteRenderer != null && spriteRenderer.transform != transform)
            visualOffset = spriteRenderer.transform.localPosition;

        pos = prevPos = transform.position;
        RespawnPoint = pos;
        Dashes = maxDashes;
        Stamina = maxStamina;
        wallSlideTimer = wallSlideTime;
        currentMaxFall = maxFall;
        SyncCollider();
        ApplySprite(true);
    }

    void Update()
    {
        ReadInput();
        AnimateSprite();
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        if (dead)
        {
            deadTimer -= dt;
            if (deadTimer <= 0f) Respawn();
            return;
        }

        if (killBelowY && pos.y < killY)
        {
            Die();
            return;
        }

        if (jumpBuffer > 0) jumpBuffer -= dt;
        if (dashBuffer > 0) dashBuffer -= dt;

        prevPos = pos;

        if (freezeTimer > 0f)
        {
            freezeTimer -= dt;
            return;
        }

        PlayerUpdate(dt);
        transform.position = new Vector3(pos.x, pos.y, transform.position.z);
    }

    void LateUpdate()
    {
        if (!smoothVisuals || spriteRenderer == null || spriteRenderer.transform == transform) return;

        float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        Vector2 p = Vector2.Lerp(prevPos, pos, alpha);
        spriteRenderer.transform.position = new Vector3(p.x, p.y, transform.position.z) + visualOffset;
    }

    void OnDrawGizmos()
    {
        if (!drawHitbox) return;
        float h = Application.isPlaying ? Height : standHeight;
        Vector2 p = Application.isPlaying ? pos : (Vector2)transform.position;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(p + Vector2.up * (h * 0.5f), new Vector3(standWidth, h, 0));
    }

    // ------------------------------------------------------------------ input

    void ReadInput()
    {
        Keyboard kb = Keyboard.current;
        Gamepad gp = Gamepad.current;

        Vector2 aim = Vector2.zero;
        bool jumpDown = false, dashDown = false;
        jumpHeld = false;
        grabHeld = false;

        if (kb != null)
        {
            aim.x += (kb.rightArrowKey.isPressed || kb.dKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed || kb.aKey.isPressed ? 1 : 0);
            aim.y += (kb.upArrowKey.isPressed || kb.wKey.isPressed ? 1 : 0) - (kb.downArrowKey.isPressed || kb.sKey.isPressed ? 1 : 0);
            jumpDown |= kb.cKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
            dashDown |= kb.xKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame;
            jumpHeld |= kb.cKey.isPressed || kb.spaceKey.isPressed;
            grabHeld |= kb.zKey.isPressed || kb.leftCtrlKey.isPressed;
        }
        if (gp != null)
        {
            Vector2 d = gp.dpad.ReadValue();
            Vector2 s = gp.leftStick.ReadValue();
            aim += d != Vector2.zero ? d : s;
            jumpDown |= gp.buttonSouth.wasPressedThisFrame;
            dashDown |= gp.buttonWest.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame;
            jumpHeld |= gp.buttonSouth.isPressed;
            grabHeld |= gp.rightTrigger.isPressed || gp.rightShoulder.isPressed || gp.leftShoulder.isPressed;
        }

        if (aim.sqrMagnitude > 1f) aim.Normalize();
        if (aim.magnitude < 0.25f) aim = Vector2.zero;
        aimRaw = aim;

        inputMoveX = Mathf.Abs(aim.x) > 0.3f ? Sgn(aim.x) : 0;
        inputMoveY = Mathf.Abs(aim.y) > 0.3f ? Sgn(aim.y) : 0;

        if (jumpDown) jumpBuffer = inputBufferTime;
        if (dashDown) dashBuffer = inputBufferTime;
    }

    // 8-way snapped aim, falls back to the facing direction
    Vector2 GetAimVector(int facing)
    {
        if (aimRaw == Vector2.zero) return new Vector2(facing, 0);
        float angle = Mathf.Atan2(aimRaw.y, aimRaw.x);
        float snapped = Mathf.Round(angle / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
        Vector2 v = new Vector2(Mathf.Cos(snapped), Mathf.Sin(snapped));
        if (Mathf.Abs(v.x) < 0.001f) v.x = 0;
        if (Mathf.Abs(v.y) < 0.001f) v.y = 0;
        return v;
    }

    // ------------------------------------------------------------------ main update

    void PlayerUpdate(float dt)
    {
        // ground check
        onGround = Speed.y <= 0 && GroundAt(pos);

        // wall slide timer
        if (wallSlideDir != 0)
        {
            wallSlideTimer = Mathf.Max(wallSlideTimer - dt, 0);
            wallSlideDir = 0;
        }

        // wall boost (climb jump then sideways input = wall jump speed)
        if (wallBoostTimer > 0)
        {
            wallBoostTimer -= dt;
            if (moveX == wallBoostDir)
            {
                Speed.x = WallJumpHSpeed * moveX;
                Stamina += climbJumpCost;
                wallBoostTimer = 0;
            }
        }

        // landing resets
        if (onGround && state != StClimb)
        {
            autoJump = false;
            Stamina = maxStamina;
            wallSlideTimer = wallSlideTime;
        }

        if (dashAttackTimer > 0) dashAttackTimer -= dt;

        // coyote time
        if (onGround) jumpGraceTimer = jumpGraceTime;
        else if (jumpGraceTimer > 0) jumpGraceTimer -= dt;

        // dash timers / refill
        if (dashCooldownTimer > 0) dashCooldownTimer -= dt;
        if (dashRefillCooldownTimer > 0) dashRefillCooldownTimer -= dt;
        else if (onGround) RefillDash();

        // variable jump / auto jump
        if (varJumpTimer > 0) varJumpTimer -= dt;
        if (autoJumpTimer > 0)
        {
            if (autoJump)
            {
                autoJumpTimer -= dt;
                if (autoJumpTimer <= 0) autoJump = false;
            }
            else autoJumpTimer = 0;
        }

        // forced horizontal movement (after wall jumps etc.)
        if (forceMoveXTimer > 0)
        {
            forceMoveXTimer -= dt;
            moveX = forceMoveX;
        }
        else moveX = inputMoveX;

        // facing
        if (moveX != 0 && state != StClimb)
            Facing = moveX;

        lastAim = GetAimVector(Facing);

        // wall speed retention
        if (wallSpeedRetentionTimer > 0)
        {
            if (Speed.x != 0 && Sgn(Speed.x) == -Sgn(wallSpeedRetained))
                wallSpeedRetentionTimer = 0;
            else if (!SolidAt(pos + new Vector2(Sgn(wallSpeedRetained) * contactProbe, 0), Height))
            {
                Speed.x = wallSpeedRetained;
                wallSpeedRetentionTimer = 0;
            }
            else wallSpeedRetentionTimer -= dt;
        }

        // state update
        int next = state;
        switch (state)
        {
            case StNormal: next = NormalUpdate(dt); break;
            case StClimb: next = ClimbUpdate(dt); break;
            case StDash: next = DashUpdate(dt); break;
        }
        if (next != state) ChangeState(next);
        DashCoroutineStep(dt);

        // jump-thru assist (nudge up when clipping a one-way platform's edge)
        if (!onGround && Speed.y >= 0 && (state != StClimb || lastClimbMove == 1) && JumpThruOverlapNow())
            MoveV(jumpThruAssistSpeed * dt);

        // dash floor snapping
        if (!onGround && DashAttacking && DashDir.y == 0)
        {
            Vector2 below = pos + Vector2.down * dashVFloorSnapDist;
            if (SolidAt(below, Height) || JumpThruAt(below, Height))
                MoveV(-dashVFloorSnapDist);
        }

        // un-duck while falling
        if (Speed.y < 0 && CanUnDuck && !onGround)
            SetDucking(false);

        // physics
        MoveH(Speed.x * dt);
        MoveV(Speed.y * dt);
        Depenetrate();

        wasOnGround = onGround;
        UpdateAnimState();
    }

    void ChangeState(int to)
    {
        if (state == StNormal) { wallBoostTimer = 0; wallSpeedRetentionTimer = 0; }
        else if (state == StClimb) { wallSpeedRetentionTimer = 0; }

        state = to;

        if (to == StNormal) currentMaxFall = maxFall;
        else if (to == StClimb) ClimbBegin();
        else if (to == StDash) DashBegin();
    }

    // ------------------------------------------------------------------ normal state

    int NormalUpdate(float dt)
    {
        // grab / start climbing
        if (grabHeld && !IsTired && !ducking)
        {
            if (Speed.y <= 0 && Sgn(Speed.x) != -Facing)
            {
                if (ClimbCheck(Facing))
                {
                    SetDucking(false);
                    return StClimb;
                }

                if (inputMoveY > -1)
                {
                    for (float i = correctionStep; i <= climbUpCheckDist + 0.0001f; i += correctionStep)
                    {
                        if (!SolidAt(pos + Vector2.up * i, Height) && ClimbCheck(Facing, i))
                        {
                            MoveV(i, false);
                            SetDucking(false);
                            return StClimb;
                        }
                    }
                }
            }
        }

        // dash
        if (CanDash)
            return StartDash();

        // ducking
        if (ducking)
        {
            if (onGround && inputMoveY != -1)
            {
                if (CanUnDuck)
                    SetDucking(false);
                else if (Speed.x == 0)
                {
                    for (float i = duckCorrectCheck; i > 0; i -= correctionStep)
                    {
                        if (CanUnDuckAt(pos + Vector2.right * i)) { MoveH(duckCorrectSlide * dt); break; }
                        else if (CanUnDuckAt(pos - Vector2.right * i)) { MoveH(-duckCorrectSlide * dt); break; }
                    }
                }
            }
        }
        else if (onGround && inputMoveY == -1 && Speed.y <= 0)
        {
            SetDucking(true);
        }

        // running and friction
        if (ducking && onGround)
            Speed.x = Mathf.MoveTowards(Speed.x, 0, duckFriction * dt);
        else
        {
            float mult = onGround ? 1f : airMult;
            if (Mathf.Abs(Speed.x) > maxRun && Sgn(Speed.x) == moveX)
                Speed.x = Mathf.MoveTowards(Speed.x, maxRun * moveX, runReduce * mult * dt);
            else
                Speed.x = Mathf.MoveTowards(Speed.x, maxRun * moveX, runAccel * mult * dt);
        }

        // vertical
        {
            // fast fall
            if (inputMoveY == -1 && -Speed.y >= maxFall)
                currentMaxFall = Mathf.MoveTowards(currentMaxFall, fastMaxFall, fastMaxAccel * dt);
            else
                currentMaxFall = Mathf.MoveTowards(currentMaxFall, maxFall, fastMaxAccel * dt);

            // gravity
            if (!onGround)
            {
                float fallLimit = currentMaxFall;

                // wall slide
                if ((moveX == Facing || (moveX == 0 && grabHeld)) && inputMoveY != -1)
                {
                    if (Speed.y <= 0 && wallSlideTimer > 0 && SolidAt(pos + new Vector2(Facing * contactProbe, 0), Height) && CanUnDuck)
                    {
                        SetDucking(false);
                        wallSlideDir = Facing;
                    }

                    if (wallSlideDir != 0)
                        fallLimit = Mathf.Lerp(maxFall, wallSlideStartMax, wallSlideTimer / wallSlideTime);
                }

                float gMult = (Mathf.Abs(Speed.y) < halfGravThreshold && (jumpHeld || autoJump)) ? 0.5f : 1f;
                Speed.y = Mathf.MoveTowards(Speed.y, -fallLimit, gravity * gMult * dt);
            }

            // variable jump height
            if (varJumpTimer > 0)
            {
                if (autoJump || jumpHeld)
                    Speed.y = Mathf.Max(Speed.y, varJumpSpeed);
                else
                    varJumpTimer = 0;
            }

            // jump
            if (JumpPressed)
            {
                if (jumpGraceTimer > 0)
                    Jump();
                else if (CanUnDuck)
                {
                    if (WallJumpCheck(1))
                    {
                        if (Facing == 1 && grabHeld && Stamina > 0)
                            ClimbJump();
                        else if (DashAttacking && DashDir.x == 0 && DashDir.y == 1)
                            SuperWallJump(-1);
                        else
                            WallJump(-1);
                    }
                    else if (WallJumpCheck(-1))
                    {
                        if (Facing == -1 && grabHeld && Stamina > 0)
                            ClimbJump();
                        else if (DashAttacking && DashDir.x == 0 && DashDir.y == 1)
                            SuperWallJump(1);
                        else
                            WallJump(1);
                    }
                }
            }
        }

        return StNormal;
    }

    // ------------------------------------------------------------------ climb state

    void ClimbBegin()
    {
        autoJump = false;
        Speed.x = 0;
        Speed.y *= climbGrabYMult;
        wallSlideTimer = wallSlideTime;
        climbNoMoveTimer = climbNoMoveTime;
        wallBoostTimer = 0;
        lastClimbMove = 0;

        // snap against the wall
        MoveH(Facing * climbCheckDist, false);
    }

    int ClimbUpdate(float dt)
    {
        climbNoMoveTimer -= dt;

        if (onGround)
            Stamina = maxStamina;

        // jump off
        if (JumpPressed && (!ducking || CanUnDuck))
        {
            if (moveX == -Facing)
                WallJump(-Facing);
            else
                ClimbJump();
            return StNormal;
        }

        if (CanDash)
            return StartDash();

        // let go
        if (!grabHeld)
            return StNormal;

        // no wall left to hold
        if (!SolidAt(pos + new Vector2(Facing * contactProbe, 0), Height))
        {
            if (Speed.y > 0)
                ClimbHop();
            return StNormal;
        }

        float target = 0;
        bool trySlip = false;
        if (climbNoMoveTimer <= 0)
        {
            if (inputMoveY == 1)
            {
                target = climbUpSpeed;

                // up limit
                if (SolidAt(pos + Vector2.up * contactProbe, Height) || (ClimbHopBlockedCheck() && SlipCheck(-1)))
                {
                    if (Speed.y > 0) Speed.y = 0;
                    target = 0;
                    trySlip = true;
                }
                else if (SlipCheck())
                {
                    ClimbHop();
                    return StNormal;
                }
            }
            else if (inputMoveY == -1)
            {
                target = -climbDownSpeed;
                if (onGround)
                {
                    if (Speed.y < 0) Speed.y = 0;
                    target = 0;
                }
            }
            else
                trySlip = true;
        }
        else
            trySlip = true;

        lastClimbMove = Sgn(target);

        // slip down if hands are above the ledge and no vertical input
        if (trySlip && SlipCheck())
            target = -climbSlipSpeed;

        Speed.y = Mathf.MoveTowards(Speed.y, target, climbAccel * dt);

        // down limit
        if (inputMoveY != -1 && Speed.y < 0 && !SolidAt(pos + new Vector2(Facing * contactProbe, -contactProbe), Height))
            Speed.y = 0;

        // stamina drain
        if (climbNoMoveTimer <= 0)
        {
            if (lastClimbMove == 1) Stamina -= climbUpCost * dt;
            else if (lastClimbMove == 0) Stamina -= climbStillCost * dt;
        }

        if (Stamina <= 0)
            return StNormal;

        return StClimb;
    }

    void ClimbHop()
    {
        Speed.x = Facing * climbHopX;
        Speed.y = Mathf.Max(Speed.y, climbHopY);
        forceMoveX = 0;
        forceMoveXTimer = climbHopForceTime;
    }

    // addYPixels uses the original convention: positive moves the check point DOWN by that many correction steps.
    bool SlipCheck(int addYPixels = 0)
    {
        float a = addYPixels * correctionStep;
        float top = pos.y + Height;
        float x = Facing == 1 ? pos.x + Width * 0.5f + contactProbe : pos.x - Width * 0.5f - contactProbe;

        Vector2 p1 = new Vector2(x, top - (0.5f + a));
        Vector2 p2 = new Vector2(x, top - 2f * a);
        return !PointSolid(p1) && !PointSolid(p2);
    }

    bool ClimbHopBlockedCheck()
    {
        return SolidAt(pos + Vector2.up * 0.75f, Height);
    }

    bool ClimbCheck(int dir, float yAdd = 0)
    {
        return SolidAt(pos + new Vector2(dir * climbCheckDist, yAdd), Height);
    }

    // ------------------------------------------------------------------ dash state

    int StartDash()
    {
        Dashes = Mathf.Max(0, Dashes - 1);
        dashBuffer = 0;
        return StDash;
    }

    void DashBegin()
    {
        dashStartedOnGround = onGround;
        freezeTimer = dashFreezeTime;
        dashCooldownTimer = dashCooldown;
        dashRefillCooldownTimer = dashRefillCooldown;
        wallSlideTimer = wallSlideTime;

        dashAttackTimer = dashAttackTime;
        beforeDashSpeed = Speed;
        Speed = Vector2.zero;
        DashDir = Vector2.zero;

        if (!onGround && ducking && CanUnDuck)
            SetDucking(false);

        dashStage = 0;
        dashTimer = 0;
    }

    int DashUpdate(float dt)
    {
        if (DashDir.y == 0)
        {
            // pop up onto one-way platforms we're dashing along the edge of
            int n = Physics2D.OverlapBox(BoxCenter(pos, Height), BoxSize(Height), 0f, jtFilter, overlapBuf);
            for (int i = 0; i < n; i++)
            {
                float top = overlapBuf[i].bounds.max.y;
                if (top - pos.y > 0 && top - pos.y <= dashHJumpThruNudge)
                    MoveV(top - pos.y, false);
            }

            // super / hyper jump
            if (CanUnDuck && JumpPressed && jumpGraceTimer > 0)
            {
                SuperJump();
                return StNormal;
            }
        }

        if (DashDir.x == 0 && DashDir.y == 1)
        {
            if (JumpPressed && CanUnDuck)
            {
                if (WallJumpCheck(1)) { SuperWallJump(-1); return StNormal; }
                else if (WallJumpCheck(-1)) { SuperWallJump(1); return StNormal; }
            }
        }
        else
        {
            if (JumpPressed && CanUnDuck)
            {
                if (WallJumpCheck(1)) { WallJump(-1); return StNormal; }
                else if (WallJumpCheck(-1)) { WallJump(1); return StNormal; }
            }
        }

        return StDash;
    }

    // Original used a coroutine: wait one frame, set the dash velocity, wait dashTime, finish.
    void DashCoroutineStep(float dt)
    {
        if (state != StDash) return;

        if (dashStage == 0)
        {
            dashStage = 1;
            return;
        }

        if (dashStage == 1)
        {
            Vector2 dir = lastAim;
            Vector2 newSpeed = dir * dashSpeed;
            if (Sgn(beforeDashSpeed.x) == Sgn(newSpeed.x) && Mathf.Abs(beforeDashSpeed.x) > Mathf.Abs(newSpeed.x))
                newSpeed.x = beforeDashSpeed.x;
            Speed = newSpeed;

            DashDir = dir;
            if (DashDir.x != 0)
                Facing = Sgn(DashDir.x);

            // dash slide: diagonal-down dash on the ground becomes a duck slide
            if (onGround && DashDir.x != 0 && DashDir.y < 0 && Speed.y < 0)
            {
                DashDir = new Vector2(Sgn(DashDir.x), 0);
                Speed.y = 0;
                Speed.x *= dodgeSlideSpeedMult;
                SetDucking(true);
            }

            dashTimer = dashTime;
            dashStage = 2;
            return;
        }

        dashTimer -= dt;
        if (dashTimer <= 0f)
        {
            autoJump = true;
            autoJumpTimer = 0;
            if (DashDir.y >= 0)
                Speed = DashDir * endDashSpeed;
            if (Speed.y > 0)
                Speed.y *= endDashUpMult;
            ChangeState(StNormal);
        }
    }

    // ------------------------------------------------------------------ jumps

    public void RefillDash()
    {
        if (Dashes < maxDashes) Dashes = maxDashes;
    }

    public void RefillStamina() => Stamina = maxStamina;

    void Jump()
    {
        jumpBuffer = 0;
        jumpGraceTimer = 0;
        varJumpTimer = varJumpTime;
        autoJump = false;
        dashAttackTimer = 0;
        wallSlideTimer = wallSlideTime;
        wallBoostTimer = 0;

        Speed.x += jumpHBoost * moveX;
        Speed.y = jumpSpeed;
        varJumpSpeed = Speed.y;
    }

    void SuperJump()
    {
        jumpBuffer = 0;
        jumpGraceTimer = 0;
        varJumpTimer = varJumpTime;
        autoJump = false;
        dashAttackTimer = 0;
        wallSlideTimer = wallSlideTime;
        wallBoostTimer = 0;

        Speed.x = superJumpH * Facing;
        Speed.y = jumpSpeed;

        if (ducking)
        {
            SetDucking(false);
            Speed.x *= duckSuperJumpXMult;
            Speed.y *= duckSuperJumpYMult;
        }

        varJumpSpeed = Speed.y;
    }

    bool WallJumpCheck(int dir)
    {
        return SolidAt(pos + new Vector2(dir * wallJumpCheckDist, 0), Height);
    }

    void WallJump(int dir)
    {
        SetDucking(false);
        jumpBuffer = 0;
        jumpGraceTimer = 0;
        varJumpTimer = varJumpTime;
        autoJump = false;
        dashAttackTimer = 0;
        wallSlideTimer = wallSlideTime;
        wallBoostTimer = 0;
        if (moveX != 0)
        {
            forceMoveX = dir;
            forceMoveXTimer = wallJumpForceTime;
        }

        Speed.x = WallJumpHSpeed * dir;
        Speed.y = jumpSpeed;
        varJumpSpeed = Speed.y;
    }

    void SuperWallJump(int dir)
    {
        SetDucking(false);
        jumpBuffer = 0;
        jumpGraceTimer = 0;
        varJumpTimer = superWallJumpVarTime;
        autoJump = false;
        dashAttackTimer = 0;
        wallSlideTimer = wallSlideTime;
        wallBoostTimer = 0;

        Speed.x = superWallJumpH * dir;
        Speed.y = superWallJumpSpeed;
        varJumpSpeed = Speed.y;
    }

    void ClimbJump()
    {
        if (!onGround)
            Stamina -= climbJumpCost;

        Jump();

        if (moveX == 0)
        {
            wallBoostDir = -Facing;
            wallBoostTimer = climbJumpBoostTime;
        }
    }

    // ------------------------------------------------------------------ death / respawn

    /// <summary>Kills the player. Call this from hazards, enemies, pits, etc.</summary>
    public void Die()
    {
        if (dead) return;
        dead = true;
        deadTimer = respawnDelay;
        Speed = Vector2.zero;
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        box.enabled = false;
        OnDied?.Invoke();
    }

    /// <summary>Sets where the player comes back after dying (use for checkpoints).</summary>
    public void SetCheckpoint(Vector2 point) => RespawnPoint = point;

    void Respawn()
    {
        dead = false;

        if (state != StNormal) ChangeState(StNormal);
        pos = prevPos = RespawnPoint;
        transform.position = new Vector3(pos.x, pos.y, transform.position.z);

        Speed = Vector2.zero;
        remainderReset();
        SetDucking(false);
        autoJump = false;
        autoJumpTimer = varJumpTimer = jumpGraceTimer = 0;
        forceMoveXTimer = 0;
        dashCooldownTimer = dashRefillCooldownTimer = dashAttackTimer = 0;
        wallBoostTimer = wallSpeedRetentionTimer = 0;
        wallSlideTimer = wallSlideTime;
        freezeTimer = 0;
        jumpBuffer = dashBuffer = 0;
        Dashes = maxDashes;
        Stamina = maxStamina;
        DashDir = Vector2.zero;

        box.enabled = true;
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        OnRespawned?.Invoke();
    }

    void remainderReset() { /* positions are floats, nothing to reset */ }

    // ------------------------------------------------------------------ ducking

    void SetDucking(bool value)
    {
        if (ducking == value) return;
        ducking = value;
        SyncCollider();
    }

    bool CanUnDuck => !ducking || !SolidAt(pos, standHeight);

    bool CanUnDuckAt(Vector2 at) => !ducking || !SolidAt(at, standHeight);

    bool DuckFreeAt(Vector2 at) => !SolidAt(at, duckHeight);

    void SyncCollider()
    {
        if (box == null) return;
        box.size = new Vector2(standWidth, Height);
        box.offset = new Vector2(0, Height * 0.5f);
    }

    // ------------------------------------------------------------------ movement / collision

    // Moves along one axis; stops skin-distance from solids. Returns true if blocked.
    bool MoveH(float amount, bool callbacks = true)
    {
        if (Mathf.Approximately(amount, 0f)) return false;
        int s = Sgn(amount);
        float moved = Cast(new Vector2(s, 0), Mathf.Abs(amount), out bool blocked);
        pos.x += s * moved;
        if (blocked)
        {
            if (callbacks) OnCollideH(s);
            return true;
        }
        return false;
    }

    bool MoveV(float amount, bool callbacks = true)
    {
        if (Mathf.Approximately(amount, 0f)) return false;
        int s = Sgn(amount);
        float moved = Cast(new Vector2(0, s), Mathf.Abs(amount), out bool blocked);
        pos.y += s * moved;
        if (blocked)
        {
            if (callbacks) OnCollideV(s);
            return true;
        }
        return false;
    }

    float Cast(Vector2 dir, float dist, out bool blocked)
    {
        blocked = false;
        float best = dist;
        Vector2 origin = BoxCenter(pos, Height);
        Vector2 size = new Vector2(Width, Height); // full-size hitbox: the player can never end up inside a wall

        int n = Physics2D.BoxCast(origin, size, 0f, dir, solidFilter, castBuf, dist + skin);
        for (int i = 0; i < n; i++)
        {
            float d = castBuf[i].distance - skin;
            if (d < best) { best = d; blocked = true; }
        }

        // one-way platforms only block downward movement, and only if we're above them
        if (dir.y < 0)
        {
            n = Physics2D.BoxCast(origin, size, 0f, dir, jtFilter, castBuf, dist + skin);
            for (int i = 0; i < n; i++)
            {
                if (castBuf[i].collider.bounds.max.y > pos.y + jumpThruTolerance) continue;
                float d = castBuf[i].distance - skin;
                if (d < best) { best = d; blocked = true; }
            }
        }

        return Mathf.Max(0f, best);
    }

    void OnCollideH(int dir)
    {
        // dash corner correction
        if (state == StDash)
        {
            if (onGround && DuckFreeAt(pos + new Vector2(Sgn(Speed.x) * correctionStep, 0)))
            {
                SetDucking(true);
                return;
            }
            else if (Speed.y == 0 && Speed.x != 0)
            {
                int sx = Sgn(Speed.x);
                for (float i = correctionStep; i <= dashCornerCorrection + 0.0001f; i += correctionStep)
                {
                    for (int j = -1; j <= 1; j += 2) // try down first, then up
                    {
                        if (!SolidAt(pos + new Vector2(sx * correctionStep, i * j), Height))
                        {
                            MoveV(i * j, false);
                            MoveH(sx * correctionStep, false);
                            return;
                        }
                    }
                }
            }
        }

        // remember speed for a moment so tiny wall clips don't kill momentum
        if (wallSpeedRetentionTimer <= 0)
        {
            wallSpeedRetained = Speed.x;
            wallSpeedRetentionTimer = wallSpeedRetentionTime;
        }

        Speed.x = 0;
        dashAttackTimer = 0;
    }

    void OnCollideV(int dir)
    {
        if (Speed.y < 0)
        {
            // dash corner correction when landing
            if (state == StDash && !dashStartedOnGround)
            {
                if (Speed.x <= 0)
                {
                    for (float i = correctionStep; i <= dashCornerCorrection + 0.0001f; i += correctionStep)
                    {
                        if (!GroundAt(pos + Vector2.left * i))
                        {
                            MoveH(-i, false);
                            MoveV(-correctionStep, false);
                            return;
                        }
                    }
                }
                if (Speed.x >= 0)
                {
                    for (float i = correctionStep; i <= dashCornerCorrection + 0.0001f; i += correctionStep)
                    {
                        if (!GroundAt(pos + Vector2.right * i))
                        {
                            MoveH(i, false);
                            MoveV(-correctionStep, false);
                            return;
                        }
                    }
                }
            }

            // dash slide
            if (DashDir.x != 0 && DashDir.y < 0)
            {
                DashDir = new Vector2(Sgn(DashDir.x), 0);
                Speed.y = 0;
                Speed.x *= dodgeSlideSpeedMult;
                SetDucking(true);
            }
        }
        else if (Speed.y > 0)
        {
            // upward corner correction (slide around ceiling corners)
            if (Speed.x <= 0)
            {
                for (float i = correctionStep; i <= upwardCornerCorrection + 0.0001f; i += correctionStep)
                {
                    Vector2 test = pos + new Vector2(-i, correctionStep);
                    if (!SolidAt(test, Height))
                    {
                        pos = test;
                        return;
                    }
                }
            }
            if (Speed.x >= 0)
            {
                for (float i = correctionStep; i <= upwardCornerCorrection + 0.0001f; i += correctionStep)
                {
                    Vector2 test = pos + new Vector2(i, correctionStep);
                    if (!SolidAt(test, Height))
                    {
                        pos = test;
                        return;
                    }
                }
            }

            if (varJumpTimer < varJumpTime - ceilingVarJumpGrace)
                varJumpTimer = 0;
        }

        dashAttackTimer = 0;
        Speed.y = 0;
    }

    // ------------------------------------------------------------------ physics queries

    Vector2 BoxCenter(Vector2 at, float h) => at + Vector2.up * (h * 0.5f);

    // slightly smaller than the hitbox so surfaces we're merely resting against don't count as overlapping
    Vector2 BoxSize(float h) => new Vector2(Width - skin, h - skin);

    // (almost) exact hitbox, used to detect real penetration
    bool OverlapsSolidExact(Vector2 at)
    {
        float h = Height;
        return Physics2D.OverlapBox(BoxCenter(at, h), new Vector2(Width - 0.002f, h - 0.002f), 0f, solidFilter, overlapBuf) > 0;
    }

    // Safety net: if anything ever leaves the hitbox inside geometry (corner nudges, moving colliders, teleports),
    // push it out along the shortest axis.
    void Depenetrate()
    {
        if (!OverlapsSolidExact(pos)) return;

        for (float d = 0.01f; d <= 0.6f; d += 0.01f)
        {
            Vector2[] dirs = { Vector2.up, Vector2.right, Vector2.left, Vector2.down };
            foreach (Vector2 dir in dirs)
            {
                Vector2 test = pos + dir * d;
                if (!OverlapsSolidExact(test))
                {
                    pos = test;
                    if (dir.x != 0) Speed.x = 0; else Speed.y = 0;
                    return;
                }
            }
        }
    }

    bool SolidAt(Vector2 at, float h)
    {
        return Physics2D.OverlapBox(BoxCenter(at, h), BoxSize(h), 0f, solidFilter, overlapBuf) > 0;
    }

    bool PointSolid(Vector2 p)
    {
        return Physics2D.OverlapPoint(p, solidFilter, overlapBuf) > 0;
    }

    // true if a one-way platform lies under 'at' (its top is not above our current feet)
    bool JumpThruAt(Vector2 at, float h)
    {
        int n = Physics2D.OverlapBox(BoxCenter(at, h), BoxSize(h), 0f, jtFilter, overlapBuf);
        for (int i = 0; i < n; i++)
            if (overlapBuf[i].bounds.max.y <= pos.y + jumpThruTolerance)
                return true;
        return false;
    }

    bool JumpThruOverlapNow()
    {
        return Physics2D.OverlapBox(BoxCenter(pos, Height), BoxSize(Height), 0f, jtFilter, overlapBuf) > 0;
    }

    bool GroundAt(Vector2 at)
    {
        Vector2 below = at + Vector2.down * contactProbe;
        return SolidAt(below, Height) || JumpThruAt(below, Height);
    }

    // ------------------------------------------------------------------ sprites

    void UpdateAnimState()
    {
        if (state == StDash)
            anim = Anim.Dash;
        else if (state == StClimb)
            anim = Anim.WallSlide;
        else if (onGround)
        {
            bool idle = Mathf.Abs(Speed.x) <= runAccel / 40f && moveX == 0;
            anim = idle ? Anim.Idle : Anim.Run;
        }
        else if (wallSlideDir != 0)
            anim = Anim.WallSlide;
        else if (Speed.y > 0)
            anim = Anim.Jump;
        else
            anim = Anim.Fall;
    }

    Sprite[] FramesFor(Anim a, out float fps)
    {
        switch (a)
        {
            case Anim.Run: fps = runFps; return runSprites;
            case Anim.Jump: fps = jumpFps; return jumpSprites;
            case Anim.Fall: fps = fallFps; return fallSprites;
            case Anim.WallSlide: fps = wallSlideFps; return wallSlideSprites;
            case Anim.Dash: fps = dashFps; return dashSprites;
            default: fps = idleFps; return idleSprites;
        }
    }

    void AnimateSprite()
    {
        if (spriteRenderer == null) return;

        if (anim != lastAnim)
        {
            lastAnim = anim;
            animTimer = 0f;
        }
        else
            animTimer += Time.deltaTime;

        ApplySprite(false);
    }

    void ApplySprite(bool force)
    {
        if (spriteRenderer == null) return;

        float fps;
        Sprite[] frames = FramesFor(anim, out fps);
        if (frames != null && frames.Length > 0)
        {
            int index = frames.Length == 1 || fps <= 0f ? 0 : (int)(animTimer * fps) % frames.Length;
            if (frames[index] != null)
                spriteRenderer.sprite = frames[index];
        }

        spriteRenderer.flipX = spriteFacesRight ? Facing < 0 : Facing > 0;
    }
}