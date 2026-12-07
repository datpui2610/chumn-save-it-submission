using UnityEngine;

public class PlanetHealth : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 100;

    [SerializeField]
    private int currentHealth;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    private bool isDead = false;

    private float invulnerableUntil = -1f;

    public bool IsDead => isDead;

    public bool IsInvulnerable => Time.time < invulnerableUntil;

    public void Revive(int health, float invulnerableSeconds)
    {
        isDead = false;
        currentHealth = Mathf.Clamp(health, 1, maxHealth);
        invulnerableUntil = Time.time + Mathf.Max(0f, invulnerableSeconds);
    }

    private void Awake()
    {
        ResetHealth();
    }

    public void SetMaxHealth(int max)
    {
        maxHealth = max;
        ResetHealth();
    }

    private void ResetHealth()
    {
        maxHealth =
            Mathf.Max(
                maxHealth,
                1
            );

        currentHealth =
            maxHealth;

        isDead = false;
    }

    public void TakeDamage(int damage)
    {
        if (isDead)
        {
            Debug.LogWarning(
                "❌ Planet đã bị phá hủy. " +
                "TakeDamage bị bỏ qua."
            );

            return;
        }

        if (damage <= 0)
        {
            Debug.LogWarning(
                "⚠️ Damage phải lớn hơn 0!"
            );

            return;
        }

        if (IsInvulnerable)
            return;

        currentHealth -= damage;

        currentHealth =
            Mathf.Clamp(
                currentHealth,
                0,
                maxHealth
            );

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public bool Heal(int amount)
    {
        if (isDead)
        {
            Debug.LogWarning(
                "❌ Planet đã bị phá hủy. " +
                "Không thể hồi HP."
            );

            return false;
        }

        if (amount <= 0)
        {
            Debug.LogWarning(
                "⚠️ Heal amount phải lớn hơn 0!"
            );

            return false;
        }

        if (currentHealth >= maxHealth)
        {
            return false;
        }

        int oldHealth =
            currentHealth;

        currentHealth += amount;

        currentHealth =
            Mathf.Clamp(
                currentHealth,
                0,
                maxHealth
            );

        int healedAmount =
            currentHealth -
            oldHealth;

        return true;
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        GameManager gameManager =
            FindAnyObjectByType<GameManager>();

        if (gameManager != null)
        {
            gameManager.GameOver();
        }
        else
        {
            Debug.LogError(
                "❌ Không tìm thấy GameManager!"
            );
        }
    }
}
