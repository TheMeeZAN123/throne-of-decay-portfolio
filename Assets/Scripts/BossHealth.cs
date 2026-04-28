using System;
using UnityEngine;

/// <summary>
/// Boss health with phase events and optional invulnerability during reactions.
/// </summary>
public class BossHealth : MonoBehaviour, IDamageable
{
    public int MaxHealth = 500;
    public bool DestroyOnDeath = false;

    [Tooltip("Duration to stay invulnerable during scripted reactions (seconds).")]
    public float ReactionInvulnDuration = 2f;

    private int _currentHealth;
    private bool _isDead = false;
    private bool _invulnerable = false;
    private bool _halfTriggered = false;
    private bool _lowTriggered = false;

    public event Action<int, int> HealthChanged; // current, max
    public event Action HalfHealthReached;
    public event Action LowHealthReached;

    public int CurrentHealth => _currentHealth;
    public bool IsDead => _isDead;
    public bool IsInvulnerable => _invulnerable;

    private void Awake()
    {
        _currentHealth = MaxHealth;
        Notify();
    }

    public void SetInvulnerable(bool value)
    {
        _invulnerable = value;
    }

    public void TakeDamage(int amount)
    {
        if (_isDead) return;
        if (_invulnerable) return;
        if (amount <= 0) return;

        _currentHealth = Mathf.Max(0, _currentHealth - amount);
        Notify();

        if (!_halfTriggered && _currentHealth <= MaxHealth * 0.5f)
        {
            _halfTriggered = true;
            HalfHealthReached?.Invoke();
        }

        if (!_lowTriggered && _currentHealth <= Mathf.CeilToInt(MaxHealth * 0.1f))
        {
            _lowTriggered = true;
            LowHealthReached?.Invoke();
        }

        if (_currentHealth <= 0)
        {
            Die();
        }
    }

    public void Heal(int amount)
    {
        if (_isDead || amount <= 0) return;
        _currentHealth = Mathf.Min(MaxHealth, _currentHealth + amount);
        Notify();
    }

    public void TriggerReactionInvuln(float duration)
    {
        if (gameObject.activeInHierarchy)
            StartCoroutine(ReactionInvuln(duration));
    }

    private System.Collections.IEnumerator ReactionInvuln(float duration)
    {
        _invulnerable = true;
        yield return new WaitForSeconds(duration);
        _invulnerable = false;
    }

    private void Die()
    {
        _isDead = true;
        Debug.Log("Boss died");
        var animator = GetComponent<Animator>();
        if (animator != null)
            animator.SetTrigger("Die");

        if (DestroyOnDeath)
            Destroy(gameObject);
        else
            enabled = false;
    }

    private void Notify()
    {
        HealthChanged?.Invoke(_currentHealth, MaxHealth);
    }
}
