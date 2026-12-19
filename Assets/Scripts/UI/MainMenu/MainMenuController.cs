using UnityEngine;
using UnityEngine.SceneManagement;

namespace MainMenuSettings
{
    /// <summary>
    /// Wires the Main Menu buttons (Play, Settings, Exit) and opens the floating Settings popup.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button characterSelectButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button exitButton;

        [Header("Popups")]
        [SerializeField] private SettingsPopupController settingsPopup;
        [SerializeField] private CharacterSelectPopupController characterSelectPopup;

        [Header("Play Action")]
        [SerializeField] private string gameplaySceneName = "ThienDinhScene";

        private void Awake()
        {
            SettingsData.EnsureLoaded();
            EnsureSceneReferences();

            if (characterSelectButton != null)
            {
                characterSelectButton.onClick.AddListener(OnCharacterSelectClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            if (playButton != null)
            {
                playButton.onClick.AddListener(OnPlayClicked);
            }

            if (exitButton != null)
            {
                exitButton.onClick.AddListener(OnExitClicked);
            }

            if (settingsPopup != null && settingsPopup.gameObject.activeSelf)
            {
                settingsPopup.Close();
            }

            if (characterSelectPopup != null && characterSelectPopup.gameObject.activeSelf)
            {
                characterSelectPopup.Close();
            }
        }

        private void EnsureSceneReferences()
        {
            if (GetComponent<UnityEngine.UI.GraphicRaycaster>() == null && GetComponent<Canvas>() != null)
            {
                gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }

            if (settingsPopup == null)
            {
                settingsPopup = GetComponentInChildren<SettingsPopupController>(true);
            }

            if (characterSelectPopup == null)
            {
                characterSelectPopup = GetComponentInChildren<CharacterSelectPopupController>(true);
            }

            if (characterSelectButton == null)
            {
                characterSelectButton = FindOrAttachButton("select");
            }

            if (settingsButton == null)
            {
                settingsButton = FindOrAttachButton("setting");
            }

            if (playButton == null)
            {
                playButton = FindOrAttachButton("play");
            }

            if (exitButton == null)
            {
                exitButton = FindOrAttachButton("exit");
            }
        }

        private UnityEngine.UI.Button FindOrAttachButton(string nameHint)
        {
            UnityEngine.UI.Image[] images = GetComponentsInChildren<UnityEngine.UI.Image>(true);
            foreach (UnityEngine.UI.Image img in images)
            {
                if (img == null)
                {
                    continue;
                }

                if (settingsPopup != null && img.transform.IsChildOf(settingsPopup.transform))
                {
                    continue;
                }

                if (characterSelectPopup != null && img.transform.IsChildOf(characterSelectPopup.transform))
                {
                    continue;
                }

                string lowerName = img.name.ToLowerInvariant();
                string spriteName = img.sprite != null ? img.sprite.name.ToLowerInvariant() : string.Empty;
                if (lowerName.Contains(nameHint) || spriteName.Contains(nameHint))
                {
                    img.raycastTarget = true;
                    UnityEngine.UI.Button btn = img.GetComponent<UnityEngine.UI.Button>();
                    if (btn == null)
                    {
                        btn = img.gameObject.AddComponent<UnityEngine.UI.Button>();
                        btn.targetGraphic = img;
                    }

                    return btn;
                }
            }

            return null;
        }

        public void OnSettingsClicked()
        {
            if (characterSelectPopup != null && characterSelectPopup.gameObject.activeSelf)
            {
                characterSelectPopup.Close();
            }

            if (settingsPopup != null)
            {
                settingsPopup.Open();
            }
        }

        public void OnCharacterSelectClicked()
        {
            if (settingsPopup != null && settingsPopup.gameObject.activeSelf)
            {
                settingsPopup.Close();
            }

            if (characterSelectPopup != null)
            {
                characterSelectPopup.Open();
            }
        }

        public void OnPlayClicked()
        {
            if (!string.IsNullOrWhiteSpace(gameplaySceneName) && Application.CanStreamedLevelBeLoaded(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName);
            }
        }

        public void OnExitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
