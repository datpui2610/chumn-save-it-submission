using UnityEngine;
using UnityEngine.EventSystems;

public class FreeSpinSkipArea : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private FreeSpinScreen screen;

    public void Configure(FreeSpinScreen target)
    {
        screen = target;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (screen != null)
            screen.Skip();
    }
}
