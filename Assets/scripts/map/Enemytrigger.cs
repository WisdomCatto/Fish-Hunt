using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Added to each generated room by RoomChainGenerator.
/// The first time the player gets close to the room (inside it, or near one of
/// its "Enemy spawn" markers), one enemy is spawned at every marker.
/// Each room only triggers once.
/// </summary>
public class RoomEnemyTrigger : MonoBehaviour
{
    private Transform player;
    private GameObject[] enemyPrefabs;
    private Transform enemyContainer;
    private float enterMargin;
    private float triggerDistance;
    private float spawnHeightOffset;
    private bool verbose;

    private MeshRenderer[] renderers;
    private readonly List<Transform> markers = new List<Transform>();
    private bool triggered;

    public int MarkerCount
    {
        get { return markers.Count; }
    }

    public void Setup(
        Transform player,
        GameObject[] enemyPrefabs,
        Transform enemyContainer,
        float enterMargin,
        float triggerDistance,
        float spawnHeightOffset,
        bool verbose)
    {
        this.player = player;
        this.enemyPrefabs = enemyPrefabs;
        this.enemyContainer = enemyContainer;
        this.enterMargin = enterMargin;
        this.triggerDistance = triggerDistance;
        this.spawnHeightOffset = spawnHeightOffset;
        this.verbose = verbose;

        renderers = GetComponentsInChildren<MeshRenderer>(true);

        markers.Clear();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (IsEnemyMarker(t.name))
                markers.Add(t);
        }
    }

    private void Update()
    {
        if (triggered || player == null || markers.Count == 0)
            return;

        if (PlayerIsInside() || PlayerIsNearMarker())
        {
            triggered = true;
            SpawnEnemies();
        }
    }

    // The player counts as inside once they are past the room's walls by
    // enterMargin on the ground (X/Z). A negative margin triggers earlier.
    // Height is ignored.
    private bool PlayerIsInside()
    {
        Vector3 p = player.position;

        foreach (MeshRenderer r in renderers)
        {
            Bounds b = r.bounds;

            float marginX = Mathf.Min(enterMargin, b.extents.x * 0.5f);
            float marginZ = Mathf.Min(enterMargin, b.extents.z * 0.5f);

            if (p.x > b.min.x + marginX && p.x < b.max.x - marginX &&
                p.z > b.min.z + marginZ && p.z < b.max.z - marginZ)
            {
                return true;
            }
        }

        return false;
    }

    // True if the player is within triggerDistance of any Enemy spawn marker
    // on the ground (X/Z).
    private bool PlayerIsNearMarker()
    {
        if (triggerDistance <= 0f)
            return false;

        Vector3 p = player.position;
        float limit = triggerDistance * triggerDistance;

        foreach (Transform m in markers)
        {
            Vector3 d = m.position - p;
            d.y = 0f;

            if (d.sqrMagnitude <= limit)
                return true;
        }

        return false;
    }

    private void SpawnEnemies()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0)
            return;

        int spawned = 0;

        foreach (Transform marker in markers)
        {
            GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
            if (prefab == null)
                continue;

            Vector3 position = marker.position + Vector3.up * spawnHeightOffset;

            // Not parented to the room: the map is turned onto the ground, and
            // a parented enemy would be turned with it.
            GameObject enemy = Instantiate(
                prefab, position, Quaternion.identity, enemyContainer);

            AssignPlayer(enemy);

            spawned++;
        }

        if (verbose)
        {
            Debug.Log("Player reached " + name + ": spawned " + spawned +
                " enemy(s) at " + markers.Count + " Enemy spawn marker(s).", this);
        }
    }

    // Gives the enemy its chase target. EnemyAI.player may be public or private
    // (it was made private in an update), so it is set through reflection,
    // which works either way. EnemyAI may sit on the root or on a child.
    private void AssignPlayer(GameObject enemy)
    {
        EnemyAI ai = enemy.GetComponentInChildren<EnemyAI>(true);
        if (ai == null)
        {
            Debug.LogWarning("Spawned enemy '" + enemy.name +
                "' has no EnemyAI component.", enemy);
            return;
        }

        FieldInfo field = typeof(EnemyAI).GetField(
            "player",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        if (field == null)
        {
            if (verbose)
                Debug.Log("EnemyAI has no 'player' field, so it is assumed to " +
                    "find the player on its own.");
            return;
        }

        if (field.FieldType == typeof(Transform))
        {
            field.SetValue(ai, player);
        }
        else if (field.FieldType == typeof(GameObject))
        {
            field.SetValue(ai, player.gameObject);
        }
        else if (typeof(Component).IsAssignableFrom(field.FieldType))
        {
            Component target = player.GetComponent(field.FieldType);
            if (target != null)
                field.SetValue(ai, target);
        }
    }

    // Matches "Enemy spawn", "EnemySpawn", "enemy_spawn 2", ... (case, spaces
    // and underscores ignored).
    private static bool IsEnemyMarker(string markerName)
    {
        string cleaned = markerName.Replace(" ", "").Replace("_", "");
        return cleaned.StartsWith("enemyspawn",
            System.StringComparison.OrdinalIgnoreCase);
    }
}