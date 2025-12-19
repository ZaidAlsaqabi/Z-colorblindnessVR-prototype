using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class LobbyMusicToggle : MonoBehaviour
{
    [Header("Music Settings")]
    [Tooltip("The AudioSource that plays the lobby music")]
    public AudioSource musicSource;
    
    [Tooltip("The music clip to play (optional if already set on AudioSource)")]
    public AudioClip musicClip;
    
    [Tooltip("Auto-play music when scene starts?")]
    public bool autoPlayOnStart = true;
    
    [Tooltip("Loop the music?")]
    public bool loopMusic = true;
    
    [Header("Volume Settings")]
    [Range(0f, 1f)]
    [Tooltip("Target music volume when playing")]
    public float targetVolume = 0.5f;
    
    [Tooltip("Duration of fade in/out effects")]
    public float fadeDuration = 1f;
    
    [Header("UI Settings")]
    [Tooltip("Toggle UI element to control music on/off (optional)")]
    public Toggle musicToggle;
    
    [Tooltip("Button UI element to toggle music on/off (optional)")]
    public Button musicButton;
    
    [Tooltip("TextMeshPro text to display current music state (optional)")]
    public TMP_Text statusText;
    
    [Tooltip("Text for when music is on")]
    public string musicOnText = "Music: ON";
    
    [Tooltip("Text for when music is off")]
    public string musicOffText = "Music: OFF";
    
    [Header("PlayerPrefs")]
    [Tooltip("Key to save music preference")]
    public string musicPrefKey = "LobbyMusicEnabled";    private bool isMusicEnabled = true;
    private Coroutine fadeCoroutine;

    void Awake()
    {
        if (musicSource == null)
        {
            musicSource = GetComponent<AudioSource>();
            
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
            }
        }
        
        if (musicSource != null)
        {
            musicSource.loop = loopMusic;
            musicSource.playOnAwake = false;
            musicSource.volume = 0f;
            
            if (musicClip != null)
            {
                musicSource.clip = musicClip;
            }
        }
    }

    void Start()
    {
        isMusicEnabled = PlayerPrefs.GetInt(musicPrefKey, 1) == 1;
        
        if (musicToggle != null)
        {
            musicToggle.isOn = isMusicEnabled;
            musicToggle.onValueChanged.AddListener(OnToggleChanged);
        }
        
        if (musicButton != null)
        {
            musicButton.onClick.AddListener(OnButtonClicked);
        }
        
        UpdateStatusText();
        
        if (autoPlayOnStart && isMusicEnabled)
        {
            PlayMusic();
        }
    }

                void OnToggleChanged(bool isOn)
    {
        if (isOn)
        {
            EnableMusic();
        }
        else
        {
            DisableMusic();
        }
    }

                void OnButtonClicked()
    {
        ToggleMusic();
        
        if (musicToggle != null)
        {
            musicToggle.isOn = isMusicEnabled;
        }
    }

                public void EnableMusic()
    {
        if (musicSource == null)
        {

            return;
        }
        
        isMusicEnabled = true;
        PlayerPrefs.SetInt(musicPrefKey, 1);
        PlayerPrefs.Save();
        
        if (IsMusicPaused())
        {
            ResumeMusic();
        }
        else
        {
            PlayMusic();
        }
        
        UpdateStatusText();
    }

                public void DisableMusic()
    {
        if (musicSource == null)
        {

            return;
        }
        
        isMusicEnabled = false;
        PlayerPrefs.SetInt(musicPrefKey, 0);
        PlayerPrefs.Save();
        
        PauseMusic();
        UpdateStatusText();
    }

                public void PlayMusic()
    {
        if (musicSource == null || musicSource.clip == null)
        {

            return;
        }
        
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        
        if (!musicSource.isPlaying)
        {
            musicSource.Play();
        }
        
        fadeCoroutine = StartCoroutine(FadeVolume(targetVolume, fadeDuration));
    }

                public void PauseMusic()
    {
        if (musicSource == null)
            return;
        
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        
        fadeCoroutine = StartCoroutine(FadeOutAndPause());
    }

                public void ResumeMusic()
    {
        if (musicSource == null)
            return;
        
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        
        musicSource.UnPause();
        fadeCoroutine = StartCoroutine(FadeVolume(targetVolume, fadeDuration));
    }

                public void RestartMusic()
    {
        if (musicSource == null)
            return;
        
        musicSource.Stop();
        musicSource.time = 0f;
        PlayMusic();
    }

                public void ToggleMusic()
    {
        if (isMusicEnabled)
        {
            DisableMusic();
        }
        else
        {
            EnableMusic();
        }
        
        if (musicToggle != null)
        {
            musicToggle.isOn = isMusicEnabled;
        }
    }

                public bool IsMusicPlaying()
    {
        return musicSource != null && musicSource.isPlaying;
    }

                public bool IsMusicPaused()
    {
        return musicSource != null && !musicSource.isPlaying && musicSource.time > 0f;
    }

                public float GetMusicTime()
    {
        return musicSource != null ? musicSource.time : 0f;
    }

                public void SetVolume(float volume)
    {
        if (musicSource != null)
        {
            musicSource.volume = Mathf.Clamp01(volume);
        }
    }

                IEnumerator FadeVolume(float targetVol, float duration)
    {
        if (musicSource == null)
            yield break;
        
        float startVolume = musicSource.volume;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            musicSource.volume = Mathf.Lerp(startVolume, targetVol, t);
            yield return null;
        }
        
        musicSource.volume = targetVol;
    }

                IEnumerator FadeOutAndPause()
    {
        if (musicSource == null)
            yield break;
        
        float startVolume = musicSource.volume;
        float elapsed = 0f;
        
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeDuration;
            musicSource.volume = Mathf.Lerp(startVolume, 0f, t);
            yield return null;
        }
        
        musicSource.volume = 0f;
        musicSource.Pause();
    }

                void UpdateStatusText()
    {
        if (statusText != null)
        {
            statusText.text = isMusicEnabled ? musicOnText : musicOffText;
        }
    }

    void OnDestroy()
    {
        if (musicToggle != null)
        {
            musicToggle.onValueChanged.RemoveListener(OnToggleChanged);
        }
        
        if (musicButton != null)
        {
            musicButton.onClick.RemoveListener(OnButtonClicked);
        }
    }

    [ContextMenu("Play Music")]
    void PlayMusicContextMenu()
    {
        PlayMusic();
    }
    
    [ContextMenu("Pause Music")]
    void PauseMusicContextMenu()
    {
        PauseMusic();
    }
    
    [ContextMenu("Resume Music")]
    void ResumeMusicContextMenu()
    {
        ResumeMusic();
    }
    
    [ContextMenu("Restart Music")]
    void RestartMusicContextMenu()
    {
        RestartMusic();
    }
}

