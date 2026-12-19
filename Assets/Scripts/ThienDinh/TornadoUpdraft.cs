using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SpriteRenderer), typeof(BoxCollider2D))]
public sealed class TornadoUpdraft : MonoBehaviour
{
    [SerializeField] private Vector2 calmSeconds = new Vector2(2f, 5f);
    [SerializeField, Min(0.1f)] private float gustSeconds = 2.6f;
    [SerializeField, Min(0.1f)] private float riseSpeed = 5.6f;
    [SerializeField] private float releaseHeight = 2.2f;

    private Animator animationPlayer;
    private SpriteRenderer art;
    private BoxCollider2D volume;
    private float remaining;
    private bool blowing;

    private void Awake()
    {
        animationPlayer = GetComponent<Animator>();
        art = GetComponent<SpriteRenderer>();
        volume = GetComponent<BoxCollider2D>();
        SetGust(false);
    }

    private void FixedUpdate()
    {
        remaining -= Time.fixedDeltaTime;
        if (remaining <= 0f) SetGust(!blowing);
    }

    private void SetGust(bool active)
    {
        blowing = active;
        remaining = active ? gustSeconds : Random.Range(calmSeconds.x, calmSeconds.y);
        art.enabled = active;
        volume.enabled = active;
        animationPlayer.enabled = active;
        if (active) animationPlayer.Play(0, 0, 0f);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (blowing && other.TryGetComponent(out NatraController player) &&
            player.transform.position.y < releaseHeight)
            player.ApplyUpdraft(riseSpeed);
    }
}
