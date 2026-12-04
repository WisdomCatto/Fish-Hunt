using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    [Header("Komponen HUD")]
    public Slider healthBar;

    [Header("Komponen Game Over")]
    public GameObject gameOverPanel;

    void Start()
    {
        // Memastikan panel Game Over tertutup otomatis saat game dimulai
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    // Dipanggil oleh PlayerHealth setiap kali darah berubah
    public void UpdateHealth(int currentHealth, int maxHealth)
    {
        if (healthBar != null)
        {
            healthBar.maxValue = maxHealth;
            healthBar.value = currentHealth;
        }
    }

    // Dipanggil oleh PlayerHealth saat darah mencapai 0
    public void ShowGameOver()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
        Time.timeScale = 0f; // Menghentikan jalannya game
    }

    // Dipasang pada tombol Restart di layar Game Over
    public void RestartGame()
    {
        Time.timeScale = 1f; // Mengembalikan kecepatan waktu normal
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}