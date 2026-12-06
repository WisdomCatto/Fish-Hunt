using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Put this on an empty object with a Collider (Is Trigger). When the player
/// walks into it, the target scene is loaded, with an optional fade to black.
/// Example: a zone at the end of the boat's plank that leads to the dungeon.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SceneTransitionTrigger : MonoBehaviour
{
    [Tooltip("Exact name of the scene to load. It must be in Build Settings.")]
    [SerializeField] private string targetSceneName = "Dungeon";

    [Header("Fade (optional)")]
    [Tooltip("A full-screen black CanvasGroup. Leave empty for no fade.")]
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private float fadeDuration = 0.6f;

    private bool loading;

    // Runs when the component is first added: make the collider a trigger.
    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (loading)
            return;

        // Only the player starts the transition (not enemies or props).
        if (other.GetComponentInParent<PlayerMovement>() == null)
            return;

        if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
        {
            Debug.LogError("Scene '" + targetSceneName + "' can't be loaded. " +
                "Check the spelling and that the scene is in File > Build Profiles " +
                "(or Build Settings).");
            return;
        }

        loading = true;
        StartCoroutine(LoadRoutine());
    }

    private IEnumerator LoadRoutine()
    {
        if (fadeGroup != null)
        {
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                fadeGroup.alpha = Mathf.Clamp01(t / fadeDuration);
                yield return null;
            }
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(targetSceneName);
    }

    // Draws the trigger zone in the Scene view so it is easy to place.
    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null)
            return;

        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}