using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Added automatically to every pause menu label by PauseMenuController.
/// Mouse hover selects the item, a click activates it.
/// </summary>
public class PauseItemHover : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    [HideInInspector] public PauseMenuController controller;
    [HideInInspector] public int index;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (controller != null)
            controller.Select(index);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (controller == null)
            return;

        controller.Select(index);
        controller.Activate();
    }
}