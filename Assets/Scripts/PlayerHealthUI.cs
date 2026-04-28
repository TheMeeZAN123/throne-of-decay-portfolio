using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hooks a Slider to the player's health. Attach to the Canvas (or player) and wire up references in inspector.
/// </summary>
public class PlayerHealthUI : MonoBehaviour
{
    public PlayerHealth Player;
    public Slider HealthSlider;
    public bool Smooth = false;
    public float SmoothSpeed = 10f;

    private float _targetValue;
    private bool _initialized = false;

    private void Awake()
    {
        if (Player == null)
            Player = FindObjectOfType<PlayerHealth>();
        if (HealthSlider == null)
        {
            var go = GameObject.Find("PlayerHealthSlider");
            if (go != null) HealthSlider = go.GetComponent<Slider>();
            if (HealthSlider == null) HealthSlider = FindObjectOfType<Slider>();
        }
    }

    private void OnEnable()
    {
        if (Player != null)
            Player.HealthChanged += OnHealthChanged;

        // initialize immediately
        if (Player != null && HealthSlider != null)
        {
            HealthSlider.maxValue = Player.MaxHealth;
            HealthSlider.minValue = 0;
            HealthSlider.wholeNumbers = false;
            HealthSlider.value = Player.CurrentHealth;
            _targetValue = Player.CurrentHealth;
            _initialized = true;
        }
        else
        {
            _initialized = false;
        }
    }

    private void OnDisable()
    {
        if (Player != null)
            Player.HealthChanged -= OnHealthChanged;
    }

    private void Update()
    {
        if (!Smooth || HealthSlider == null) return;
        // smooth toward the latest target without overshoot
        float next = Mathf.Lerp(HealthSlider.value, _targetValue, Time.deltaTime * SmoothSpeed);
        HealthSlider.value = next;
    }

    private void OnHealthChanged(int current, int max)
    {
        if (HealthSlider == null) return;
        if (!_initialized)
        {
            HealthSlider.maxValue = max;
            HealthSlider.minValue = 0;
            HealthSlider.wholeNumbers = false;
            HealthSlider.value = current;
            _targetValue = current;
            _initialized = true;
            return;
        }

        if (Smooth)
        {
            _targetValue = current;
        }
        else
        {
            HealthSlider.value = current;
        }
    }
}
