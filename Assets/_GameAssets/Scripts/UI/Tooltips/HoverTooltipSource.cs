using UnityEngine.EventSystems;

namespace Deckbuilder.UI
{
    public abstract class HoverTooltipSource : TooltipSource, IPointerEnterHandler, IPointerExitHandler
    {
        public void OnPointerEnter(PointerEventData _eventData)
        {
            ShowTooltips();
        }

        public void OnPointerExit(PointerEventData _eventData)
        {
            HideTooltips();
        }
    }
}
