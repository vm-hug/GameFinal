using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class ThuyCungMovingPlatform : MonoBehaviour
{
    [SerializeField] private Vector2 travel;
    [SerializeField, Min(0.1f)] private float tripDuration = 1.45f;
    [SerializeField, Min(0f)] private float stopDuration = 1.25f;
    [SerializeField] private bool startsHidden;
    [SerializeField] private bool waitForRider;

    private Rigidbody2D platformBody;
    private BoxCollider2D deck;
    private SpriteRenderer art;
    private NatraController player;
    private Vector2 home;
    private bool available;
    private int direction = 1;
    private float progress;
    private float wait;

    private void Awake()
    {
        platformBody = GetComponent<Rigidbody2D>();
        deck = GetComponent<BoxCollider2D>();
        art = GetComponent<SpriteRenderer>();
        home = platformBody.position;
        if (startsHidden)
        {
            deck.enabled = false;
            art.enabled = false;
        }
        else Activate();
    }

    private void Start() => player = FindAnyObjectByType<NatraController>();

    public void Activate()
    {
        if (available) return;
        available = true;
        deck.enabled = true;
        art.enabled = true;
        wait = stopDuration;
    }

    private void FixedUpdate()
    {
        if (!available) return;

        bool riding = player != null && player.IsStandingOn(deck);
        if (waitForRider)
        {
            if (!riding) return;
            waitForRider = false;
        }

        if (wait > 0f)
        {
            wait -= Time.fixedDeltaTime;
            return;
        }

        progress = Mathf.Clamp01(progress + direction * Time.fixedDeltaTime / tripDuration);
        var next = home + travel * Mathf.SmoothStep(0f, 1f, progress);
        var delta = next - platformBody.position;
        platformBody.MovePosition(next);
        if (riding) player.Ride(delta);

        if (progress == 0f || progress == 1f)
        {
            direction *= -1;
            wait = stopDuration;
        }
    }
}
