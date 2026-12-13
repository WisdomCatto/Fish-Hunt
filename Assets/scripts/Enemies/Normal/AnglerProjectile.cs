using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Enemy projectile that visibly travels in a straight line.
/// It moves a little every frame and sweeps a sphere along that movement,
/// so it can't tunnel through the player. Damages the player once, then
/// disappears. Also disappears at max range, or when it hits a wall.
/// </summary>
public class AnglerProjectile : MonoBehaviour
{
    private Vector3 direction;
    private float speed;
    private float maxDistance;
    private float radius;
    private int damage;
    private bool stopOnWalls;
    private Transform owner;

    private float travelled;
    private bool launched;

    public void Launch(Vector3 dir, float projectileSpeed, float range, int projectileDamage,
                       float hitRadius, bool hitWalls, Transform shooter)
    {
        direction = dir.normalized;
        speed = projectileSpeed;
        maxDistance = range;
        damage = projectileDamage;
        radius = hitRadius;
        stopOnWalls = hitWalls;
        owner = shooter;

        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        launched = true;
    }

    private void Update()
    {
        if (!launched)
            return;

        // Anything already overlapping the projectile (e.g. player standing at the muzzle).
        foreach (Collider c in Physics.OverlapSphere(
                     transform.position, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (HandleCollider(c))
                return;
        }

        float step = Mathf.Min(speed * Time.deltaTime, maxDistance - travelled);

        // Sweep along this frame's movement so fast projectiles can't skip over things.
        if (step > 0f)
        {
            RaycastHit[] hits = Physics.SphereCastAll(
                transform.position, radius, direction, step, ~0,
                QueryTriggerInteraction.Ignore);

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                if (HandleCollider(hit.collider))
                    return;
            }
        }

        transform.position += direction * step;
        travelled += step;

        if (travelled >= maxDistance)
            Destroy(gameObject);
    }

    // Returns true if the projectile was used up.
    private bool HandleCollider(Collider c)
    {
        // Ignore the shooter and its children.
        if (owner != null && c.transform.IsChildOf(owner))
            return false;

        PlayerHealth health = c.GetComponentInParent<PlayerHealth>();
        if (health != null)
        {
            health.TakeDamage(damage);
            Destroy(gameObject);
            return true;
        }

        // Pass through other enemies.
        if (c.GetComponentInParent<EnemyStatus>() != null)
            return false;

        if (stopOnWalls)
        {
            Destroy(gameObject);
            return true;
        }

        return false;
    }
}