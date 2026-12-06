using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Tooltip("The player to follow. If empty, the object with PlayerMovement is used.")]
    public Transform target;

    [Tooltip("How far above the player the camera sits. Must be higher than the " +
             "tallest walls so the camera isn't inside them.")]
    public float height = 15f;

    [Tooltip("Higher = the camera catches up more slowly (0 = locked to the player).")]
    public float smoothSpeed = 0.1f;

    private Vector3 velocity = Vector3.zero;

    private void Start()
    {
        FindTargetIfMissing();
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            FindTargetIfMissing();
            if (target == null)
                return;
        }

        // Directly above the player: same X and Z, only the height differs.
        Vector3 desiredPosition = target.position + Vector3.up * height;

        transform.position = Vector3.SmoothDamp(
            transform.position, desiredPosition, ref velocity, smoothSpeed);

        // Look straight down. Screen-up is world +Z, which matches W in
        // PlayerMovement. The camera never tilts or rotates with the player.
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    private void FindTargetIfMissing()
    {
        if (target != null)
            return;

        PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
        if (player != null)
            target = player.transform;
    }
}