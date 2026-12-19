using UnityEngine;

[RequireComponent(typeof(Animator))]
public sealed class StormCloudPatrol : MonoBehaviour
{
    [SerializeField] private Transform leftCloud;
    [SerializeField] private Transform rightCloud;
    [SerializeField] private SpriteRenderer lightning;
    [SerializeField, Min(0.1f)] private float patrolTime = 2.2f;
    [SerializeField, Min(0.1f)] private float quietTime = 4f;
    [SerializeField, Min(0f)] private float damage = 18f;
    [SerializeField] private Vector2 lightningWindow = new Vector2(0.31f, 0.94f);
    [SerializeField] private float boltStretch = 1.75f;
    [SerializeField] private float boltDrop = 0.40f;

    private Animator animationPlayer;
    private NatraController player;
    private Collider2D playerBody;
    private Vector3 home;
    private float phaseOffset;
    private float quietRemaining;
    private bool playingStrike;
    private bool hitThisStrike;

    private void Start()
    {
        animationPlayer = GetComponent<Animator>();
        player = FindAnyObjectByType<NatraController>();
        if (player != null) playerBody = player.GetComponent<CapsuleCollider2D>();
        Transform bolt = lightning.transform;
        Vector3 scale = bolt.localScale;
        scale.y *= boltStretch;
        bolt.localScale = scale;
        bolt.position += Vector3.down * boltDrop;
        home = transform.position;
        float startFraction = Mathf.InverseLerp(leftCloud.position.x, rightCloud.position.x, home.x);
        phaseOffset = Mathf.Acos(1f - 2f * startFraction) / Mathf.PI * patrolTime;
        lightning.enabled = false;
        quietRemaining = quietTime;
    }

    private void Update()
    {
        float phase = Mathf.PingPong(Time.timeSinceLevelLoad + phaseOffset, patrolTime) / patrolTime;
        float eased = (1f - Mathf.Cos(Mathf.PI * phase)) * 0.5f;
        Vector3 position = home;
        position.x = Mathf.Lerp(leftCloud.position.x, rightCloud.position.x, eased);
        transform.position = position;

        if (playingStrike) return;
        quietRemaining -= Time.deltaTime;
        if (quietRemaining > 0f) return;

        animationPlayer.Play(0, 0, 0f);
        hitThisStrike = false;
        playingStrike = true;
        lightning.enabled = true;
    }

    private void LateUpdate()
    {
        if (!playingStrike) return;
        float phase = animationPlayer.GetCurrentAnimatorStateInfo(0).normalizedTime;
        if (phase >= lightningWindow.y)
        {
            playingStrike = false;
            lightning.enabled = false;
            quietRemaining = quietTime;
            return;
        }

        if (phase < lightningWindow.x || hitThisStrike || playerBody == null) return;
        Bounds playerBounds = playerBody.bounds;
        float x = lightning.transform.position.x;
        float floor = Mathf.Min(leftCloud.position.y, rightCloud.position.y) - 0.02f;
        if (playerBounds.min.x < x + 0.15f && playerBounds.max.x > x - 0.15f &&
            playerBounds.max.y >= floor && playerBounds.min.y < lightning.bounds.max.y)
        {
            hitThisStrike = true;
            player.TakeDamage(damage);
        }
    }
}
