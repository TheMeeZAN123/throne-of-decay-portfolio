using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// World-space health bar for enemies. Attach to a child Canvas above the enemy.
/// </summary>
public class EnemyHealthBar : MonoBehaviour
{
    public EnemyHealth Target;
    public Slider HealthSlider;
    public Transform LookAtCamera; // optional; defaults to main camera
    [Tooltip("Offset above the target's position for the bar to sit at.")]
    public Vector3 WorldOffset = new Vector3(0f, 2f, 0f);
    public bool HideWhenFull = false;
    public bool HideWhenTargetMissing = true;

    private CanvasGroup _group;
    private Canvas _canvas;
    private bool _loggedSliderWarning;
    private bool _loggedCanvasWarning;

    private void Awake()
    {
        if (Target == null)
            Target = GetComponentInParent<EnemyHealth>();
        _group = GetComponent<CanvasGroup>();
        _canvas = GetComponent<Canvas>();

        if (HealthSlider == null)
            HealthSlider = GetComponentInChildren<Slider>();
    }

    private void OnEnable()
    {
        if (Target != null)
            Target.HealthChanged += OnHealthChanged;

        if (Target != null && HealthSlider != null)
            OnHealthChanged(Target.CurrentHealth, Target.maxHealth);

        if (HealthSlider == null && !_loggedSliderWarning)
        {
            Debug.LogWarning($"{name}: EnemyHealthBar has no Slider assigned.", this);
            _loggedSliderWarning = true;
        }

        if (_canvas != null && _canvas.renderMode != RenderMode.WorldSpace && !_loggedCanvasWarning)
        {
            Debug.LogWarning($"{name}: EnemyHealthBar canvas is not World Space. Set to World Space to position over enemies.", this);
            _loggedCanvasWarning = true;
        }
    }

    private void OnDisable()
    {
        if (Target != null)
            Target.HealthChanged -= OnHealthChanged;
    }

    private void LateUpdate()
    {
        if (LookAtCamera == null && Camera.main != null)
            LookAtCamera = Camera.main.transform;

        // ensure world-space canvas uses the active camera for proper positioning
        if (_canvas != null && _canvas.renderMode == RenderMode.WorldSpace && _canvas.worldCamera == null && Camera.main != null)
            _canvas.worldCamera = Camera.main;

        // follow above the target
        if (Target != null)
            transform.position = Target.transform.position + WorldOffset;

        if (LookAtCamera != null)
            transform.rotation = Quaternion.LookRotation(transform.position - LookAtCamera.position);
    }

    private void OnHealthChanged(int current, int max)
    {
        if (HealthSlider == null) return;
        HealthSlider.maxValue = max;
        HealthSlider.minValue = 0;
        HealthSlider.value = current;

        if (_group != null)
            _group.alpha = 1f;

        if (HideWhenFull && current >= max && _group != null)
            _group.alpha = 0f;
        else if (HideWhenFull && current >= max)
            gameObject.SetActive(false);
    }

    private void Update()
    {
        // If target is gone, hide optionally
        if (Target == null)
        {
            if (HideWhenTargetMissing)
            {
                if (_group != null)
                    _group.alpha = 0f;
                else
                    gameObject.SetActive(false);
            }
            return;
        }
    }

    private void OnValidate()
    {
        if (HealthSlider != null)
        {
            HealthSlider.minValue = 0;
            HealthSlider.wholeNumbers = false;
        }
    }
}
