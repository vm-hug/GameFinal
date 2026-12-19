using UnityEngine;

public sealed class BossEffectAutoDestroy : MonoBehaviour
{
    [SerializeField, Min(0.05f)] private float lifetime = 1.15f;

    [Header("Optional Drop-From-Above Motion")]
    [SerializeField, Min(0f)] private float dropFromHeight = 0f;
    [SerializeField, Min(0f)] private float dropDelay = 0.42f;
    [SerializeField, Min(0.05f)] private float dropDuration = 0.35f;

    private float _elapsed;
    private Vector3 _targetPos;
    private Vector3 _startPos;
    private NatraController _player;
    private Collider2D _hurtbox;
    private Rect _strike;
    private float _damage;
    private float _hitFrom;
    private bool _hit;

    public void Arm(NatraController player, Vector2 center, Vector2 size, float damage, float windup)
    {
        _player = player;
        if (player != null) _hurtbox = player.GetComponent<CapsuleCollider2D>();
        _strike = new Rect(center - size * .5f, size);
        _damage = damage;
        _hitFrom = dropFromHeight > 0f ? dropDelay + dropDuration : windup;
        _hit = false;
    }

    private void OnEnable()
    {
        _elapsed = 0f;
        _targetPos = transform.position;
        if (dropFromHeight > 0f)
        {
            _startPos = _targetPos + new Vector3(0f, dropFromHeight, 0f);
            transform.position = _startPos;
        }
    }

    private void Update()
    {
        _elapsed += Time.deltaTime;

        if (dropFromHeight > 0f)
        {
            if (_elapsed <= dropDelay)
            {
                transform.position = _startPos;
            }
            else
            {
                float t = Mathf.Clamp01((_elapsed - dropDelay) / dropDuration);
                // Gravity-like acceleration (ease-in cubic) for a heavy slam feel
                float eased = t * t * t;
                transform.position = Vector3.Lerp(_startPos, _targetPos, eased);
            }
        }

        if (!_hit && _hurtbox != null && _hurtbox.enabled && _elapsed >= _hitFrom && _elapsed <= _hitFrom + .26f)
        {
            Bounds bounds = _hurtbox.bounds;
            if (_strike.Overlaps(new Rect((Vector2)bounds.min, (Vector2)bounds.size)))
            {
                _hit = true;
                _player.TakeDamage(_damage);
            }
        }

        if (_elapsed >= lifetime)
            Destroy(gameObject);
    }
}
