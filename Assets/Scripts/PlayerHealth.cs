using System;
using UnityEngine;

/// <summary>
/// Basic player health that can be damaged by EnemyAI via IDamageable.
/// Supports optional damage reduction while blocking and ignore damage while dodging.
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    public int MaxHealth = 100;
    public bool DestroyOnDeath = false;
    public int HealCharges = 3;
    public int HealAmount = 30;
    public ParticleSystem HealFX;
    public string DieTriggerName = "Die";
    [Tooltip("Name of the main menu scene to load on death. Leave empty to stay in-scene.")]
    public string MainMenuSceneName = "MainMenu";

    [Header("Damage Modifiers")]
    public float BlockStaminaCost = 10f;
    public bool InvulnerableWhileDodging = true;

    private int _currentHealth;
    private bool _isDead = false;
    private PlayerCombat _combat;
    private Stamina _stamina;
    public event Action<int, int> HealthChanged; // current, max
    public event Action<int> HealsChanged; // remaining heals

    public int CurrentHealth => _currentHealth;
    public bool IsDead => _isDead;

    private void Awake()
    {
        _currentHealth = MaxHealth;
        _combat = GetComponent<PlayerCombat>();
        _stamina = GetComponent<Stamina>();
        NotifyHealthChanged();
        NotifyHealsChanged();
    }

    public void TakeDamage(int amount)
    {
        if (_isDead) return;
        if (amount <= 0) return;

        // If stamina exists and is empty, instant death on hit
        if (_stamina != null && _stamina.Current <= 0f)
        {
            _currentHealth = 0;
            NotifyHealthChanged();
            Die();
            return;
        }

        // Optional dodge/block mitigation
        if (_combat != null)
        {
            if (InvulnerableWhileDodging && _combat.IsDodging())
                return;

            if (_combat.IsBlocking() && _stamina != null)
            {
                if (_stamina.Use(BlockStaminaCost))
                {
                    Debug.Log($"Blocked attack using stamina. Remaining stamina: {_stamina.Current}");
                    return; // fully blocked
                }
            }
        }

        _currentHealth = Mathf.Max(0, _currentHealth - amount);
        Debug.Log($"Player took {amount} damage. HP: {_currentHealth}/{MaxHealth}");
        NotifyHealthChanged();

        if (_currentHealth <= 0)
        {
            Die();
        }
    }

    public void Heal(int amount)
    {
        if (_isDead || amount <= 0) return;
        _currentHealth = Mathf.Min(MaxHealth, _currentHealth + amount);
        NotifyHealthChanged();
    }

    public bool TryHeal()
    {
        if (_isDead) return false;
        if (HealCharges <= 0) return false;

        Heal(HealAmount);
        HealCharges = Mathf.Max(0, HealCharges - 1);
        NotifyHealsChanged();
        SpawnHealFX();
        return true;
    }

    private void Die()
    {
        _isDead = true;
        Debug.Log("Player died");

        var animator = GetComponent<Animator>();
        if (animator != null && !string.IsNullOrEmpty(DieTriggerName) && AnimatorHasParameter(animator, DieTriggerName))
            animator.SetTrigger(DieTriggerName);

        if (DestroyOnDeath)
            Destroy(gameObject);
        else
            enabled = false;

        if (!string.IsNullOrWhiteSpace(MainMenuSceneName))
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(MainMenuSceneName);
        }
    }

    private void NotifyHealthChanged()
    {
        HealthChanged?.Invoke(_currentHealth, MaxHealth);
    }

    private void NotifyHealsChanged()
    {
        HealsChanged?.Invoke(HealCharges);
    }

    private void SpawnHealFX()
    {
        if (HealFX == null) return;
        ParticleSystem instance = Instantiate(HealFX, transform.position, Quaternion.identity);
        instance.Play();
        Destroy(instance.gameObject, instance.main.duration + instance.main.startLifetime.constantMax);
    }

    private bool AnimatorHasParameter(Animator anim, string param)
    {
        foreach (var p in anim.parameters)
        {
            if (p.name == param) return true;
        }
        return false;
    }
}
