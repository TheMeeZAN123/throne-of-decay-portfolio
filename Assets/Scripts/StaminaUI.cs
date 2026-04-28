using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hooks a Slider to a Stamina component. Attach to a Canvas and wire references.
/// </summary>
public class StaminaUI : MonoBehaviour
{
    public Stamina Target;
    public Slider StaminaSlider;

    private void Awake()
    {
        if (Target == null)
            Target = FindObjectOfType<Stamina>();
    }

    private void OnEnable()
    {
        if (Target != null)
            Target.StaminaChanged += OnStaminaChanged;

        if (Target != null && StaminaSlider != null)
            OnStaminaChanged(Target.Current, Target.MaxStamina);
    }

    private void OnDisable()
    {
        if (Target != null)
            Target.StaminaChanged -= OnStaminaChanged;
    }

    private void OnStaminaChanged(float current, float max)
    {
        if (StaminaSlider == null) return;
        StaminaSlider.maxValue = max;
        StaminaSlider.value = current;
    }
}
