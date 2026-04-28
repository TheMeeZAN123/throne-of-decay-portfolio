using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// When all tracked enemies are gone/dead, load the boss scene.
/// Attach to an empty GameObject in the gameplay scene. Populate the list or let it auto-find.
/// </summary>
public class EnemiesToBossLoader : MonoBehaviour
{
    [Tooltip("Name of the boss scene to load (must be in Build Settings).")]
    public string BossSceneName = "BossScene";

    [Tooltip("Enemies to watch. If empty, will auto-find all EnemyHealth on Start.")]
    public List<EnemyHealth> Enemies = new List<EnemyHealth>();

    [Tooltip("How often (seconds) to check for remaining enemies.")]
    public float CheckInterval = 0.5f;

    private float _timer;
    private bool _triggered;

    private void Start()
    {
        if (Enemies == null || Enemies.Count == 0)
        {
            Enemies = new List<EnemyHealth>(FindObjectsOfType<EnemyHealth>());
        }
    }

    private void Update()
    {
        if (_triggered) return;

        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = CheckInterval;

        // prune null/Destroyed entries
        Enemies.RemoveAll(e => e == null);

        if (Enemies.Count == 0)
        {
            _triggered = true;
            Time.timeScale = 1f; // ensure not paused when switching
            SceneManager.LoadScene(BossSceneName);
        }
    }
}
