using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Holds player-facing settings (music volume + mouse sensitivity) and keeps them alive across scenes.
/// Attach once in the main menu scene; it will persist automatically.
/// </summary>
public class GameSettings : MonoBehaviour
{
    public static GameSettings Instance { get; private set; }

    public const string VolumeKey = "settings.musicVolume";
    public const string SensitivityKey = "settings.mouseSensitivity";

    [Header("Defaults")]
    [Range(0f, 1f)]
    public float MusicVolume = 0.8f;

    [Range(0.1f, 5f)]
    public float MouseSensitivity = 1.0f;

    [Header("Optional hooks")]
    [Tooltip("Optional global music AudioSource. If left empty, falls back to AudioListener.volume only.")]
    public AudioSource MusicSource;
    [Tooltip("Try to find any AudioSource if none is assigned.")]
    public bool AutoFindMusicSource = true;
    [Tooltip("Tag used to find music sources to control. Leave empty to ignore tagging.")]
    public string MusicTag = "Music";
    [Tooltip("If true, apply volume to all AudioSources with MusicTag.")]
    public bool ControlAllTaggedSources = true;
    [Tooltip("Auto-play music sources if they are not already playing.")]
    public bool AutoPlayMusic = true;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadFromPrefs();
        RefreshMusicSources();
        AttachMusicSourceIfMissing();
        ApplyVolume();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // After a new scene loads, re-attach to any player/music objects that exist there.
        RefreshMusicSources();
        AttachMusicSourceIfMissing();
        ApplyVolume();
        ApplySensitivityToPlayer();
    }

    public static GameSettings EnsureExists()
    {
        if (Instance != null) return Instance;

        // Try to find an existing instance in the scene first.
        GameSettings existing = FindObjectOfType<GameSettings>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }

        // Fallback: create a lightweight settings container at runtime.
        GameObject go = new GameObject("GameSettings");
        Instance = go.AddComponent<GameSettings>();
        return Instance;
    }

    public void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VolumeKey, MusicVolume);
        PlayerPrefs.Save();
        ApplyVolume();
    }

    public void SetMouseSensitivity(float value)
    {
        MouseSensitivity = Mathf.Max(0.1f, value);
        PlayerPrefs.SetFloat(SensitivityKey, MouseSensitivity);
        PlayerPrefs.Save();
        ApplySensitivityToPlayer();
    }

    public void ApplyVolume()
    {
        AudioListener.volume = MusicVolume;
        if (MusicSource == null)
            AttachMusicSourceIfMissing();

        if (MusicSource != null)
        {
            MusicSource.volume = MusicVolume;
            if (AutoPlayMusic && !MusicSource.isPlaying && MusicSource.clip != null)
                MusicSource.Play();
        }

        if (ControlAllTaggedSources && _taggedSources != null)
        {
            for (int i = 0; i < _taggedSources.Count; i++)
            {
                if (_taggedSources[i] != null)
                {
                    _taggedSources[i].volume = MusicVolume;
                    if (AutoPlayMusic && !_taggedSources[i].isPlaying && _taggedSources[i].clip != null)
                        _taggedSources[i].Play();
                }
            }
        }
    }

    public void ApplySensitivityToPlayer()
    {
        ThirdPersonController controller = FindObjectOfType<ThirdPersonController>();
        if (controller != null)
            controller.MouseSensitivity = MouseSensitivity;
    }

    private void LoadFromPrefs()
    {
        if (PlayerPrefs.HasKey(VolumeKey))
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, MusicVolume));

        if (PlayerPrefs.HasKey(SensitivityKey))
            MouseSensitivity = Mathf.Max(0.1f, PlayerPrefs.GetFloat(SensitivityKey, MouseSensitivity));
    }

    private void AttachMusicSourceIfMissing()
    {
        if (MusicSource != null || !AutoFindMusicSource) return;
        MusicSource = FindObjectOfType<AudioSource>();
    }

    private List<AudioSource> _taggedSources = new List<AudioSource>();

    private void RefreshMusicSources()
    {
        _taggedSources.Clear();

        if (ControlAllTaggedSources && !string.IsNullOrEmpty(MusicTag))
        {
            try
            {
                var tagged = GameObject.FindGameObjectsWithTag(MusicTag);
                for (int i = 0; i < tagged.Length; i++)
                {
                    var src = tagged[i].GetComponent<AudioSource>();
                    if (src != null)
                        _taggedSources.Add(src);
                }
            }
            catch (UnityException)
            {
                // Tag not defined; ignore.
            }
        }

        // Prefer a tagged source as the primary MusicSource if none set.
        if (MusicSource == null && _taggedSources.Count > 0)
            MusicSource = _taggedSources[0];
    }
}
