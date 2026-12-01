using System;
using UnityEngine;

// Only job: track the player's lives/HP.
public class PlayerHealth
{
    public int Health { get; private set; }
    public int MaxHealth { get; private set; }
    public bool IsDead => Health <= 0;
    public bool IsInvulnerable => invulnerableTimer > 0f;

    public float HitInvulnerability = 1f;

    public event Action<int> OnHealthChanged;

    private float invulnerableTimer;

    public PlayerHealth(int startHealth, int maxHealth)
    {
        MaxHealth = maxHealth;
        Health = Mathf.Min(startHealth, maxHealth);
    }

    public void Tick(float deltaTime)
    {
        if (invulnerableTimer > 0f) invulnerableTimer -= deltaTime;
    }

    public void AddLife(int amount = 1)
    {
        Health = Mathf.Min(Health + amount, MaxHealth);
        OnHealthChanged?.Invoke(Health);
    }

    public void TakeDamage(int amount = 1)
    {
        if (IsDead || IsInvulnerable) return;

        Health = Mathf.Max(Health - amount, 0);
        invulnerableTimer = HitInvulnerability;
        OnHealthChanged?.Invoke(Health);
    }

    public void Kill()
    {
        if (IsDead) return;

        Health = 0;
        OnHealthChanged?.Invoke(Health);
    }
}