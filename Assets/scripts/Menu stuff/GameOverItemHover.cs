using UnityEngine;
using UnityEngine.EventSystems;
 
/// <summary>
/// Added automatically to every game over menu label by GameOverController.
/// Mouse hover selects the item, a click activates it.
/// </summary>
public class GameOverItemHover : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    [HideInInspector] public GameOverController controller;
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
 