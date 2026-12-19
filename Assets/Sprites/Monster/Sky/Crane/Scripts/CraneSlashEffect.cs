using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(BoxCollider2D))]
public class CraneSlashEffect : MonoBehaviour
{
    private static readonly int SlashPlayStateHash = Animator.StringToHash("CraneSkillVFX_Play");

    [Header("Timing")]
    [Tooltip("Delay after Crane starts normal_attack so the slash VFX spawns right on the halberd thrust.")]
    [SerializeField] private float spawnDelay = 0.28f;
    [Tooltip("Total duration of the 16-frame crane_skill clip (16 frames @ 24 FPS = 0.667s).")]
    [SerializeField] private float effectDuration = 0.67f;
    [Tooltip("Start and end time (relative to VFX start) when the damage hitbox is active.")]
    [SerializeField] private float hitboxActiveStart = 0.12f;
    [SerializeField] private float hitboxActiveEnd = 0.48f;

    [Header("Damage")]
    [SerializeField] private float damage = 15f;
    [SerializeField] private LayerMask targetLayers = ~0;

    public float Damage => damage;
    public bool IsPlaying => _playing || _pendingStart;
    public event Action<GameObject, float> OnHitPlayer;

    private SpriteRenderer _sr;
    private Animator _animator;
    private BoxCollider2D _hitbox;

    private bool _pendingStart;
    private bool _playing;
    private float _timer;
    private readonly HashSet<GameObject> _hitThisSwing = new HashSet<GameObject>();
    private NatraController _cachedPlayer;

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
            if (_sr != null) _sr.enabled = false;
            if (_hitbox != null) _hitbox.enabled = false;
        }
        else
        {
            StartEffectNow();
        }
    }

    public void StopImmediate()
    {
        HideImmediate();
    }

    private void StartEffectNow()
    {
        _pendingStart = false;
        _playing = true;
        _timer = 0f;
        if (_sr != null) _sr.enabled = true;
        if (_animator != null)
        {
            _animator.enabled = true;
            _animator.Play(SlashPlayStateHash, 0, 0f);
        }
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
        if (_hitbox != null && _hitbox.enabled != hitboxActive)
            _hitbox.enabled = hitboxActive;

        if (hitboxActive)
            CheckPlayerBoundsFallback();

        if (_timer >= effectDuration)
            HideImmediate();
    }

    private void HideImmediate()
    {
        _pendingStart = false;
        _playing = false;
        if (_sr != null) _sr.enabled = false;
        if (_hitbox != null) _hitbox.enabled = false;
        if (_animator != null) _animator.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamageTarget(other.gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamageTarget(other.gameObject);
    }

    /// <summary>
    /// Inside circular ArenaWalkZones, NatraController disables its CapsuleCollider2D while kinematic.
    /// Checking hitbox bounds against the player's body bounds ensures crane_skill still deals damage reliably.
    /// </summary>
    private void CheckPlayerBoundsFallback()
    {
        if (_hitbox == null || !_hitbox.enabled) return;

        if (_cachedPlayer == null)
            _cachedPlayer = FindAnyObjectByType<NatraController>();
        if (_cachedPlayer == null) return;

        GameObject playerObj = _cachedPlayer.gameObject;
        if (_hitThisSwing.Contains(playerObj)) return;

        Bounds hitBounds = _hitbox.bounds;
        Bounds playerBounds;
        var playerSr = _cachedPlayer.GetComponent<SpriteRenderer>();
        if (playerSr != null)
        {
            playerBounds = playerSr.bounds;
            playerBounds.Expand(new Vector3(-playerBounds.size.x * 0.25f, -playerBounds.size.y * 0.1f, 0f));
        }
        else
        {
            playerBounds = new Bounds(_cachedPlayer.transform.position + new Vector3(0f, 0.5f, 0f), new Vector3(0.4f, 0.8f, 1f));
        }

        hitBounds.min = new Vector3(hitBounds.min.x, hitBounds.min.y, -1f);
        hitBounds.max = new Vector3(hitBounds.max.x, hitBounds.max.y, 1f);
        playerBounds.min = new Vector3(playerBounds.min.x, playerBounds.min.y, -1f);
        playerBounds.max = new Vector3(playerBounds.max.x, playerBounds.max.y, 1f);

        if (hitBounds.Intersects(playerBounds))
            TryDamageTarget(playerObj);
    }

    private void TryDamageTarget(GameObject target)
    {
        if (!_playing || _hitbox == null || !_hitbox.enabled) return;
        if (target == null || target.transform.root == transform.root) return;
        if ((targetLayers.value & (1 << target.layer)) == 0) return;

        NatraController player = target.GetComponentInParent<NatraController>();
        if (player == null) return;

        GameObject playerRoot = player.gameObject;
        if (!_hitThisSwing.Add(playerRoot)) return;

        OnHitPlayer?.Invoke(playerRoot, damage);
        playerRoot.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
    }
}
