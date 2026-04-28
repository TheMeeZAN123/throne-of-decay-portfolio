using UnityEngine;

/// <summary>
/// Routes Escape through the pause manager so gameplay can be paused and resumed without reloading the scene.
/// </summary>
public class PauseOnEscape : MonoBehaviour
{
    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        GamePauseManager pauseManager = GamePauseManager.Instance;
        if (pauseManager == null)
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        if (pauseManager.IsPaused)
            pauseManager.ResumeFromMenu();
        else
            pauseManager.PauseToMenu();
    }
}
