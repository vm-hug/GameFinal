using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(BoxCollider2D))]
public class NatraSkillProjectile : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Initial forward speed of the launched skill wave (units/sec).")]
    [SerializeField] private float travelSpeed = 4.2f;
    [Tooltip("Smoothly slows down as the flame burst expands and dissipates.")]
    [SerializeField] private float deceleration = 4.5f;
    [Tooltip("Total lifetime matching 15 frames @ 20 FPS (0.75s).")]
    [SerializeField] private float lifetime = 0.75f;

    [Header("Damage (Ready for Monsters & Bosses)")]
    [SerializeField] private float damage = 50f;
    [SerializeField] private float hitboxActiveStart = 0.06f;
    [SerializeField] private float hitboxActiveEnd = 0.56f;
    [SerializeField] private LayerMask targetLayers = ~0;

    public float Damage => damage;
    public event Action<Collider2D, float> OnHitTarget;

    private BoxCollider2D _hitbox;
    private Transform _ownerRoot;
    private float _direction = 1f;
    private float _currentSpeed;
    private float _elapsed;
    private readonly HashSet<Collider2D> _hitTargets = new HashSet<Collider2D>();

    private void Awake()
    {
        _hitbox = GetComponent<BoxCollider2D>();
        _hitbox.isTrigger = true;
        _hitbox.enabled = false;
        _currentSpeed = travelSpeed;
    }

    public void Initialize(float direction, Transform ownerRoot)
    {
        _direction = direction >= 0f ? 1f : -1f;
        _ownerRoot = ownerRoot;
        _currentSpeed = travelSpeed;
        _elapsed = 0f;
        _hitTargets.Clear();

        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * _direction;
        transform.localScale = s;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _elapsed += dt;

        // Move forward in facing direction with smooth deceleration
        if (_currentSpeed > 0f)
        {
            transform.position += new Vector3(_direction * _currentSpeed * dt, 0f, 0f);
            _currentSpeed = Mathf.Max(0f, _currentSpeed - deceleration * dt);
        }

        bool active = _elapsed >= hitboxActiveStart && _elapsed <= hitboxActiveEnd;
        if (_hitbox != null && _hitbox.enabled != active)
            _hitbox.enabled = active;

        if (_elapsed >= lifetime)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_hitbox == null || !_hitbox.enabled) return;
        if (_ownerRoot != null && other.transform.root == _ownerRoot) return;
        if (other.GetComponentInParent<NatraController>() != null) return;
        if ((targetLayers.value & (1 << other.gameObject.layer)) == 0) return;
        if (!_hitTargets.Add(other)) return;

        OnHitTarget?.Invoke(other, damage);
        other.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
    }
}
