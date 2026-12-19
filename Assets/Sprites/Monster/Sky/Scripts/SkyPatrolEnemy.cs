using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public abstract class SkyPatrolEnemy : MonoBehaviour, IHealthSource
{
    private static readonly int NormalAttack = Animator.StringToHash("NormalAttack");
    private static readonly int TakeHit = Animator.StringToHash("TakeDamage");
    private static readonly int Die = Animator.StringToHash("Die");

    [Header("Patrol & Attack")]
    [SerializeField, Min(0f)] private float patrolDistance = 0.75f;
    [SerializeField, Min(0f)] private float patrolSpeed = 0.65f;
    [SerializeField, Min(0.1f)] private float attackInterval = 2.2f;
    [SerializeField, Min(0.1f)] private float attackRange = 1.55f;
    [SerializeField, Min(0.1f)] private float verticalAttackRange = 0.85f;
    [SerializeField] private bool facePlayer = true;
    [SerializeField] private bool defaultSpriteFacesLeft = true;

    [Header("Health")]
    [SerializeField, Min(1f)] private float maxHealth = 120f;
    [SerializeField, Min(0f)] private float hitFlashDuration = 0.12f;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsDead => CurrentHealth <= 0f;

    protected abstract bool IsPlayingSkill { get; }
    protected abstract void PlaySkill();
    protected abstract void StopSkill();

    private Animator animator;
    private SpriteRenderer bodyRenderer;
    private Collider2D hurtbox;
    private NatraController player;
    private Collider2D playerHurtbox;
    private Vector3 home;
    private Color baseColor;
    private float attackCooldown;
    private float hitFlash;
    private int patrolDirection;

    protected virtual void Awake()
    {
        animator = GetComponent<Animator>();
        bodyRenderer = GetComponent<SpriteRenderer>();
        hurtbox = GetComponent<Collider2D>();
        home = transform.position;
        baseColor = bodyRenderer.color;
        CurrentHealth = maxHealth;
        patrolDirection = (transform.localScale.x < 0f) == defaultSpriteFacesLeft ? 1 : -1;
        attackCooldown = 0.35f;
    }

    private void Start()
    {
        player = FindAnyObjectByType<NatraController>();
        if (player != null) playerHurtbox = player.GetComponent<CapsuleCollider2D>();
    }

    private void Update()
    {
        if (hitFlash > 0f)
        {
            hitFlash -= Time.deltaTime;
            if (hitFlash <= 0f) bodyRenderer.color = baseColor;
        }

        if (IsDead) return;

        attackCooldown -= Time.deltaTime;
        if (IsPlayingSkill || hitFlash > 0f) return;

        if (TryGetTarget(out float deltaX))
        {
            if (facePlayer && Mathf.Abs(deltaX) > 0.04f) FaceRight(deltaX > 0f);
            if (attackCooldown <= 0f) PerformNormalAttack();
            return;
        }

        if (patrolDistance <= 0f || patrolSpeed <= 0f) return;
        float endpoint = home.x + patrolDirection * patrolDistance;
        float x = Mathf.MoveTowards(transform.position.x, endpoint, patrolSpeed * Time.deltaTime);
        transform.position = new Vector3(x, home.y, home.z);
        FaceRight(patrolDirection > 0);
        if (Mathf.Approximately(x, endpoint)) patrolDirection = -patrolDirection;
    }

    public void PerformNormalAttack()
    {
        if (IsDead || IsPlayingSkill || !TryGetTarget(out float deltaX)) return;
        if (facePlayer && Mathf.Abs(deltaX) > 0.04f) FaceRight(deltaX > 0f);

        attackCooldown = attackInterval;
        animator.SetTrigger(NormalAttack);
        PlaySkill();
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || !(amount > 0f)) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        StopSkill();
        animator.ResetTrigger(NormalAttack);
        if (hitFlashDuration > 0f)
        {
            bodyRenderer.color = new Color(1f, 0.45f, 0.45f, baseColor.a);
            hitFlash = hitFlashDuration;
        }

        if (IsDead)
        {
            hurtbox.enabled = false;
            animator.ResetTrigger(TakeHit);
            animator.SetTrigger(Die);
            return;
        }

        attackCooldown = Mathf.Max(attackCooldown, 0.35f);
        animator.SetTrigger(TakeHit);
    }

    private bool TryGetTarget(out float deltaX)
    {
        deltaX = 0f;
        if (player == null || player.IsChangingScene || playerHurtbox == null || !playerHurtbox.enabled)
            return false;

        Vector2 delta = playerHurtbox.bounds.center - hurtbox.bounds.center;
        deltaX = delta.x;
        return Mathf.Abs(delta.x) <= attackRange && Mathf.Abs(delta.y) <= verticalAttackRange;
    }

    private void FaceRight(bool right)
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (right == defaultSpriteFacesLeft ? -1f : 1f);
        transform.localScale = scale;
    }

    private void OnDrawGizmosSelected()
    {
        var collider = GetComponent<Collider2D>();
        if (collider == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(collider.bounds.center, new Vector3(attackRange * 2f, verticalAttackRange * 2f, 0f));
    }
}
