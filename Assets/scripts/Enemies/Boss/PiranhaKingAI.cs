using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PiranhaKingAI : MonoBehaviour
{
    [Header("Statistik Boss")]
    public float moveSpeed = 3.2f;
    public float meleeRange = 2.2f;
    public int meleeDamage = 25;
    public float meleeCooldown = 1.5f;

    [Header("Serangan Spread Projectile")]
    public GameObject projectilePrefab; // Gunakan Prefab EnemyProjectile yang sama
    public Transform firePoint;
    public float rangedCooldown = 3.5f;
    public float spreadAngle = 20f;     // Sudut sebaran 3 peluru

    private float nextMeleeTime = 0f;
    private float nextRangedTime = 2f;
    private bool isEnraged = false;

    private Transform player;
    private PlayerHealth playerHealth;
    private EnemyStatus bossStatus;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        bossStatus = GetComponent<EnemyStatus>();
        CariPlayer();
    }

    void FixedUpdate()
    {
        if (player == null)
        {
            CariPlayer();
            return;
        }

        CheckEnragePhase();

        Vector3 targetPos = new Vector3(player.position.x, transform.position.y, player.position.z);
        float distance = Vector3.Distance(transform.position, targetPos);
        transform.LookAt(targetPos);

        // 1. Pergerakan & Serangan Melee
        if (distance > meleeRange)
        {
            Vector3 direction = (targetPos - transform.position).normalized;
            rb.MovePosition(transform.position + direction * moveSpeed * Time.fixedDeltaTime);
        }
        else if (Time.time >= nextMeleeTime)
        {
            if (playerHealth != null) playerHealth.TakeDamage(meleeDamage);
            Debug.Log("BOSS Piranha King melancarkan serangan berat!");
            nextMeleeTime = Time.time + meleeCooldown;
        }

        // 2. Serangan Jarak Jauh (3 Peluru Menyebar)
        if (Time.time >= nextRangedTime)
        {
            ShootTripleSpread();
            nextRangedTime = Time.time + rangedCooldown;
        }
    }

    void ShootTripleSpread()
    {
        if (projectilePrefab == null) return;

        Vector3 spawnPos = firePoint != null
            ? firePoint.position
            : transform.position + transform.forward * 1.8f;

        // Menembak 3 proyektil: kiri (-20 derajat), tengah (0), kanan (+20 derajat)
        float[] angles = { -spreadAngle, 0f, spreadAngle };
        foreach (float angle in angles)
        {
            Quaternion rot = transform.rotation * Quaternion.Euler(0, angle, 0);
            Instantiate(projectilePrefab, spawnPos, rot);
        }
    }

    void CheckEnragePhase()
    {
        if (!isEnraged && bossStatus != null && bossStatus.currentHealth <= (bossStatus.maxHealth / 2))
        {
            isEnraged = true;
            moveSpeed *= 1.4f;       // Bergerak 40% lebih cepat
            rangedCooldown *= 0.65f; // Tembakan jauh lebih sering
            Debug.Log("BOSS PIRANHA KING MEMASUKI MODE ENRAGE!");
        }
    }

    void CariPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<PlayerHealth>();
        }
    }
}