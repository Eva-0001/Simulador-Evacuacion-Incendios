using System;
using UnityEngine;

/// <summary>
/// Sistema de vida configurable del jugador para el simulacro de incendio FICCT.
/// Expone eventos y propiedades para HUD y sistemas de peligro posteriores.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    [Header("Configuracion de vida")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float initialHealth = 100f;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public float NormalizedHealth => maxHealth > 0f ? CurrentHealth / maxHealth : 0f;
    public bool IsDead => CurrentHealth <= 0f;

    public event Action<float, float> OnHealthChanged;
    public event Action OnDied;

    private bool hasDied;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;

        maxHealth = Mathf.Max(1f, maxHealth);
        CurrentHealth = Mathf.Clamp(initialHealth, 0f, maxHealth);
        hasDied = CurrentHealth <= 0f;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || IsDead) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0f && !hasDied)
        {
            hasDied = true;
            OnDied?.Invoke();
        }
    }

    public void Heal(float amount)
    {
        if (amount <= 0f || IsDead) return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void ResetHealth()
    {
        CurrentHealth = Mathf.Clamp(initialHealth, 0f, maxHealth);
        hasDied = CurrentHealth <= 0f;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }
}
