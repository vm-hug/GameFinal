using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class NatraController : MonoBehaviour, IHealthSource
{
    private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
    private static readonly int SlashHash = Animator.StringToHash("Slash");
    private static readonly int JumpHash = Animator.StringToHash("Jump");

    [Header("Multiplayer / Player Slot")]
    [Tooltip("0 = Player 1 (WASD + Settings P1 keys), 1 = Player 2 (Arrows + Settings P2 keys).")]
    [SerializeField] private int playerIndex = 0;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4.2f;
    [SerializeField] private float arenaDepthSpeed = 2.4f;
    [SerializeField] private float stairSpeedMultiplier = 0.68f;
    [SerializeField] private float stairStepSharpness = 0.55f;
    [SerializeField] private float stairStepBobAmplitude = 0.035f;
    [SerializeField] private bool lockMovementDuringSlash = false;

    [Header("Jumping & Physics")]
    [SerializeField] private float jumpForce = 7.6f;
    [SerializeField] private float defaultGravityScale = 2.2f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float fallRespawnY = -4.6f;

    [Header("Actions")]
    [SerializeField] private float slashCooldown = 0.55f;
    [SerializeField] private NatraSlashEffect slashEffect;

    [Header("3-Hit Combo Skill")]
    [SerializeField] private NatraSkillProjectile skillWavePrefab;
    [SerializeField] private int slashesForSkill = 3;
    [SerializeField] private float comboResetTime = 2.5f;
    [SerializeField] private float skillSpawnDelay = 0.14f;
    [SerializeField] private Vector2 skillSpawnOffset = new Vector2(0.75f, 0.42f);

    [Header("Health & Damage")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float hitInvulnerabilityTime = 0.45f;
    [SerializeField] private float hitFlashDuration = 0.15f;

    public float CurrentHealth => _currentHealth;
    public float MaxHealth => maxHealth;
    public int PlayerIndex => playerIndex;
    public bool IsDead { get; private set; }
    public static event System.Action<NatraController> OnAnyPlayerDied;
    public void SetPlayerIndex(int index) => playerIndex = index == 1 ? 1 : 0;
    public bool IsChangingScene { get; private set; }
    public float SkillComboCharge => _pendingSkillSpawn
        ? 1f
        : Mathf.Clamp01(_slashComboCount / (float)Mathf.Max(1, slashesForSkill));
    public event System.Action<float, float> OnHealthChanged;

    private Animator _animator;
    private SpriteRenderer _sr;
    private Rigidbody2D _rb;
    private CapsuleCollider2D _col;
    private readonly RaycastHit2D[] _groundHits = new RaycastHit2D[8];

    private float _currentHealth;
    private float _invulnerableTimer;
    private float _hitFlashTimer;
    private Color _baseColor = Color.white;

    private float _slashTimer;
    private float _coyoteTimer;
    private float _jumpBufferTimer;
    private float _stairReenterCooldown;
    private float _arenaReenterCooldown;
    private int _slashComboCount;
    private float _comboResetTimer;
    private bool _pendingSkillSpawn;
    private float _skillSpawnTimer;
    private float _pendingSkillDir = 1f;

    private bool _facingRight = true;
    private bool _isGrounded;
    private Vector3 _lastSafePos;
    private Collider2D _groundSurface;

    private StairPath _activeStair;
    private float _stairProgress; // 0 = Top, 1 = Bottom
    private ArenaWalkZone _activeArena;
    private ArenaWalkZone _exitedArena;
    private float _arenaExitDirection;

    private StairPath[] _allStairs;
    private ArenaWalkZone[] _allArenas;

    private void Awake()
    {
        MainMenuSettings.SettingsData.EnsureLoaded();
        _animator = GetComponent<Animator>();
        _sr = GetComponent<SpriteRenderer>();
        _rb = GetComponent<Rigidbody2D>();
        _col = GetComponent<CapsuleCollider2D>();
        if (slashEffect == null)
            slashEffect = GetComponentInChildren<NatraSlashEffect>(true);

        _currentHealth = maxHealth;
        _baseColor = _sr != null ? _sr.color : Color.white;
        _facingRight = transform.localScale.x >= 0f;
        _lastSafePos = transform.position;

        SetDynamicPhysics();
    }

    private void Start()
    {
        FindWalkways();
        IgnoreOtherPlayers();
    }

    public void IgnoreOtherPlayers()
    {
        if (_col == null) return;
        var allPlayers = FindObjectsByType<NatraController>();
        foreach (var other in allPlayers)
        {
            if (other != null && other != this && other._col != null)
                Physics2D.IgnoreCollision(_col, other._col, true);
        }
    }

    private void FindWalkways()
    {
        _allStairs = FindObjectsByType<StairPath>();
        _allArenas = FindObjectsByType<ArenaWalkZone>();
    }

    private void ResetNavigation()
    {
        FindWalkways();
        _activeStair = null;
        _activeArena = null;
        _exitedArena = null;
        _groundSurface = null;
        _isGrounded = false;
        _arenaReenterCooldown = 0f;
        _stairReenterCooldown = 0f;
        _jumpBufferTimer = 0f;
        _coyoteTimer = 0f;
    }

    internal void EnterBossArena()
    {
        ResetNavigation();
        var arena = System.Array.Find(_allArenas, zone => !zone.allowSideExit);
        if (arena != null)
        {
            Vector2 spawn = arena.WorldCenter;
            transform.position = new Vector3(spawn.x, spawn.y, transform.position.z);
            EnterCircularArena(arena);
        }

        _lastSafePos = transform.position;
    }

    internal void EnterMapAt(Transform spawn, float mapJumpForce, float mapFallRespawnY, LayerMask mapGroundLayers)
    {
        ResetNavigation();
        transform.SetPositionAndRotation(spawn.position, spawn.rotation);
        transform.localScale = spawn.localScale;
        _facingRight = transform.localScale.x >= 0f;
        jumpForce = mapJumpForce;
        fallRespawnY = mapFallRespawnY;
        groundLayers = mapGroundLayers;
        _lastSafePos = transform.position;
        SetDynamicPhysics();
    }

    internal void BeginGateTransition()
    {
        IsChangingScene = true;
        _animator.SetBool(IsRunningHash, false);
        _hitFlashTimer = 0f;
        _sr.color = _baseColor;
        if (slashEffect != null) slashEffect.HideImmediate();
        if (_rb == null) return;
        _rb.linearVelocity = Vector2.zero;
        _rb.simulated = false;
    }

    internal IEnumerator FadeForGate(float alpha, float duration)
    {
        Color color = _sr.color;
        float startAlpha = color.a;
        float targetAlpha = _baseColor.a * alpha;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            color.a = Mathf.Lerp(startAlpha, targetAlpha, Mathf.SmoothStep(0f, 1f, elapsed / duration));
            _sr.color = color;
            yield return null;
        }

        color.a = targetAlpha;
        _sr.color = color;
    }

    internal void ArriveFromGate(float duration)
    {
        Color color = _sr.color;
        color.a = 0f;
        _sr.color = color;
        StartCoroutine(Reappear(duration));
    }

    private IEnumerator Reappear(float duration)
    {
        yield return FadeForGate(1f, duration);
        if (_rb != null) _rb.simulated = true;
        IsChangingScene = false;
    }

    private void Update()
    {
        if (IsChangingScene || IsDead || Time.timeScale <= 0f) return;

        if (_invulnerableTimer > 0f) _invulnerableTimer -= Time.deltaTime;
        if (_hitFlashTimer > 0f)
        {
            _hitFlashTimer -= Time.deltaTime;
            if (_hitFlashTimer <= 0f && _sr != null)
                _sr.color = _baseColor;
        }
        if (_slashTimer > 0f) _slashTimer -= Time.deltaTime;
        if (_stairReenterCooldown > 0f) _stairReenterCooldown -= Time.deltaTime;
        if (_arenaReenterCooldown > 0f) _arenaReenterCooldown -= Time.deltaTime;
        if (_comboResetTimer > 0f)
        {
            _comboResetTimer -= Time.deltaTime;
            if (_comboResetTimer <= 0f) _slashComboCount = 0;
        }
        if (_pendingSkillSpawn)
        {
            _skillSpawnTimer -= Time.deltaTime;
            if (_skillSpawnTimer <= 0f)
            {
                _pendingSkillSpawn = false;
                SpawnSkillWave(_pendingSkillDir);
            }
        }

        float moveX = ReadHorizontalInput();
        float moveY = ReadVerticalInput();
        bool slashPressed = ReadSlashPressed();
        bool dedicatedJumpPressed = ReadDedicatedJumpPressed();
        bool upJumpPressed = ReadUpPressed();

        StepMovement(moveX, moveY, slashPressed, dedicatedJumpPressed, upJumpPressed, Time.deltaTime);
    }

    private void StepMovement(float moveX, float moveY, bool slashPressed, bool dedicatedJumpPressed, bool upJumpPressed, float dt)
    {
        if (slashPressed && _slashTimer <= 0f)
        {
            _animator.SetTrigger(SlashHash);
            _slashTimer = slashCooldown;

            _slashComboCount++;
            _comboResetTimer = comboResetTime;

            if (skillWavePrefab != null && _slashComboCount >= Mathf.Max(1, slashesForSkill))
            {
                _slashComboCount = 0;
                _pendingSkillDir = _facingRight ? 1f : -1f;
                if (skillSpawnDelay > 0f)
                {
                    _pendingSkillSpawn = true;
                    _skillSpawnTimer = skillSpawnDelay;
                }
                else
                {
                    SpawnSkillWave(_pendingSkillDir);
                }
            }
            else if (slashEffect != null)
            {
                slashEffect.Play();
            }
        }

        // Shift/K/J always jumps; W/UpArrow jumps when outside circular arenas and stairs
        bool wantJump = dedicatedJumpPressed || (upJumpPressed && _activeArena == null && _activeStair == null);
        if (wantJump)
            _jumpBufferTimer = jumpBufferTime;
        else if (_jumpBufferTimer > 0f)
            _jumpBufferTimer -= dt;

        bool locked = lockMovementDuringSlash && _slashTimer > 0f;
        float effX = locked ? 0f : moveX;
        float effY = locked ? 0f : moveY;

        if (effX > 0.01f && !_facingRight) Flip(true);
        else if (effX < -0.01f && _facingRight) Flip(false);

        if (_activeStair != null)
        {
            UpdateOnStairs(effX, effY, dedicatedJumpPressed, dt);
            return;
        }

        if (_activeArena != null)
        {
            _coyoteTimer = coyoteTime;
            _lastSafePos = transform.position;

            if (_jumpBufferTimer > 0f)
            {
                PerformJump(effX);
                return;
            }

            // Check stepping onto stairs from the arena rim.
            if (_stairReenterCooldown <= 0f && TryEnterStairs(effX, effY)) return;

            UpdateInCircularArena(effX, effY, dt);
            return;
        }

        UpdateGroundedAndDetectArena(effX);

        if (_isGrounded || _activeArena != null)
        {
            _coyoteTimer = coyoteTime;
            if (_groundSurface == null ||
                (!_groundSurface.TryGetComponent<ThuyCungMovingPlatform>(out _) &&
                 !_groundSurface.TryGetComponent<CrumblingCloud>(out _)))
                _lastSafePos = transform.position;
        }
        else if (_coyoteTimer > 0f)
        {
            _coyoteTimer -= dt;
        }

        bool canJump = _jumpBufferTimer > 0f && _coyoteTimer > 0f;
        // Explicit jump input takes priority at a staircase entrance. Up still lets you climb.
        if (!(dedicatedJumpPressed && canJump) && _stairReenterCooldown <= 0f &&
            (_isGrounded || _activeArena != null) && TryEnterStairs(effX, effY))
            return;

        if (canJump)
        {
            PerformJump(effX);
            return;
        }

        if (_activeArena != null)
        {
            UpdateInCircularArena(effX, effY, dt);
            return;
        }

        UpdatePlatformerMovement(effX, dt);

        if (transform.position.y < fallRespawnY)
        {
            transform.position = _lastSafePos + new Vector3(0f, 0.25f, 0f);
            SetDynamicPhysics();
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }
    }

    private void SetKinematicNavigation()
    {
        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.gravityScale = 0f;
            _rb.bodyType = RigidbodyType2D.Kinematic;
        }
        if (_col != null)
        {
            _col.enabled = true;
            _col.isTrigger = true;
        }
    }

    private void SetDynamicPhysics()
    {
        if (_col != null)
        {
            _col.enabled = true;
            _col.isTrigger = false;
        }
        if (_rb != null)
        {
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = defaultGravityScale;
            _rb.freezeRotation = true;
        }
    }

    private void UpdateGroundedAndDetectArena(float horizontalInput)
    {
        Vector2 feet = transform.position;
        bool fallingOrFlat = _rb == null || _rb.linearVelocity.y <= 0.15f;
        if (_exitedArena != null && (!_exitedArena.ContainsPoint(feet, 0.14f) || horizontalInput * _arenaExitDirection < -0.1f))
            _exitedArena = null;

        _groundSurface = null;
        if (_rb != null && _col != null && _rb.bodyType == RigidbodyType2D.Dynamic)
        {
            if (fallingOrFlat)
            {
                var filter = new ContactFilter2D { useTriggers = false };
                filter.SetLayerMask(groundLayers);
                int count = _col.Cast(Vector2.down, filter, _groundHits, 0.09f);
                for (int i = 0; i < count; i++)
                {
                    var hit = _groundHits[i];
                    float surfaceY = hit.collider is EdgeCollider2D ? hit.point.y : hit.collider.bounds.max.y;
                    if (hit.normal.y < 0.55f || feet.y < surfaceY - 0.12f) continue;
                    _groundSurface = hit.collider;
                    break;
                }
            }
            _isGrounded = _groundSurface != null;
        }
        else
        {
            _isGrounded = true;
        }

        if (_arenaReenterCooldown <= 0f && fallingOrFlat && _allArenas != null &&
            (_groundSurface == null || !_groundSurface.TryGetComponent<ThuyCungMovingPlatform>(out _)))
        {
            foreach (var arena in _allArenas)
            {
                if (arena != null && arena != _exitedArena && arena.ContainsPoint(feet, 0.08f))
                {
                    EnterCircularArena(arena);
                    return;
                }
            }
        }
    }

    public bool IsStandingOn(Collider2D surface)
    {
        if (surface == null || !surface.enabled || _rb == null || _col == null ||
            _activeArena != null || _activeStair != null || _rb.linearVelocity.y > 0.65f) return false;

        var feet = _col.bounds;
        var deck = surface.bounds;
        return feet.min.x < deck.max.x && feet.max.x > deck.min.x &&
            feet.min.y >= deck.max.y - 0.08f && feet.min.y <= deck.max.y + 0.07f;
    }

    public void ApplyUpdraft(float riseSpeed)
    {
        if (_rb == null) return;
        if (_activeArena != null) ExitCircularArena();
        if (_activeStair != null)
        {
            _activeStair = null;
            SetDynamicPhysics();
        }

        _stairReenterCooldown = 0.25f;
        _isGrounded = false;
        _coyoteTimer = 0f;
        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, Mathf.Max(_rb.linearVelocity.y, riseSpeed));
    }

    public void Ride(Vector2 delta)
    {
        if (_rb != null) _rb.position += delta;
    }

    private void EnterCircularArena(ArenaWalkZone arena)
    {
        _activeArena = arena;
        _exitedArena = null;
        _isGrounded = true;
        SetKinematicNavigation();
        Vector2 clamped = _activeArena.ClampInsideEllipse(transform.position);
        transform.position = new Vector3(clamped.x, clamped.y, transform.position.z);
    }

    private void ExitCircularArena(float reenterDelay = 0.20f)
    {
        _activeArena = null;
        _arenaReenterCooldown = reenterDelay;
        SetDynamicPhysics();
    }

    private void UpdateInCircularArena(float effX, float effY, float dt)
    {
        Vector2 pos = transform.position;
        var input = Vector2.ClampMagnitude(new Vector2(effX, effY), 1f);
        Vector2 delta = new Vector2(input.x * moveSpeed, input.y * arenaDepthSpeed) * dt;
        Vector2 next = _activeArena.MoveOnFloor(pos, delta, out bool leavesSide);
        if (leavesSide)
        {
            _exitedArena = _activeArena;
            _arenaExitDirection = Mathf.Sign(effX);
            ExitCircularArena(0f);
            next.y += 0.015f;
            if (_rb != null)
            {
                _rb.position = next;
                _rb.linearVelocity = new Vector2(effX * moveSpeed, 0f);
            }
        }
        transform.position = new Vector3(next.x, next.y, transform.position.z);

        bool moving = Mathf.Abs(effX) > 0.01f || Mathf.Abs(effY) > 0.01f;
        _animator.SetBool(IsRunningHash, moving);
    }

    private bool TryEnterStairs(float effX, float effY)
    {
        if (_allStairs == null || (Mathf.Abs(effX) < 0.01f && Mathf.Abs(effY) < 0.01f))
            return false;

        Vector2 feet = transform.position;
        StairPath best = null;
        float bestDist = float.MaxValue;
        float startT = 0f;

        foreach (var stair in _allStairs)
        {
            if (stair == null || stair.localWaypoints == null || stair.localWaypoints.Length < 2)
                continue;

            float downSign = stair.DownHorizontalSign;

            // Enter from TOP (going down)
            float distTop = Vector2.Distance(feet, stair.TopPoint);
            bool movingTowardBottom = (effX * downSign > 0.1f) || (effY < -0.1f);
            bool downSatisfied = !stair.requireDownToEnterTop || (effY < -0.1f);
            if (distTop <= stair.entryRadius && movingTowardBottom && downSatisfied && distTop < bestDist)
            {
                best = stair;
                bestDist = distTop;
                startT = 0.02f;
            }

            // Enter from BOTTOM (going up) — do not climb up while player is actively holding Down (S)
            float distBottom = Vector2.Distance(feet, stair.BottomPoint);
            bool movingTowardTop = (effX * downSign < -0.1f && effY >= -0.1f) || (effY > 0.1f);
            if (distBottom <= stair.entryRadius && movingTowardTop && distBottom < bestDist)
            {
                best = stair;
                bestDist = distBottom;
                startT = 0.98f;
            }
        }

        if (best == null) return false;

        _activeArena = null;
        _activeStair = best;
        _stairProgress = startT;
        SetKinematicNavigation();

        Vector2 p = _activeStair.EvaluateStepped(_stairProgress, stairStepSharpness);
        transform.position = new Vector3(p.x, p.y, transform.position.z);
        _animator.SetBool(IsRunningHash, true);
        return true;
    }

    private void UpdateOnStairs(float effX, float effY, bool dedicatedJumpPressed, float dt)
    {
        if (dedicatedJumpPressed)
        {
            _activeStair = null;
            _stairReenterCooldown = 0.25f;
            PerformJump(effX);
            return;
        }

        float downSign = _activeStair.DownHorizontalSign;
        float alongInput = Mathf.Abs(effY) > 0.05f ? -effY : effX * downSign;

        bool moving = Mathf.Abs(alongInput) > 0.05f;
        if (moving)
        {
            float visualDirX = alongInput * downSign;
            if (visualDirX > 0.01f && !_facingRight) Flip(true);
            else if (visualDirX < -0.01f && _facingRight) Flip(false);

            float speedAlong = moveSpeed * stairSpeedMultiplier;
            float deltaT = (alongInput * speedAlong * dt) / _activeStair.GetTotalLength();
            _stairProgress += deltaT;
        }

        if (_stairProgress <= 0f || _stairProgress >= 1f)
        {
            StairPath prevStair = _activeStair;
            Vector2 exitPt = _stairProgress <= 0f ? prevStair.TopPoint : prevStair.BottomPoint;
            transform.position = new Vector3(exitPt.x, exitPt.y + 0.02f, transform.position.z);
            _activeStair = null;
            _stairReenterCooldown = 0.22f;
            SetDynamicPhysics();
            if (effY < -0.1f && TryEnterChainedStair(prevStair, effY)) return;
            UpdateGroundedAndDetectArena(effX);
            // On the climb back, stop on an arena before continuing up the next flight.
            if (_activeArena == null && effY > 0.1f) TryEnterChainedStair(prevStair, effY);
            return;
        }

        // Realistic stepped position + subtle foot-lift bob per step
        Vector2 steppedPos = _activeStair.EvaluateStepped(_stairProgress, stairStepSharpness);
        float stepPhase = (_stairProgress * _activeStair.stepCount) % 1f;
        float bob = moving && !_activeStair.smoothSurface ? Mathf.Sin(stepPhase * Mathf.PI) * stairStepBobAmplitude : 0f;
        transform.position = new Vector3(steppedPos.x, steppedPos.y + bob, transform.position.z);
        _animator.SetBool(IsRunningHash, moving);
    }

    private bool TryEnterChainedStair(StairPath exclude, float effY)
    {
        if (_allStairs == null) return false;
        Vector2 feet = transform.position;
        foreach (var stair in _allStairs)
        {
            if (stair == null || stair == exclude) continue;
            if (Vector2.Distance(feet, stair.TopPoint) <= stair.entryRadius && effY < -0.1f)
            {
                _activeStair = stair;
                _stairProgress = 0.02f;
                _stairReenterCooldown = 0f;
                SetKinematicNavigation();
                return true;
            }
            if (Vector2.Distance(feet, stair.BottomPoint) <= stair.entryRadius && effY > 0.1f)
            {
                _activeStair = stair;
                _stairProgress = 0.98f;
                _stairReenterCooldown = 0f;
                SetKinematicNavigation();
                return true;
            }
        }
        return false;
    }

    private void PerformJump(float effX)
    {
        ExitCircularArena(0.22f);
        _activeStair = null;
        _isGrounded = false;
        _coyoteTimer = 0f;
        _jumpBufferTimer = 0f;

        SetDynamicPhysics();
        if (_rb != null)
            _rb.linearVelocity = new Vector2(effX * moveSpeed, jumpForce);
        _animator.SetTrigger(JumpHash);
    }

    private void UpdatePlatformerMovement(float effX, float dt)
    {
        if (_rb != null && _rb.bodyType == RigidbodyType2D.Dynamic)
        {
            _rb.gravityScale = defaultGravityScale;
            _rb.linearVelocity = new Vector2(effX * moveSpeed, _rb.linearVelocity.y);
        }
        else
        {
            transform.position += new Vector3(effX * moveSpeed * dt, 0f, 0f);
        }

        _animator.SetBool(IsRunningHash, Mathf.Abs(effX) > 0.01f && _isGrounded);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || IsChangingScene || amount <= 0f || _invulnerableTimer > 0f) return;

        _currentHealth = Mathf.Max(0f, _currentHealth - amount);
        _invulnerableTimer = hitInvulnerabilityTime;
        if (_sr != null)
        {
            _sr.color = new Color(1f, 0.35f, 0.35f, 1f);
            _hitFlashTimer = hitFlashDuration;
        }

        OnHealthChanged?.Invoke(_currentHealth, maxHealth);

        if (_currentHealth <= 0f)
        {
            if (GlobalGameUIController.Instance != null)
            {
                IsDead = true;
                _pendingSkillSpawn = false;
                ExitCircularArena(0.25f);
                _activeStair = null;
                if (_rb != null)
                {
                    _rb.linearVelocity = Vector2.zero;
                    _rb.simulated = false;
                }
                if (_col != null) _col.enabled = false;
                if (_sr != null) _sr.color = new Color(0.55f, 0.55f, 0.55f, 0.7f);
                if (_animator != null) _animator.SetBool(IsRunningHash, false);
                OnAnyPlayerDied?.Invoke(this);
                return;
            }

            _currentHealth = maxHealth;
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            transform.position = _lastSafePos + new Vector3(0f, 0.25f, 0f);
            ExitCircularArena(0.25f);
            _activeStair = null;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }
    }

    public void KillFromHazard()
    {
        _invulnerableTimer = 0f;
        TakeDamage(maxHealth);
    }

    public void RestoreHealth(float amount)
    {
        _currentHealth = Mathf.Min(maxHealth, _currentHealth + Mathf.Max(0f, amount));
        OnHealthChanged?.Invoke(_currentHealth, maxHealth);
    }

    private void SpawnSkillWave(float dir)
    {
        if (skillWavePrefab == null) return;
        Vector3 spawnPos = transform.position + new Vector3(skillSpawnOffset.x * dir, skillSpawnOffset.y, 0f);
        NatraSkillProjectile proj = Instantiate(skillWavePrefab, spawnPos, Quaternion.identity);
        proj.Initialize(dir, transform.root);
    }

    private void Flip(bool faceRight)
    {
        _facingRight = faceRight;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (faceRight ? 1f : -1f);
        transform.localScale = scale;
    }

    private bool IsSinglePlayerMode => MainMenuSettings.CharacterSelectData.PlayerCount == 1;

    private float ReadHorizontalInput()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return 0f;
        float dir = 0f;
        if (playerIndex == 0)
        {
            if (kb.aKey.isPressed || (IsSinglePlayerMode && kb.leftArrowKey.isPressed)) dir -= 1f;
            if (kb.dKey.isPressed || (IsSinglePlayerMode && kb.rightArrowKey.isPressed)) dir += 1f;
        }
        else
        {
            if (kb.leftArrowKey.isPressed) dir -= 1f;
            if (kb.rightArrowKey.isPressed) dir += 1f;
        }
        return dir;
#else
        return Input.GetAxisRaw("Horizontal");
#endif
    }

    private float ReadVerticalInput()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return 0f;
        float dir = 0f;
        if (playerIndex == 0)
        {
            if (kb.sKey.isPressed || (IsSinglePlayerMode && kb.downArrowKey.isPressed)) dir -= 1f;
            if (kb.wKey.isPressed || (IsSinglePlayerMode && kb.upArrowKey.isPressed)) dir += 1f;
        }
        else
        {
            if (kb.downArrowKey.isPressed) dir -= 1f;
            if (kb.upArrowKey.isPressed) dir += 1f;
        }
        return dir;
#else
        return Input.GetAxisRaw("Vertical");
#endif
    }

    private static bool WasKeyOrNumpadPressed(Keyboard kb, Key key)
    {
        if (kb == null || key == Key.None) return false;
        if (kb[key] != null && kb[key].wasPressedThisFrame) return true;
        if (key >= Key.Digit0 && key <= Key.Digit9)
        {
            Key numpad = Key.Numpad0 + (key - Key.Digit0);
            if (kb[numpad] != null && kb[numpad].wasPressedThisFrame) return true;
        }
        return false;
    }

    private bool ReadSlashPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return false;
        Key bound = playerIndex == 0
            ? MainMenuSettings.SettingsData.P1AttackKey
            : MainMenuSettings.SettingsData.P2AttackKey;
        return WasKeyOrNumpadPressed(kb, bound);
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    private bool ReadDedicatedJumpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return false;
        Key bound = playerIndex == 0
            ? MainMenuSettings.SettingsData.P1JumpKey
            : MainMenuSettings.SettingsData.P2JumpKey;
        return WasKeyOrNumpadPressed(kb, bound);
#else
        return Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.J);
#endif
    }

    private bool ReadUpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return false;
        if (playerIndex == 0)
            return kb.wKey.wasPressedThisFrame || (IsSinglePlayerMode && kb.upArrowKey.wasPressedThisFrame);
        return kb.upArrowKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
#endif
    }
}
