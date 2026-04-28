using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD bar for the boss (Elden Ring style). Attach to your HUD canvas.
/// </summary>
public class BossHealthUI : MonoBehaviour
{
    public BossHealth Boss;
    public Slider HealthSlider;
    public GameObject Container; // optional root to show/hide
    public bool Smooth = true;
    public float SmoothSpeed = 10f;
    private float _target;

    private void Awake()
    {
        if (Boss == null)
            Boss = FindObjectOfType<BossHealth>();
        if (HealthSlider == null)
        {
            var go = GameObject.Find("BossHealthSlider");
            if (go != null) HealthSlider = go.GetComponent<Slider>();
            if (HealthSlider == null) HealthSlider = FindObjectOfType<Slider>();
        }
    }

    private void OnEnable()
    {
        if (Boss != null)
            Boss.HealthChanged += OnHealthChanged;

        if (Boss != null && HealthSlider != null)
            OnHealthChanged(Boss.CurrentHealth, Boss.MaxHealth);

        SetVisible(Boss != null);
    }

    private void OnDisable()
    {
        if (Boss != null)
            Boss.HealthChanged -= OnHealthChanged;
    }

    private void Update()
    {
        if (Smooth && HealthSlider != null)
        {
            HealthSlider.value = Mathf.Lerp(HealthSlider.value, _target, Time.deltaTime * SmoothSpeed);
        }
    }

    private void OnHealthChanged(int current, int max)
    {
        if (HealthSlider == null) return;
        HealthSlider.maxValue = max;
        HealthSlider.minValue = 0;
        HealthSlider.wholeNumbers = false;
        if (Smooth)
        {
            _target = current;
        }
        else
        {
            HealthSlider.value = current;
        }
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        if (Container != null)
            Container.SetActive(visible);
        else if (HealthSlider != null)
            HealthSlider.gameObject.SetActive(visible);
    }
}
