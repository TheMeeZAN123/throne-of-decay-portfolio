using UnityEngine;
using System;

/// <summary>
/// Generic stamina component usable by player or enemies.
/// Tracks drain, exhaustion, and delayed regeneration.
/// </summary>
public class Stamina : MonoBehaviour
{
    public float MaxStamina = 100f;
    public float RegenRate = 15f;
    public float RegenDelay = 60f;          // delay before regen after last action
    public float ExhaustedDuration = 2f;    // immobile time when reaching 0

    public float Current { get; private set; }
    public bool IsExhausted { get; private set; }

    private float _exhaustTimer = 0f;
    private float _lastActionTime = -999f;

    public event Action<float, float> StaminaChanged; // current, max
    public event Action Exhausted;
    public event Action RecoveredFromExhaustion;

    private void Awake()
    {
        Current = MaxStamina;
        _lastActionTime = Time.time;
        NotifyChanged();
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    public bool Use(float amount, bool markAction = true)
    {
        if (IsExhausted) return false;
        if (amount <= 0f) return true;

        if (markAction)
            _lastActionTime = Time.time;

        Current -= amount;
        if (Current <= 0f)
        {
            Current = 0f;
            TriggerExhaustion();
            NotifyChanged();
            return false;
        }

        NotifyChanged();
        return true;
    }

    public void RegisterAction()
    {
        _lastActionTime = Time.time;
    }

    public void AddStamina(float amount)
    {
        if (amount <= 0f) return;
        Current = Mathf.Min(MaxStamina, Current + amount);
        NotifyChanged();
    }

    private void Tick(float dt)
    {
        if (IsExhausted)
        {
            _exhaustTimer -= dt;
            if (_exhaustTimer <= 0f)
            {
                IsExhausted = false;
                RecoveredFromExhaustion?.Invoke();
                // allow regen immediately after exhaustion ends
                _lastActionTime = Time.time - RegenDelay;
            }
            return;
        }

        if (Time.time - _lastActionTime >= RegenDelay)
        {
            float before = Current;
            Current = Mathf.Min(MaxStamina, Current + RegenRate * dt);
            if (!Mathf.Approximately(before, Current))
                NotifyChanged();
        }
    }

    private void TriggerExhaustion()
    {
        if (IsExhausted) return;
        IsExhausted = true;
        _exhaustTimer = ExhaustedDuration;
        Exhausted?.Invoke();
    }

    private void NotifyChanged()
    {
        StaminaChanged?.Invoke(Current, MaxStamina);
    }
}
