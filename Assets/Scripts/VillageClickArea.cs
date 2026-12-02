using UnityEngine;
using UnityEngine.EventSystems;

namespace VillageScroll
{
    // Attach to ScrollView itself; it shares pointer events with the existing ScrollRect.
    // Can also be attached to a background Image. Use allowAdvance=false on the scrollbar.
    public sealed class VillageClickArea : MonoBehaviour, IPointerClickHandler,
        IScrollHandler, IBeginDragHandler, IPointerDownHandler
    {
        public VillageController controller;
        public bool allowAdvance = true;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (allowAdvance && controller != null && !eventData.dragging
                && eventData.button == PointerEventData.InputButton.Left)
                controller.NextDay();
        }
        public void OnScroll(PointerEventData eventData)
        { if (controller != null) controller.StopFollowing(); }
        public void OnBeginDrag(PointerEventData eventData)
        { if (controller != null) controller.StopFollowing(); }
        public void OnPointerDown(PointerEventData eventData)
        {
            // Scrollbar track/handle input is for reading, never for advancing a day.
            if (!allowAdvance && controller != null) controller.StopFollowing();
        }
    }
}
