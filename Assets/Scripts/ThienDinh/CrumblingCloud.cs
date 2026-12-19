using UnityEngine;

[RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class CrumblingCloud : MonoBehaviour
{
    [SerializeField] private Sprite brokenSprite;
    [SerializeField, Min(0.1f)] private float standingTime = 1.15f;
    [SerializeField, Min(0.1f)] private float crumbleTime = 0.28f;
    [SerializeField, Min(0.1f)] private float returnTime = 3.5f;

    private enum State { Ready, Breaking, Missing }

    private BoxCollider2D floor;
    private SpriteRenderer art;
    private Sprite intactSprite;
    private Color intactColor;
    private NatraController player;
    private State state;
    private float elapsed;

    private void Awake()
    {
        floor = GetComponent<BoxCollider2D>();
        art = GetComponent<SpriteRenderer>();
        intactSprite = art.sprite;
        intactColor = art.color;
    }

    private void Start() => player = FindAnyObjectByType<NatraController>();

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        switch (state)
        {
            case State.Ready:
                elapsed = player != null && player.IsStandingOn(floor) ? elapsed + dt : 0f;
                if (elapsed < standingTime) return;
                state = State.Breaking;
                elapsed = 0f;
                art.sprite = brokenSprite;
                break;
            case State.Breaking:
                elapsed += dt;
                Color fading = intactColor;
                fading.a *= 1f - Mathf.Clamp01(elapsed / crumbleTime);
                art.color = fading;
                if (elapsed < crumbleTime) return;
                floor.enabled = false;
                art.enabled = false;
                state = State.Missing;
                elapsed = 0f;
                break;
            case State.Missing:
                elapsed += dt;
                if (elapsed < returnTime) return;
                art.sprite = intactSprite;
                art.color = intactColor;
                art.enabled = true;
                floor.enabled = true;
                state = State.Ready;
                elapsed = 0f;
                break;
        }
    }
}
