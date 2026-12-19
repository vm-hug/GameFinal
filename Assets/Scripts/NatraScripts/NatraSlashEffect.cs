using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(BoxCollider2D))]
public class NatraSlashEffect : MonoBehaviour
{
    private static readonly int SlashPlayStateHash = Animator.StringToHash("NatraSlashVFX_Play");

    [Header("Timing")]
    [Tooltip("Delay after pressing Space so the slash VFX appears right as Natra swings the spear.")]
    [SerializeField] private float spawnDelay = 0.14f;
    [Tooltip("Total duration of the 8-frame slash VFX clip (8 frames @ 24 FPS = 0.333s).")]
    [SerializeField] private float effectDuration = 0.34f;
    [Tooltip("Start and end time (relative to VFX start) when the damage hitbox is active.")]
    [SerializeField] private float hitboxActiveStart = 0.04f;
    [SerializeField] private float hitboxActiveEnd = 0.25f;

    [Header("Damage (Ready for Monsters & Bosses)")]
    [SerializeField] private float damage = 25f;
    [SerializeField] private LayerMask targetLayers = ~0;

    public float Damage => damage;
    public event Action<Collider2D, float> OnHitTarget;

    private SpriteRenderer _sr;
    private Animator _animator;
    private BoxCollider2D _hitbox;

    private bool _pendingStart;
    private bool _playing;
    private float _timer;
    private readonly HashSet<Collider2D> _hitThisSwing = new HashSet<Collider2D>();

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _animator = GetComponent<Animator>();
        _hitbox = GetComponent<BoxCollider2D>();
        _hitbox.isTrigger = true;
        HideImmediate();
    }

    public void Play()
    {
        _hitThisSwing.Clear();
        _timer = 0f;
        if (spawnDelay > 0f)
        {
            _pendingStart = true;
            _playing = false;
            _sr.enabled = false;
            _hitbox.enabled = false;
        }
        else
        {
            StartEffectNow();
        }
    }

    private void StartEffectNow()
    {
        _pendingStart = false;
        _playing = true;
        _timer = 0f;
        _sr.enabled = true;
        _animator.enabled = true;
        _animator.Play(SlashPlayStateHash, 0, 0f);
    }

    private void Update()
    {
        if (_pendingStart)
        {
            _timer += Time.deltaTime;
            if (_timer >= spawnDelay)
                StartEffectNow();
            return;
        }

        if (!_playing) return;

        _timer += Time.deltaTime;
        bool hitboxActive = _timer >= hitboxActiveStart && _timer <= hitboxActiveEnd;
        if (_hitbox.enabled != hitboxActive)
            _hitbox.enabled = hitboxActive;

        if (_timer >= effectDuration)
            HideImmediate();
    }

    internal void HideImmediate()
    {
        _pendingStart = false;
        _playing = false;
        if (_sr != null) _sr.enabled = false;
        if (_hitbox != null) _hitbox.enabled = false;
        if (_animator != null) _animator.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_playing || !_hitbox.enabled) return;
        if (other.transform.root == transform.root) return;
        if (other.GetComponentInParent<NatraController>() != null) return;
        if ((targetLayers.value & (1 << other.gameObject.layer)) == 0) return;
        if (!_hitThisSwing.Add(other)) return;

        OnHitTarget?.Invoke(other, damage);
        other.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
    }
}
