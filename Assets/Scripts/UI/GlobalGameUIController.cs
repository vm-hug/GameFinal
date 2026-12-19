using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Global reusable Pause & Game Over UI controller for all gameplay maps.
/// Attach to GlobalGameUI.prefab and drop onto any gameplay scene.
/// </summary>
public sealed class GlobalGameUIController : MonoBehaviour
{
    public static GlobalGameUIController Instance { get; private set; }

    [Header("Top-Right Pause Button")]
    [SerializeField] private Button pauseButton;

    [Header("Pause Panel")]
    [SerializeField] private GameObject pauseOverlay;
    [SerializeField] private RectTransform pausePanelTransform;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button exitToMenuButton;

    [Header("Game Over Panel")]
    [SerializeField] private GameObject gameOverOverlay;
    [SerializeField] private RectTransform gameOverPanelTransform;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button gameOverMainMenuButton;

    [Header("Scene Navigation")]
    [SerializeField] private string menuSceneName = "MenuGame";

    private bool _isPaused;
    private bool _isGameOver;

    public bool IsPaused => _isPaused;
    public bool IsGameOver => _isGameOver;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        EnsureEventSystem();

        if (pauseButton != null) pauseButton.onClick.AddListener(TogglePause);
        if (continueButton != null) continueButton.onClick.AddListener(ResumeGame);
        if (restartButton != null) restartButton.onClick.AddListener(RestartScene);
        if (exitToMenuButton != null) exitToMenuButton.onClick.AddListener(ReturnToMenu);
        if (retryButton != null) retryButton.onClick.AddListener(RestartScene);
        if (gameOverMainMenuButton != null) gameOverMainMenuButton.onClick.AddListener(ReturnToMenu);

        if (pauseOverlay != null) pauseOverlay.SetActive(false);
        if (gameOverOverlay != null) gameOverOverlay.SetActive(false);
    }

    private void OnEnable()
    {
        NatraController.OnAnyPlayerDied += HandlePlayerDied;
    }

    private void OnDisable()
    {
        NatraController.OnAnyPlayerDied -= HandlePlayerDied;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (_isGameOver) return;
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            TogglePause();
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<InputSystemUIInputModule>();
    }

    public void TogglePause()
    {
        if (_isGameOver) return;
        if (_isPaused) ResumeGame();
        else PauseGame();
    }

    public void PauseGame()
    {
        if (_isGameOver || _isPaused) return;
        _isPaused = true;
        Time.timeScale = 0f;
        if (pauseOverlay != null)
        {
            pauseOverlay.SetActive(true);
            pauseOverlay.transform.SetAsLastSibling();
            if (pausePanelTransform != null)
                StartCoroutine(PopIn(pausePanelTransform));
        }
    }

    public void ResumeGame()
    {
        if (!_isPaused) return;
        _isPaused = false;
        Time.timeScale = 1f;
        if (pauseOverlay != null) pauseOverlay.SetActive(false);
    }

    public void ShowGameOver()
    {
        if (_isGameOver) return;
        _isGameOver = true;
        _isPaused = false;
        if (pauseOverlay != null) pauseOverlay.SetActive(false);
        Time.timeScale = 0f;
        if (gameOverOverlay != null)
        {
            gameOverOverlay.SetActive(true);
            gameOverOverlay.transform.SetAsLastSibling();
            if (gameOverPanelTransform != null)
                StartCoroutine(PopIn(gameOverPanelTransform));
        }
    }

    public void RestartScene()
    {
        HealChargeHud.ResetCharges();
        Time.timeScale = 1f;
        _isPaused = false;
        _isGameOver = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMenu()
    {
        HealChargeHud.ResetCharges();
        Time.timeScale = 1f;
        _isPaused = false;
        _isGameOver = false;
        if (!string.IsNullOrWhiteSpace(menuSceneName) && Application.CanStreamedLevelBeLoaded(menuSceneName))
            SceneManager.LoadScene(menuSceneName);
    }

    private void HandlePlayerDied(NatraController deadPlayer)
    {
        if (_isGameOver) return;
        var allPlayers = FindObjectsByType<NatraController>();
        foreach (var p in allPlayers)
        {
            if (p != null && p.gameObject.activeInHierarchy && !p.IsDead)
                return;
        }
        ShowGameOver();
    }

    private IEnumerator PopIn(RectTransform panel)
    {
        float duration = 0.16f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float s = Mathf.Lerp(0.88f, 1f, 1f - Mathf.Pow(1f - t, 3f));
            panel.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        panel.localScale = Vector3.one;
    }
}
