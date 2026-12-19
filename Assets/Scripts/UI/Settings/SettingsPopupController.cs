using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace MainMenuSettings
{
    /// <summary>
    /// Controls the floating Settings popup: live music volume slider, key rebinding for
    /// Player 1 & Player 2 Jump/Attack (Move is fixed), and Apply / Back actions.
    /// </summary>
    public class SettingsPopupController : MonoBehaviour
    {
        private enum RebindTarget
        {
            None,
            P1Jump,
            P1Attack,
            P2Jump,
            P2Attack
        }

        [Header("Popup Root & Animation")]
        [SerializeField] private CanvasGroup overlayCanvasGroup;
        [SerializeField] private RectTransform panelTransform;
        [SerializeField] private float openDuration = 0.16f;

        [Header("Audio")]
        [SerializeField] private UnityEngine.UI.Slider musicSlider;
        [SerializeField] private AudioSource fallbackAudioSource;

        [Header("Player 1 Rebind Controls (Move is fixed)")]
        [SerializeField] private UnityEngine.UI.Button p1JumpButton;
        [SerializeField] private TMP_Text p1JumpLabel;
        [SerializeField] private UnityEngine.UI.Button p1AttackButton;
        [SerializeField] private TMP_Text p1AttackLabel;

        [Header("Player 2 Rebind Controls (Move is fixed)")]
        [SerializeField] private UnityEngine.UI.Button p2JumpButton;
        [SerializeField] private TMP_Text p2JumpLabel;
        [SerializeField] private UnityEngine.UI.Button p2AttackButton;
        [SerializeField] private TMP_Text p2AttackLabel;

        [Header("Action Buttons")]
        [SerializeField] private UnityEngine.UI.Button applyButton;
        [SerializeField] private UnityEngine.UI.Button backButton;

        [Header("Visual Feedback")]
        [SerializeField] private Color normalKeyTextColor = new Color(0.90f, 0.96f, 1f, 1f);
        [SerializeField] private Color listeningKeyTextColor = new Color(0.45f, 0.93f, 1f, 1f);
        [SerializeField] private string listeningPromptText = "PRESS KEY";

        private bool m_Initialized;
        private float m_PendingVolume;
        private Key m_PendingP1Jump;
        private Key m_PendingP1Attack;
        private Key m_PendingP2Jump;
        private Key m_PendingP2Attack;

        private RebindTarget m_ListeningTarget = RebindTarget.None;
        private bool m_SkipInputFrame;
        private Coroutine m_OpenAnimCoroutine;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (m_Initialized)
            {
                return;
            }

            SettingsData.EnsureLoaded();

            if (musicSlider != null)
            {
                musicSlider.minValue = 0f;
                musicSlider.maxValue = 1f;
                musicSlider.wholeNumbers = false;
                musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
            }

            if (p1JumpButton != null)
            {
                p1JumpButton.onClick.AddListener(() => StartListening(RebindTarget.P1Jump));
            }

            if (p1AttackButton != null)
            {
                p1AttackButton.onClick.AddListener(() => StartListening(RebindTarget.P1Attack));
            }

            if (p2JumpButton != null)
            {
                p2JumpButton.onClick.AddListener(() => StartListening(RebindTarget.P2Jump));
            }

            if (p2AttackButton != null)
            {
                p2AttackButton.onClick.AddListener(() => StartListening(RebindTarget.P2Attack));
            }

            if (applyButton != null)
            {
                applyButton.onClick.AddListener(OnApplyClicked);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackClicked);
            }

            m_Initialized = true;
        }

        private void OnDisable()
        {
            m_ListeningTarget = RebindTarget.None;
            if (m_OpenAnimCoroutine != null)
            {
                StopCoroutine(m_OpenAnimCoroutine);
                m_OpenAnimCoroutine = null;
            }
        }

        private void Update()
        {
            if (m_ListeningTarget == RebindTarget.None)
            {
                return;
            }

            if (m_SkipInputFrame)
            {
                m_SkipInputFrame = false;
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CancelListening();
                return;
            }

            foreach (KeyControl keyControl in keyboard.allKeys)
            {
                if (keyControl == null || !keyControl.wasPressedThisFrame)
                {
                    continue;
                }

                Key pressedKey = keyControl.keyCode;
                if (pressedKey == Key.None || pressedKey == Key.Escape)
                {
                    continue;
                }

                AssignPendingKey(m_ListeningTarget, pressedKey);
                m_ListeningTarget = RebindTarget.None;
                RefreshKeyLabels();
                break;
            }
        }

        /// <summary>
        /// Opens the Settings popup with the latest saved settings.
        /// </summary>
        public void Open()
        {
            EnsureInitialized();
            SettingsData.EnsureLoaded();

            m_ListeningTarget = RebindTarget.None;
            m_PendingVolume = SettingsData.MusicVolume;
            m_PendingP1Jump = SettingsData.P1JumpKey;
            m_PendingP1Attack = SettingsData.P1AttackKey;
            m_PendingP2Jump = SettingsData.P2JumpKey;
            m_PendingP2Attack = SettingsData.P2AttackKey;

            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(m_PendingVolume);
            }

            ApplyAudioVolume(m_PendingVolume);
            RefreshKeyLabels();

            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (m_OpenAnimCoroutine != null)
            {
                StopCoroutine(m_OpenAnimCoroutine);
            }

            m_OpenAnimCoroutine = StartCoroutine(PlayOpenAnimation());
        }

        /// <summary>
        /// Closes the Settings popup without saving pending changes.
        /// </summary>
        public void Close()
        {
            m_ListeningTarget = RebindTarget.None;
            if (m_OpenAnimCoroutine != null)
            {
                StopCoroutine(m_OpenAnimCoroutine);
                m_OpenAnimCoroutine = null;
            }

            gameObject.SetActive(false);
        }

        private void OnMusicSliderChanged(float value)
        {
            m_PendingVolume = Mathf.Clamp01(value);
            ApplyAudioVolume(m_PendingVolume);
        }

        private void StartListening(RebindTarget target)
        {
            m_ListeningTarget = target;
            m_SkipInputFrame = true;

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            RefreshKeyLabels();
        }

        private void CancelListening()
        {
            m_ListeningTarget = RebindTarget.None;
            RefreshKeyLabels();
        }

        private void AssignPendingKey(RebindTarget target, Key key)
        {
            switch (target)
            {
                case RebindTarget.P1Jump:
                    m_PendingP1Jump = key;
                    break;
                case RebindTarget.P1Attack:
                    m_PendingP1Attack = key;
                    break;
                case RebindTarget.P2Jump:
                    m_PendingP2Jump = key;
                    break;
                case RebindTarget.P2Attack:
                    m_PendingP2Attack = key;
                    break;
            }
        }

        private void OnApplyClicked()
        {
            m_ListeningTarget = RebindTarget.None;
            SettingsData.Save(
                m_PendingVolume,
                m_PendingP1Jump,
                m_PendingP1Attack,
                m_PendingP2Jump,
                m_PendingP2Attack);

            ApplyAudioVolume(SettingsData.MusicVolume);
            Close();
        }

        private void OnBackClicked()
        {
            m_ListeningTarget = RebindTarget.None;
            ApplyAudioVolume(SettingsData.MusicVolume);
            Close();
        }

        private void ApplyAudioVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);

            if (MusicManager.Instance != null)
            {
                MusicManager.Instance.SetVolume(clamped);
                return;
            }

            if (fallbackAudioSource != null)
            {
                fallbackAudioSource.volume = clamped;
                return;
            }

            AudioListener.volume = clamped;
        }

        private void RefreshKeyLabels()
        {
            SetKeyLabel(p1JumpLabel, m_PendingP1Jump, m_ListeningTarget == RebindTarget.P1Jump);
            SetKeyLabel(p1AttackLabel, m_PendingP1Attack, m_ListeningTarget == RebindTarget.P1Attack);
            SetKeyLabel(p2JumpLabel, m_PendingP2Jump, m_ListeningTarget == RebindTarget.P2Jump);
            SetKeyLabel(p2AttackLabel, m_PendingP2Attack, m_ListeningTarget == RebindTarget.P2Attack);
        }

        private void SetKeyLabel(TMP_Text label, Key key, bool isListening)
        {
            if (label == null)
            {
                return;
            }

            label.text = isListening ? listeningPromptText : SettingsData.GetKeyDisplayName(key);
            label.color = isListening ? listeningKeyTextColor : normalKeyTextColor;
        }

        private IEnumerator PlayOpenAnimation()
        {
            if (overlayCanvasGroup == null && panelTransform == null)
            {
                yield break;
            }

            float duration = Mathf.Max(0.01f, openDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                if (overlayCanvasGroup != null)
                {
                    overlayCanvasGroup.alpha = eased;
                }

                if (panelTransform != null)
                {
                    float scale = Mathf.Lerp(0.92f, 1f, eased);
                    panelTransform.localScale = new Vector3(scale, scale, 1f);
                }

                yield return null;
            }

            if (overlayCanvasGroup != null)
            {
                overlayCanvasGroup.alpha = 1f;
            }

            if (panelTransform != null)
            {
                panelTransform.localScale = Vector3.one;
            }

            m_OpenAnimCoroutine = null;
        }
    }
}
