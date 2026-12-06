using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyAI : MonoBehaviour
{
    [Header("Target")]
    public Transform player; // Diubah menjadi public agar bisa diakses Enemytrigger.cs

    [Header("Pergerakan")]
    public float moveSpeed = 4.5f;
    public float attackRange = 1.6f;

    [Header("Serangan Melee")]
    public int attackDamage = 10;
    public float attackCooldown = 1f;
    private float nextAttackTime = 0f;

    private PlayerHealth playerHealth;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        CariPlayer();
    }

    void FixedUpdate()
    {
        if (player == null)
        {
            CariPlayer();
            return;
        }

        // Pastikan komponen PlayerHealth ikut terambil meskipun 'player' diisi oleh Enemytrigger
        if (playerHealth == null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
        }

        Vector3 targetPos = new Vector3(player.position.x, transform.position.y, player.position.z);
        float distance = Vector3.Distance(transform.position, targetPos);
        transform.LookAt(targetPos);

        if (distance > attackRange)
        {
            Vector3 direction = (targetPos - transform.position).normalized;
            rb.MovePosition(transform.position + direction * moveSpeed * Time.fixedDeltaTime);
        }
        else
        {
            if (Time.time >= nextAttackTime)
            {
                AttackPlayer();
                nextAttackTime = Time.time + attackCooldown;
            }
        }
    }

    // Dipanggil oleh RoomEnemyTrigger saat enemy di-spawn.
    // Mengisi target DAN PlayerHealth sekaligus. Sebelumnya, kalau target diisi
    // dari luar, playerHealth tidak pernah terisi sehingga tidak ada damage.
    public void SetTarget(Transform target)
    {
        player = target;
        playerHealth = target != null ? target.GetComponentInParent<PlayerHealth>() : null;
    }

    void AttackPlayer()
    {
        // Cari PlayerHealth lagi kalau belum ada (misalnya ditambahkan belakangan).
        if (playerHealth == null && player != null)
            playerHealth = player.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
        {
            Debug.LogWarning(gameObject.name + " tidak menemukan komponen PlayerHealth pada Player.");
            return;
        }

        Debug.Log(gameObject.name + " menggigit Player!");
        playerHealth.TakeDamage(attackDamage);
    }

    void CariPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");

        // Cadangan kalau Player belum diberi tag "Player".
        if (playerObj == null)
        {
            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null)
                playerObj = movement.gameObject;
        }

        if (playerObj != null)
            SetTarget(playerObj.transform);
    }
}