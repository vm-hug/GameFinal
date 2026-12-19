using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class ThuyCungFallingCrystal : MonoBehaviour
{
    [SerializeField] private ArenaWalkZone dangerArena;
    [SerializeField, Min(0.1f)] private float fallDistance = 2f;
    [SerializeField] private Vector2 waitRange = new Vector2(0.75f, 2.8f);
    [SerializeField, Min(0.1f)] private float fallDuration = 0.52f;
    [SerializeField, Min(1f)] private float damage = 35f;

    private enum Phase { Waiting, Warning, Falling, Recovering }
    private Phase phase;
    private Rigidbody2D crystalBody;
    private BoxCollider2D hitbox;
    private SpriteRenderer art;
    private NatraController player;
    private Vector2 home;
    private Color restingColor;
    private float timer;
    private bool didHit;

    private void Awake()
    {
        crystalBody = GetComponent<Rigidbody2D>();
        art = GetComponent<SpriteRenderer>();
        hitbox = GetComponent<BoxCollider2D>();
        home = crystalBody.position;
        restingColor = art.color;
        ResetCrystal();
    }

    private void Start() => player = FindAnyObjectByType<NatraController>();

    private void FixedUpdate()
    {
        if (phase == Phase.Waiting && (player == null || dangerArena == null ||
            !dangerArena.IsWithinHorizontalSpan(player.transform.position.x, 0.65f) ||
            Mathf.Abs(player.transform.position.y - dangerArena.WorldCenter.y) > 1f)) return;

        timer -= Time.fixedDeltaTime;
        switch (phase)
        {
            case Phase.Waiting when timer <= 0f:
                phase = Phase.Warning;
                timer = 0.36f;
                break;
            case Phase.Warning:
                art.color = Color.Lerp(restingColor, new Color(1f, 0.59f, 0.7f, restingColor.a), Mathf.PingPong(Time.time * 10f, 1f));
                if (timer > 0f) break;
                art.color = restingColor;
                phase = Phase.Falling;
                timer = fallDuration;
                hitbox.enabled = true;
                break;
            case Phase.Falling:
                float progress = Mathf.Clamp01(1f - timer / fallDuration);
                crystalBody.MovePosition(home + Vector2.down * (fallDistance * progress * progress));
                if (timer > -Time.fixedDeltaTime) break;
                hitbox.enabled = false;
                phase = Phase.Recovering;
                timer = 0.34f;
                break;
            case Phase.Recovering:
                if (timer < 0.18f) art.enabled = false;
                if (timer <= 0f) ResetCrystal();
                break;
        }
    }

    private void ResetCrystal()
    {
        crystalBody.position = home;
        hitbox.enabled = false;
        art.color = restingColor;
        art.enabled = true;
        didHit = false;
        phase = Phase.Waiting;
        timer = Random.Range(waitRange.x, waitRange.y);
    }

    private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
    private void OnTriggerStay2D(Collider2D other) => TryHit(other);

    private void TryHit(Collider2D other)
    {
        if (phase != Phase.Falling || didHit || !other.TryGetComponent(out NatraController target)) return;
        didHit = true;
        target.TakeDamage(damage);
    }
}
