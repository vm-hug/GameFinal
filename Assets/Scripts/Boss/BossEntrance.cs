using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class BossEntrance : MonoBehaviour
{
    [SerializeField] private string bossScene;
    [SerializeField] private MonoBehaviour[] guards = System.Array.Empty<MonoBehaviour>();
    [SerializeField] private bool requireFreshEntry;
    [SerializeField, Min(0f)] private float fadeDuration = 0.5f;

    private bool loading;
    private NatraController playerAtOpening;
    private BoxCollider2D openingGate;
    private CapsuleCollider2D trackedPlayerBody;

    public bool IsUnlocked
    {
        get
        {
            foreach (var guard in guards)
                if (guard != null && guard is IHealthSource health && health.CurrentHealth > 0f)
                    return false;
            return true;
        }
    }

    private void Start()
    {
        if (!requireFreshEntry) return;

        var player = FindAnyObjectByType<NatraController>();
        if (player == null || !player.TryGetComponent<CapsuleCollider2D>(out var body)) return;
        openingGate = GetComponent<BoxCollider2D>();
        trackedPlayerBody = body;
        Physics2D.SyncTransforms();
        if (openingGate.Distance(body).isOverlapped)
            playerAtOpening = player;
    }

    private void OnTriggerEnter2D(Collider2D other) => TryEnter(other);
    private void OnTriggerStay2D(Collider2D other) => TryEnter(other);

    private void FixedUpdate()
    {
        if (loading || trackedPlayerBody == null || !trackedPlayerBody.enabled) return;

        // The portal can open while a kinematic player is already standing inside its trigger.
        if (!openingGate.Distance(trackedPlayerBody).isOverlapped)
        {
            playerAtOpening = null;
            return;
        }

        TryEnter(trackedPlayerBody);
    }

    private void TryEnter(Collider2D other)
    {
        if (loading || !other.TryGetComponent<NatraController>(out var player) ||
            player.IsChangingScene || player == playerAtOpening || !IsUnlocked ||
            !Application.CanStreamedLevelBeLoaded(bossScene)) return;

        loading = true;
        StartCoroutine(Travel(player));
    }

    private IEnumerator Travel(NatraController player)
    {
        string destination = bossScene;
        float fade = fadeDuration;
        player.BeginGateTransition();
        yield return player.FadeForGate(0f, fade);

        if (SceneManager.LoadSceneAsync(destination) == null)
        {
            player.ArriveFromGate(fade);
            loading = false;
            yield break;
        }

        var hud = System.Array.Find(FindObjectsByType<ComboChargeHud>(), candidate => candidate.Player == player);
        GameObject hudCanvas = hud != null ? hud.CarryToNextScene() : null;
        player.transform.SetParent(null, true);
        DontDestroyOnLoad(player.gameObject);
        SceneManager.sceneLoaded += FinishEntry;

        void FinishEntry(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != destination) return;
            SceneManager.sceneLoaded -= FinishEntry;

            SceneManager.MoveGameObjectToScene(player.gameObject, scene);
            var spawn = FindAnyObjectByType<PlayerArrivalPoint>();
            if (spawn != null)
                spawn.Place(player);
            else
                player.EnterBossArena();

            if (hudCanvas != null)
            {
                var destinationHud = System.Array.Find(FindObjectsByType<ComboChargeHud>(),
                    candidate => candidate != hud && candidate.gameObject.scene == scene);
                if (destinationHud != null)
                {
                    destinationHud.gameObject.SetActive(false);
                    Destroy(destinationHud.gameObject);
                }

                SceneManager.MoveGameObjectToScene(hudCanvas, scene);
            }

            player.ArriveFromGate(fade);
        }
    }
}
