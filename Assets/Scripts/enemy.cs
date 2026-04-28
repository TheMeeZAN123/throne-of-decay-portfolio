using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    public int maxHealth = 100;
    private int currentHealth;
    public float BlockStaminaCost = 10f;
    private EnemyAI _ai;
    private Stamina _stamina;
    public event Action<int, int> HealthChanged; // current, max

    public int CurrentHealth => currentHealth;

    void Start()
    {
        currentHealth = maxHealth;
        _ai = GetComponent<EnemyAI>();
        _stamina = GetComponent<Stamina>();
        Notify();
    }

    public void TakeDamage(int amount)
    {
        if (_ai != null && _ai.IsBlocking && _stamina != null)
        {
            if (_stamina.Use(BlockStaminaCost))
            {
                Debug.Log(gameObject.name + " blocked the attack (stamina used).");
                return;
            }
        }

        currentHealth -= amount;
        Debug.Log(gameObject.name + " took " + amount + " damage. Current HP: " + currentHealth);
        Notify();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        Debug.Log(gameObject.name + " died!");
        Destroy(gameObject); // or play death animation
    }

    private void Notify()
    {
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }
}
