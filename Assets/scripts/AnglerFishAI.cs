using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class AnglerFishAI : MonoBehaviour
{
    [Header("Jarak & Pergerakan")]
    public float moveSpeed = 3.5f;
    public float preferredDistance = 7f;  // Jarak ideal menembak
    public float retreatDistance = 4f;    // Jarak batas untuk mundur menjauh

    [Header("Serangan Projectile")]
    public GameObject projectilePrefab;   // Masukkan Prefab EnemyProjectile di sini
    public Transform firePoint;           // Opsional: titik moncong tembakan
    public float fireCooldown = 2f;
    private float nextFireTime = 0f;

    private Transform player;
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

        Vector3 targetPos = new Vector3(player.position.x, transform.position.y, player.position.z);
        float distance = Vector3.Distance(transform.position, targetPos);

        // Selalu menghadap ke arah pemain
        transform.LookAt(targetPos);

        if (distance < retreatDistance)
        {
            // Pemain terlalu dekat -> Mundur menjauh dari pemain
            Vector3 awayDirection = (transform.position - targetPos).normalized;
            rb.MovePosition(transform.position + awayDirection * moveSpeed * Time.fixedDeltaTime);
        }
        else if (distance > preferredDistance)
        {
            // Pemain terlalu jauh -> Mendekat ke jarak tembak
            Vector3 towardDirection = (targetPos - transform.position).normalized;
            rb.MovePosition(transform.position + towardDirection * moveSpeed * Time.fixedDeltaTime);
        }

        // Menembak proyektil sesuai cooldown
        if (Time.time >= nextFireTime && distance <= preferredDistance + 2f)
        {
            ShootProjectile();
            nextFireTime = Time.time + fireCooldown;
        }
    }

    void ShootProjectile()
    {
        if (projectilePrefab == null) return;

        Vector3 spawnPos = firePoint != null
            ? firePoint.position
            : transform.position + transform.forward * 1.2f;

        Instantiate(projectilePrefab, spawnPos, transform.rotation);
    }

    void CariPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
    }
}