using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;

    [Header("Opsional - Sambungkan jika UIManager sudah dipasang")]
    public UIManager uiManager;

    void Start()
    {
        currentHealth = maxHealth;
        if (uiManager != null)
        {
            uiManager.UpdateHealth(currentHealth, maxHealth);
        }
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        Debug.Log("Player terkena " + damage + " damage! Sisa HP: " + currentHealth);

        if (uiManager != null)
        {
            uiManager.UpdateHealth(currentHealth, maxHealth);
        }

        if (currentHealth <= 0)
        {
            Debug.Log("Player Mati! Game Over.");
            if (uiManager != null)
            {
                uiManager.ShowGameOver();
            }
        }
    }
}