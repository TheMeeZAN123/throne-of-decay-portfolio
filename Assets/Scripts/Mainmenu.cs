using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handles main menu buttons and forwards option slider changes to GameSettings.
/// Wire this up to your Start/Options/Quit buttons and sliders in the main menu scene.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Scenes")]
    [Tooltip("Name of the gameplay scene to load when pressing Start.")]
    public string gameSceneName = "SampleScene";

    [Header("Panels")]
    [Tooltip("Root that holds the main menu buttons/title. Will be toggled when settings are shown.")]
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    [Tooltip("Optional background behind the main menu. Hide it when settings open if you want a clean modal.")]
    public GameObject mainMenuBackground;
    [Tooltip("Any extra settings UI objects that live outside settingsPanel but should toggle with it.")]
    public GameObject[] additionalSettingsObjects;
    [Tooltip("Optional canvas groups for clean fade/toggle without relying on SetActive only.")]
    public CanvasGroup mainMenuGroup;
    public CanvasGroup settingsGroup;

    [Header("Sliders")]
    public Slider musicVolumeSlider;
    public Slider mouseSensitivitySlider;

    [Header("Audio")]
    [Tooltip("Optional music source playing on the menu. Forwarded to GameSettings so volume slider affects it.")]
    public AudioSource menuMusicSource;

    private GameSettings _settings;
    private GamePauseManager _pause;

    private void Start()
    {
        _settings = GameSettings.EnsureExists();
        _pause = GamePauseManager.Instance;

        // If we have a menu music AudioSource, let GameSettings control its volume too.
        if (menuMusicSource != null)
            _settings.MusicSource = menuMusicSource;

        SyncSliders();
        ShowSettings(false);
    }

    public void PlayGame()
    {
        if (_pause != null && _pause.HasPausedGame)
        {
            _pause.ResumeFromMenu();
            return;
        }

        // Always ensure gameplay runs at normal time scale.
        Time.timeScale = 1f;

        if (string.IsNullOrWhiteSpace(gameSceneName))
        {
            Debug.LogWarning("PlayGame called but gameSceneName is empty. Set it in the inspector.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogWarning($"PlayGame: scene '{gameSceneName}' is not in Build Settings. Add it to File > Build Settings.");
            return;
        }

        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void ShowSettings(bool show)
    {
        if (settingsPanel != null) settingsPanel.SetActive(show);
        if (settingsGroup != null)
        {
            settingsGroup.alpha = show ? 1f : 0f;
            settingsGroup.interactable = show;
            settingsGroup.blocksRaycasts = show;
        }
        if (additionalSettingsObjects != null)
        {
            for (int i = 0; i < additionalSettingsObjects.Length; i++)
            {
                if (additionalSettingsObjects[i] != null)
                    additionalSettingsObjects[i].SetActive(show);
            }
        }
        if (mainMenuPanel != null) mainMenuPanel.SetActive(!show);
        if (mainMenuGroup != null)
        {
            mainMenuGroup.alpha = show ? 0f : 1f;
            mainMenuGroup.interactable = !show;
            mainMenuGroup.blocksRaycasts = !show;
        }
        if (mainMenuBackground != null) mainMenuBackground.SetActive(!show);
    }

    public void OnMusicVolumeChanged(float value)
    {
        if (_settings == null) _settings = GameSettings.EnsureExists();
        _settings.SetMusicVolume(value);
    }

    public void OnMouseSensitivityChanged(float value)
    {
        if (_settings == null) _settings = GameSettings.EnsureExists();
        _settings.SetMouseSensitivity(value);
    }

    private void SyncSliders()
    {
        if (_settings == null) return;

        if (musicVolumeSlider != null)
            musicVolumeSlider.value = _settings.MusicVolume;

        if (mouseSensitivitySlider != null)
            mouseSensitivitySlider.value = _settings.MouseSensitivity;
    }
}
