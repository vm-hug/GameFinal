using UnityEngine;

[RequireComponent(typeof(Animator), typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public sealed class BeachMonster : MonoBehaviour, IHealthSource
{
    private static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");
    private static readonly int Attack = Animator.StringToHash("Base Layer.Attack");
    private static readonly int Hit = Animator.StringToHash("Base Layer.TakeDamage");
    private static readonly int Death = Animator.StringToHash("Base Layer.Death");

    [SerializeField] private Transform facing;
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private bool spriteFacesRight = true;
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField, Min(0f)] private float hitFlashDuration = 0.12f;
    [SerializeField, Min(0.1f)] private float attackInterval = 2f;
    [SerializeField, Min(0f)] private float patrolDistance = 0.35f;
    [SerializeField, Min(0f)] private float patrolSpeed = 0.65f;
    [SerializeField, Min(0.1f)] private float attackRange = 1.45f;
    [SerializeField, Min(0.1f)] private float verticalAttackRange = 0.85f;

    [SerializeField] private BoxCollider2D attackHitbox;
    [SerializeField, Min(0f)] private float attackDamage = 15f;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsDead => CurrentHealth <= 0f;

    private Animator animator;
    private Rigidbody2D body;
    private CapsuleCollider2D hurtbox;
    private NatraController player;
    private CapsuleCollider2D playerHurtbox;
    private bool hitThisAttack;
    private Vector2 home;
    private float nextAttack;
    private int patrolDirection;
    private Color colorBeforeHit;
    private float hitFlashRemaining;

    private bool IsInLocomotion => animator.GetCurrentAnimatorStateInfo(0).fullPathHash == Locomotion;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        body = GetComponent<Rigidbody2D>();
        hurtbox = GetComponent<CapsuleCollider2D>();
        home = body.position;
        CurrentHealth = maxHealth;
        patrolDirection = spriteFacesRight ? 1 : -1;
        nextAttack = attackInterval * 0.5f;
        CloseAttackHitbox();
    }

    private void Start()
    {
        player = FindAnyObjectByType<NatraController>();
        if (player != null) playerHurtbox = player.GetComponent<CapsuleCollider2D>();
    }

    private void Update()
    {
        if (hitFlashRemaining > 0f)
        {
            hitFlashRemaining -= Time.deltaTime;
            if (hitFlashRemaining <= 0f) RestoreBodyColor();
        }

        if (IsDead) return;
        nextAttack -= Time.deltaTime;
        if (!IsInLocomotion || !TryGetTarget(out float deltaX)) return;
        if (Mathf.Abs(deltaX) > 0.04f) Face(deltaX > 0f);
        if (nextAttack > 0f) return;

        nextAttack = attackInterval;
        hitThisAttack = false;
        animator.Play(Attack, 0, 0f);
    }

    private void FixedUpdate()
    {
        if (!IsDead && player != null && !player.IsChangingScene &&
            attackHitbox != null && attackHitbox.enabled && !hitThisAttack &&
            playerHurtbox != null && playerHurtbox.enabled &&
            attackHitbox.Distance(playerHurtbox).isOverlapped)
        {
            hitThisAttack = true;
            player.TakeDamage(attackDamage);
        }

        if (IsDead || patrolDistance <= 0f || patrolSpeed <= 0f || !IsInLocomotion || TryGetTarget(out _)) return;

        float destination = home.x + patrolDistance * patrolDirection;
        float x = Mathf.MoveTowards(body.position.x, destination, patrolSpeed * Time.fixedDeltaTime);
        Face(patrolDirection > 0);
        body.MovePosition(new Vector2(x, home.y));
        if (Mathf.Approximately(x, destination)) patrolDirection *= -1;
    }

    // Natra's slash and skill wave deliver damage to the GameObject that owns the hit collider.
    public void TakeDamage(float amount)
    {
        if (IsDead || !(amount > 0f)) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        CloseAttackHitbox();
        FlashOnHit();
        if (IsDead)
        {
            hurtbox.enabled = false;
            animator.Play(Death, 0, 0f);
            return;
        }

        animator.Play(Hit, 0, 0f);
    }

    public void OpenAttackHitbox()
    {
        if (!IsDead && attackHitbox != null)
            attackHitbox.enabled = true;
    }

    public void CloseAttackHitbox()
    {
        if (attackHitbox != null)
            attackHitbox.enabled = false;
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

    private void OnDrawGizmosSelected()
    {
        var collider = GetComponent<CapsuleCollider2D>();
        if (collider == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(collider.bounds.center, new Vector3(attackRange * 2f, verticalAttackRange * 2f, 0f));
    }

    private void FlashOnHit()
    {
        if (bodyRenderer == null || hitFlashDuration <= 0f) return;

        if (hitFlashRemaining <= 0f) colorBeforeHit = bodyRenderer.color;
        bodyRenderer.color = new Color(1f, 0.45f, 0.45f, colorBeforeHit.a);
        hitFlashRemaining = hitFlashDuration;
    }

    private void OnDisable()
    {
        CloseAttackHitbox();
        if (hitFlashRemaining > 0f) RestoreBodyColor();
    }

    private void RestoreBodyColor()
    {
        hitFlashRemaining = 0f;
        if (bodyRenderer != null) bodyRenderer.color = colorBeforeHit;
    }

    private void Face(bool right)
    {
        var scale = facing.localScale;
        scale.x = Mathf.Abs(scale.x) * (right == spriteFacesRight ? 1f : -1f);
        facing.localScale = scale;
    }
}
