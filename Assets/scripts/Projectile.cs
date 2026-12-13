using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Flies in a straight line, damages the enemies it touches, and disappears
/// when it runs out of range, hits a wall, or has pierced through as many
/// enemies as its weapon allows. Created and launched by PlayerCombat.
/// </summary>
public class Projectile : MonoBehaviour
{
    private Vector3 direction;
    private float speed;
    private float range;
    private int damage;
    private int piercesLeft;
    private LayerMask enemyLayers;
    private Transform owner;

    private float travelled;
    private bool launched;
    private const float Radius = 0.15f;

    // Each enemy is only damaged once by the same projectile.
    private readonly HashSet<EnemyStatus> alreadyHit = new HashSet<EnemyStatus>();

    public void Launch(
        Vector3 direction,
        float speed,
        float range,
        int damage,
        int pierceCount,
        LayerMask enemyLayers,
        Transform owner)
    {
        this.direction = direction.normalized;
        this.speed = speed;
        this.range = range;
        this.damage = damage;
        this.piercesLeft = pierceCount;
        this.enemyLayers = enemyLayers;
        this.owner = owner;

        transform.rotation = Quaternion.LookRotation(this.direction, Vector3.up);

        // Hits are checked by this script, so physics parts on the prefab
        // would only get in the way.
        foreach (Collider c in GetComponentsInChildren<Collider>())
            Destroy(c);

        foreach (Rigidbody r in GetComponentsInChildren<Rigidbody>())
            Destroy(r);

        launched = true;
    }

    private void Update()
    {
        if (!launched)
            return;

        // Enemies already touching the projectile (for example when firing at
        // point-blank range, or an enemy that moved into it).
        Collider[] touching = Physics.OverlapSphere(
            transform.position, Radius, enemyLayers, QueryTriggerInteraction.Ignore);

        foreach (Collider c in touching)
        {
            if (IsOwner(c))
                continue;

            if (HitEnemy(c))
            {
                Destroy(gameObject);
                return;
            }
        }

        float step = Mathf.Min(speed * Time.deltaTime, range - travelled);

        // Everything in the way during this frame's movement, nearest first.
        RaycastHit[] hits = Physics.SphereCastAll(
            transform.position, Radius, direction, step,
            ~0, QueryTriggerInteraction.Ignore);

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (IsOwner(hit.collider))
                continue;

            bool isEnemyLayer =
                (enemyLayers.value & (1 << hit.collider.gameObject.layer)) != 0;

            if (isEnemyLayer)
            {
                if (HitEnemy(hit.collider))
                {
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                // A wall or other solid object: the projectile stops.
                Destroy(gameObject);
                return;
            }
        }

        transform.position += direction * step;
        travelled += step;

        if (travelled >= range)
            Destroy(gameObject);
    }

    // Damages the enemy. Returns true if the projectile is used up.
    private bool HitEnemy(Collider col)
    {
        EnemyStatus status = FindStatus(col);

        if (status == null || !alreadyHit.Add(status))
            return false;

        status.TakeDamage(damage);

        if (piercesLeft <= 0)
            return true;

        piercesLeft--;
        return false;
    }

    // The shooter and the weapon it holds never block their own projectile.
    private bool IsOwner(Collider col)
    {
        return owner != null && col.transform.IsChildOf(owner);
    }

    private EnemyStatus FindStatus(Collider col)
    {
        EnemyStatus status = col.GetComponentInParent<EnemyStatus>();

        if (status == null)
            status = col.GetComponentInChildren<EnemyStatus>();

        return status;
    }
}