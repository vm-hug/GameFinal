using UnityEngine;

namespace MainMenuSettings
{
    /// <summary>
    /// Plays looping background music and applies volume changes in real time.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicManager : MonoBehaviour
    {
        public static MusicManager Instance { get; private set; }

        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField] private bool persistAcrossScenes = true;

        private AudioSource m_AudioSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (persistAcrossScenes)
            {
                DontDestroyOnLoad(gameObject);
            }

            SettingsData.EnsureLoaded();

            m_AudioSource = GetComponent<AudioSource>();
            m_AudioSource.loop = true;
            m_AudioSource.playOnAwake = false;
            m_AudioSource.spatialBlend = 0f;
            m_AudioSource.volume = SettingsData.MusicVolume;

            if (backgroundMusic != null && m_AudioSource.clip == null)
            {
                m_AudioSource.clip = backgroundMusic;
            }

            if (m_AudioSource.clip != null && !m_AudioSource.isPlaying)
            {
                m_AudioSource.Play();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetVolume(float volume)
        {
            if (m_AudioSource == null)
            {
                m_AudioSource = GetComponent<AudioSource>();
            }

            if (m_AudioSource != null)
            {
                m_AudioSource.volume = Mathf.Clamp01(volume);
            }
        }

        public float GetVolume()
        {
            return m_AudioSource != null ? m_AudioSource.volume : SettingsData.MusicVolume;
        }
    }
}
