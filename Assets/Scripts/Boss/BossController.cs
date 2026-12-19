using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SpriteRenderer), typeof(Rigidbody2D))]
public sealed class BossController : MonoBehaviour, IHealthSource
{
    private static readonly int WalkHash = Animator.StringToHash("Base Layer.Walk");
    private static readonly int NormalAttackHash = Animator.StringToHash("Base Layer.NormalAttack");
    private static readonly int SkillAttackHash = Animator.StringToHash("Base Layer.SkillAttack");
    private static readonly int TakeDamageHash = Animator.StringToHash("Base Layer.TakeDamage");
    private static readonly int DeathHash = Animator.StringToHash("Base Layer.Death");

    [Header("Visuals & Facing")]
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private bool spriteFacesRight = true;
    [SerializeField] private bool startFacingRight = true;

    [Header("Stats")]
    [SerializeField, Min(1f)] private float maxHealth = 500f;
    [SerializeField, Min(0f)] private float hitFlashDuration = 0.12f;

    [Header("Movement / Patrol")]
    [SerializeField, Min(0f)] private float patrolDistance = 0.8f;
    [SerializeField, Min(0f)] private float patrolSpeed = 0.9f;
    [SerializeField] private ArenaWalkZone patrolArena;
    [SerializeField, Range(.4f, .95f)] private float patrolRing = .78f;
    [SerializeField, Min(0f)] private float feetOffset;
    [SerializeField] private GameObject exitGatePrefab;
    [SerializeField] private Vector2 exitGateOffset = new Vector2(0f, 0.35f);

    [Header("Attack Pattern (5 Normal -> 1 Skill)")]
    [SerializeField, Min(1)] private int normalAttacksBeforeSkill = 5;
    [SerializeField, Min(0.1f)] private float attackCooldown = 0.65f;
    [SerializeField, Min(0.1f)] private float normalAttackDuration = 1.15f;
    [SerializeField, Min(0.1f)] private float skillAttackDuration = 1.35f;

    [Header("Attack Effects")]
    [SerializeField] private GameObject normalAttackEffectPrefab;
    [SerializeField] private Vector2 normalEffectOffset = new Vector2(1.4f, 0.0f);
    [SerializeField, Min(0f)] private float normalEffectDelay = 0.40f;

    [SerializeField] private GameObject skillEffectPrefab;
    [SerializeField] private Vector2 skillEffectOffset = new Vector2(2.2f, 0.0f);
    [SerializeField, Min(0f)] private float skillEffectDelay = 0.45f;

    [SerializeField, Min(0f)] private float normalDamage = 15f;
    [SerializeField, Min(0f)] private float skillDamage = 30f;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public int MaxRage => Mathf.Max(1, normalAttacksBeforeSkill);
    public bool IsDead => CurrentHealth <= 0f;
    public int NormalAttackCount => _normalAttackCount;

    private Animator _animator;
    private Rigidbody2D _rb;
    private Collider2D _col;
    private Vector2 _home;
    private int _patrolDir;
    private bool _facingRight;
    private NatraController _player;
    private float _orbitAngle;
    private bool _onPatrolRing;

    private int _normalAttackCount;
    private float _cooldownTimer;
    private float _actionTimer;
    private bool _inAction;

    private bool _pendingEffect;
    private float _effectTimer;
    private GameObject _pendingEffectPrefab;
    private Vector2 _pendingEffectOffset;
    private bool _pendingSkill;

    private Color _baseColor = Color.white;
    private float _hitFlashTimer;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();
        _rb = GetComponent<Rigidbody2D>();
        _col = GetComponent<Collider2D>();

        CurrentHealth = maxHealth;
        if (bodyRenderer != null) _baseColor = bodyRenderer.color;
        _home = _rb != null ? _rb.position : (Vector2)transform.position;
        _facingRight = startFacingRight;
        _patrolDir = startFacingRight ? 1 : -1;
        ApplyFacing();

        if (patrolArena != null)
        {
            Vector2 relative = _home - Vector2.up * feetOffset - patrolArena.WorldCenter;
            _orbitAngle = Mathf.Atan2(relative.y / patrolArena.radiusY, relative.x / patrolArena.radiusX);
        }
        _cooldownTimer = attackCooldown * 0.6f;
    }

    private void Start() => _player = FindAnyObjectByType<NatraController>();

    private void Update()
    {
        if (_hitFlashTimer > 0f)
        {
            _hitFlashTimer -= Time.deltaTime;
            if (_hitFlashTimer <= 0f && bodyRenderer != null)
                bodyRenderer.color = _baseColor;
        }

        if (IsDead) return;

        if (_pendingEffect)
        {
            _effectTimer -= Time.deltaTime;
            if (_effectTimer <= 0f)
            {
                _pendingEffect = false;
                SpawnEffect(_pendingEffectPrefab, _pendingEffectOffset, _pendingSkill);
            }
        }

        if (_inAction)
        {
            _actionTimer -= Time.deltaTime;
            if (_actionTimer <= 0f)
            {
                _inAction = false;
                _cooldownTimer = attackCooldown;
                _animator.Play(WalkHash, 0, 0f);
            }
            return;
        }

        _cooldownTimer -= Time.deltaTime;
        if (_cooldownTimer <= 0f && (patrolArena == null || PlayerInReach()))
        {
            StartNextAttack();
        }
    }

    private void FixedUpdate()
    {
        if (IsDead || _inAction || patrolSpeed <= 0f) return;
        if (patrolArena != null)
        {
            PatrolEllipse();
            return;
        }
        if (patrolDistance <= 0f) return;

        float targetX = _home.x + patrolDistance * _patrolDir;
        float nextX = Mathf.MoveTowards(_rb.position.x, targetX, patrolSpeed * Time.fixedDeltaTime);
        _rb.MovePosition(new Vector2(nextX, _home.y));
        if (Mathf.Approximately(nextX, targetX))
            _patrolDir *= -1;
    }

    private bool PlayerInReach()
    {
        if (_player == null || _player.IsChangingScene) return false;
        Vector2 feet = _rb.position - Vector2.up * feetOffset;
        Vector2 delta = (Vector2)_player.transform.position - feet;
        return Mathf.Abs(delta.x) <= 3.1f && Mathf.Abs(delta.y) <= .9f;
    }

    private void PatrolEllipse()
    {
        float xRadius = patrolArena.radiusX * patrolRing;
        float yRadius = patrolArena.radiusY * patrolRing;
        float step = patrolSpeed * Time.fixedDeltaTime;
        if (_onPatrolRing)
        {
            Vector2 tangent = new Vector2(-Mathf.Sin(_orbitAngle) * xRadius, Mathf.Cos(_orbitAngle) * yRadius);
            _orbitAngle = Mathf.Repeat(_orbitAngle + _patrolDir * step / Mathf.Max(.15f, tangent.magnitude), 2f * Mathf.PI);
        }

        Vector2 target = patrolArena.WorldCenter + new Vector2(Mathf.Cos(_orbitAngle) * xRadius, Mathf.Sin(_orbitAngle) * yRadius);
        target.y += feetOffset;
        Vector2 position = _rb.position;
        Vector2 next = Vector2.MoveTowards(position, target, step);
        _onPatrolRing |= (next - target).sqrMagnitude < .0001f;
        FaceMovement(next.x - position.x);
        _rb.MovePosition(next);
    }

    private void FaceMovement(float deltaX)
    {
        if (Mathf.Abs(deltaX) < .001f || _facingRight == (deltaX > 0f)) return;
        _facingRight = deltaX > 0f;
        ApplyFacing();
    }

    private void StartNextAttack()
    {
        _inAction = true;
        if (patrolArena != null && _player != null)
            FaceMovement(_player.transform.position.x - _rb.position.x);

        if (_normalAttackCount < MaxRage)
        {
            _normalAttackCount++;
            _actionTimer = normalAttackDuration;
            _animator.Play(NormalAttackHash, 0, 0f);
            ScheduleEffect(normalAttackEffectPrefab, normalEffectOffset, normalEffectDelay, false);
        }
        else
        {
            _normalAttackCount = 0;
            _actionTimer = skillAttackDuration;
            _animator.Play(SkillAttackHash, 0, 0f);
            ScheduleEffect(skillEffectPrefab, skillEffectOffset, skillEffectDelay, true);
        }
    }

    private void ScheduleEffect(GameObject prefab, Vector2 offset, float delay, bool skill)
    {
        if (prefab == null) return;
        _pendingEffect = true;
        _pendingEffectPrefab = prefab;
        _pendingEffectOffset = offset;
        _pendingSkill = skill;
        _effectTimer = delay;
    }

    private void SpawnEffect(GameObject prefab, Vector2 offset, bool skill)
    {
        if (prefab == null) return;
        float dir = _facingRight ? 1f : -1f;
        Vector3 pos = transform.position + new Vector3(offset.x * dir, offset.y, 0f);
        GameObject fx = Instantiate(prefab, pos, Quaternion.identity);
        Vector3 s = fx.transform.localScale;
        s.x = Mathf.Abs(s.x) * (dir > 0f ? 1f : -1f);
        fx.transform.localScale = s;
        if (patrolArena != null && fx.TryGetComponent<BossEffectAutoDestroy>(out var effect))
        {
            var strikeCenter = new Vector2(pos.x, _rb.position.y - feetOffset + .35f);
            effect.Arm(_player, strikeCenter, skill ? new Vector2(3.4f, 1.6f) : new Vector2(2.3f, 1.25f),
                skill ? skillDamage : normalDamage, skill ? .18f : .08f);
        }
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || !(amount > 0f)) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        if (bodyRenderer != null && hitFlashDuration > 0f)
        {
            bodyRenderer.color = new Color(1f, 0.45f, 0.45f, _baseColor.a);
            _hitFlashTimer = hitFlashDuration;
        }

        if (IsDead)
        {
            _pendingEffect = false;
            _inAction = true;
            _normalAttackCount = 0;
            if (_col != null) _col.enabled = false;
            _animator.Play(DeathHash, 0, 0f);
            if (exitGatePrefab != null && patrolArena != null)
                Instantiate(exitGatePrefab, patrolArena.WorldCenter + exitGateOffset, Quaternion.identity);
            return;
        }

        if (!_inAction)
        {
            _inAction = true;
            _actionTimer = 0.55f;
            _animator.Play(TakeDamageHash, 0, 0f);
        }
    }

    private void ApplyFacing()
    {
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * (_facingRight == spriteFacesRight ? 1f : -1f);
        transform.localScale = s;
    }
}
