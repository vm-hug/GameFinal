using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MainMenuSettings
{
    /// <summary>
    /// Controls the floating Character Select popup: 1 Player / 2 Players toggle,
    /// character cards with glowing gem indicators, Start and Back buttons.
    /// </summary>
    public class CharacterSelectPopupController : MonoBehaviour
    {
        [Header("Popup Root & Animation")]
        [SerializeField] private CanvasGroup overlayCanvasGroup;
        [SerializeField] private RectTransform panelTransform;
        [SerializeField] private float openDuration = 0.16f;

        [Header("Mode Buttons")]
        [SerializeField] private UnityEngine.UI.Button onePlayerButton;
        [SerializeField] private UnityEngine.UI.Button twoPlayersButton;

        [Header("Character Cards")]
        [SerializeField] private UnityEngine.UI.Button card1Button;
        [SerializeField] private UnityEngine.UI.Image card1Frame;
        [SerializeField] private UnityEngine.UI.Image card1Portrait;
        [SerializeField] private UnityEngine.UI.Image card1Gem;
        [SerializeField] private TMP_Text card1Header;

        [SerializeField] private UnityEngine.UI.Button card2Button;
        [SerializeField] private UnityEngine.UI.Image card2Frame;
        [SerializeField] private UnityEngine.UI.Image card2Portrait;
        [SerializeField] private UnityEngine.UI.Image card2Gem;
        [SerializeField] private TMP_Text card2Header;

        [Header("Action Buttons")]
        [SerializeField] private UnityEngine.UI.Button startButton;
        [SerializeField] private UnityEngine.UI.Button backButton;
        [SerializeField] private string gameplaySceneName = "ThienDinhScene";

        [Header("Visual States")]
        [SerializeField] private Color activeColor = Color.white;
        [SerializeField] private Color inactiveTabColor = new Color(0.68f, 0.74f, 0.80f, 0.88f);
        [SerializeField] private Color dimmedCardColor = new Color(0.55f, 0.60f, 0.68f, 0.78f);

        private bool m_Initialized;
        private int m_SelectedPlayerCount = CharacterSelectData.DefaultPlayerCount;
        private int m_SelectedSingleCharacter = CharacterSelectData.CharacterRedSpear;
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

            CharacterSelectData.EnsureLoaded();

            if (onePlayerButton != null)
            {
                onePlayerButton.onClick.AddListener(() => SetPlayerMode(1));
            }

            if (twoPlayersButton != null)
            {
                twoPlayersButton.onClick.AddListener(() => SetPlayerMode(2));
            }

            if (card1Button != null)
            {
                card1Button.onClick.AddListener(() => SelectCard(CharacterSelectData.CharacterRedSpear));
            }

            if (card2Button != null)
            {
                card2Button.onClick.AddListener(() => SelectCard(CharacterSelectData.CharacterBlueHammer));
            }

            if (startButton != null)
            {
                startButton.onClick.AddListener(OnStartClicked);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackClicked);
            }

            m_Initialized = true;
        }

        private void OnDisable()
        {
            if (m_OpenAnimCoroutine != null)
            {
                StopCoroutine(m_OpenAnimCoroutine);
                m_OpenAnimCoroutine = null;
            }
        }

        public void Open()
        {
            EnsureInitialized();
            CharacterSelectData.EnsureLoaded();

            m_SelectedPlayerCount = CharacterSelectData.PlayerCount;
            m_SelectedSingleCharacter = CharacterSelectData.SelectedP1Character;
            RefreshVisuals();

            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (m_OpenAnimCoroutine != null)
            {
                StopCoroutine(m_OpenAnimCoroutine);
            }

            m_OpenAnimCoroutine = StartCoroutine(PlayOpenAnimation());
        }

        public void Close()
        {
            if (m_OpenAnimCoroutine != null)
            {
                StopCoroutine(m_OpenAnimCoroutine);
                m_OpenAnimCoroutine = null;
            }

            gameObject.SetActive(false);
        }

        public void SetPlayerMode(int playerCount)
        {
            m_SelectedPlayerCount = playerCount == 1 ? 1 : 2;
            RefreshVisuals();
        }

        public void SelectCard(int characterIndex)
        {
            if (m_SelectedPlayerCount == 1)
            {
                m_SelectedSingleCharacter = characterIndex == CharacterSelectData.CharacterBlueHammer
                    ? CharacterSelectData.CharacterBlueHammer
                    : CharacterSelectData.CharacterRedSpear;
                RefreshVisuals();
            }
        }

        private void OnStartClicked()
        {
            CharacterSelectData.Save(m_SelectedPlayerCount, m_SelectedSingleCharacter);

            if (!string.IsNullOrWhiteSpace(gameplaySceneName) && Application.CanStreamedLevelBeLoaded(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName);
                return;
            }

            Close();
        }

        private void OnBackClicked()
        {
            Close();
        }

        private void RefreshVisuals()
        {
            bool isOnePlayer = m_SelectedPlayerCount == 1;

            ApplyTabVisual(onePlayerButton, isOnePlayer);
            ApplyTabVisual(twoPlayersButton, !isOnePlayer);

            if (isOnePlayer)
            {
                bool card1Selected = m_SelectedSingleCharacter == CharacterSelectData.CharacterRedSpear;
                ApplyCardVisual(card1Frame, card1Portrait, card1Gem, card1Header, card1Selected, card1Selected ? "PLAYER 1" : "SELECT");
                ApplyCardVisual(card2Frame, card2Portrait, card2Gem, card2Header, !card1Selected, !card1Selected ? "PLAYER 1" : "SELECT");
            }
            else
            {
                ApplyCardVisual(card1Frame, card1Portrait, card1Gem, card1Header, true, "PLAYER 1");
                ApplyCardVisual(card2Frame, card2Portrait, card2Gem, card2Header, true, "PLAYER 2");
            }
        }

        private void ApplyTabVisual(UnityEngine.UI.Button tabButton, bool isSelected)
        {
            if (tabButton == null)
            {
                return;
            }

            UnityEngine.UI.Image img = tabButton.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                img.color = isSelected ? activeColor : inactiveTabColor;
            }

            tabButton.transform.localScale = isSelected ? new Vector3(1.05f, 1.05f, 1f) : Vector3.one;
        }

        private void ApplyCardVisual(
            UnityEngine.UI.Image frame,
            UnityEngine.UI.Image portrait,
            UnityEngine.UI.Image gem,
            TMP_Text header,
            bool isActive,
            string headerText)
        {
            if (frame != null)
            {
                frame.color = isActive ? activeColor : dimmedCardColor;
            }

            if (portrait != null)
            {
                portrait.color = isActive ? activeColor : dimmedCardColor;
            }

            if (gem != null)
            {
                gem.enabled = isActive;
            }

            if (header != null)
            {
                header.text = headerText;
                header.color = isActive
                    ? new Color(0.89f, 0.95f, 1f, 1f)
                    : new Color(0.62f, 0.70f, 0.78f, 0.85f);
            }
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
