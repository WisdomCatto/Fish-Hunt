using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyAI : MonoBehaviour
{
    [Header("Pergerakan")]
    public float moveSpeed = 4.5f;
    public float attackRange = 1.6f;

    [Header("Serangan Melee")]
    public int attackDamage = 10;
    public float attackCooldown = 1.2f;
    private float nextAttackTime = 0f;

    private Transform player;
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

        Vector3 targetPos = new Vector3(player.position.x, transform.position.y, player.position.z);
        float distance = Vector3.Distance(transform.position, targetPos);
        transform.LookAt(targetPos);

        if (distance > attackRange)
        {
            // Mengejar pemain
            Vector3 direction = (targetPos - transform.position).normalized;
            rb.MovePosition(transform.position + direction * moveSpeed * Time.fixedDeltaTime);
        }
        else
        {
            // Berhenti dan menyerang melee
            if (Time.time >= nextAttackTime)
            {
                AttackPlayer();
                nextAttackTime = Time.time + attackCooldown;
            }
        }
    }

    void AttackPlayer()
    {
        Debug.Log(gameObject.name + " menggigit Player!");
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage);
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