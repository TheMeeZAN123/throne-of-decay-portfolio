using UnityEngine;
using UnityEngine.SceneManagement;
using System;

/// <summary>
/// Handles pausing to the main menu scene and resuming back into the gameplay scene without losing state.
/// Uses additive load for the menu so the gameplay scene stays loaded and frozen.
/// </summary>
public class GamePauseManager : MonoBehaviour
{
    public static GamePauseManager Instance { get; private set; }
    public event Action<bool> PauseStateChanged;

    [Tooltip("Name of the main menu scene in Build Settings.")]
    public string MainMenuSceneName = "MainMenu";

    public bool IsPaused { get; private set; }
    public bool HasPausedGame => IsPaused && !string.IsNullOrEmpty(_pausedSceneName);

    private string _pausedSceneName;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void PauseToMenu()
    {
        if (IsPaused) return;

        Scene active = SceneManager.GetActiveScene();
        if (active.name == MainMenuSceneName)
            return;

        _pausedSceneName = active.name;
        IsPaused = true;
        Time.timeScale = 0f;

        // Load menu additively if not already present.
        Scene menuScene = SceneManager.GetSceneByName(MainMenuSceneName);
        if (!menuScene.IsValid() || !menuScene.isLoaded)
        {
            SceneManager.LoadSceneAsync(MainMenuSceneName, LoadSceneMode.Additive).completed += _ =>
            {
                Scene loaded = SceneManager.GetSceneByName(MainMenuSceneName);
                if (loaded.IsValid() && loaded.isLoaded)
                    SceneManager.SetActiveScene(loaded);
            };
        }
        else
        {
            SceneManager.SetActiveScene(menuScene);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PauseStateChanged?.Invoke(true);
    }

    public void ResumeFromMenu()
    {
        if (!IsPaused) return;

        // Restore active scene to the paused gameplay scene.
        Scene gameplay = SceneManager.GetSceneByName(_pausedSceneName);
        if (gameplay.IsValid() && gameplay.isLoaded)
            SceneManager.SetActiveScene(gameplay);

        // Unload the additive menu scene if it is loaded.
        Scene menuScene = SceneManager.GetSceneByName(MainMenuSceneName);
        if (menuScene.IsValid() && menuScene.isLoaded && menuScene != gameplay)
            SceneManager.UnloadSceneAsync(MainMenuSceneName);

        Time.timeScale = 1f;
        IsPaused = false;
        _pausedSceneName = null;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        PauseStateChanged?.Invoke(false);
    }

    public void ForceUnpauseIfStuck()
    {
        IsPaused = false;
        _pausedSceneName = null;
        Time.timeScale = 1f;
        PauseStateChanged?.Invoke(false);
    }
}
