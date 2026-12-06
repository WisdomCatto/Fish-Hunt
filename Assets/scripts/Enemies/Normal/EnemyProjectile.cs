using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    public float speed = 10f;
    public int damage = 12;
    public float lifeTime = 4f;

    void Start()
    {
        // Hancur otomatis setelah 4 detik agar tidak memenuhi memori
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        // Abaikan trigger ruangan dan abaikan musuh lain
        if (other.isTrigger || other.CompareTag("Enemy")) return;

        if (other.CompareTag("Player"))
        {
            PlayerHealth hp = other.GetComponent<PlayerHealth>();
            if (hp != null)
            {
                hp.TakeDamage(damage);
            }
            Destroy(gameObject);
        }
        else
        {
            // Hancur jika menabrak tembok dungeon
            Destroy(gameObject);
        }
    }
}