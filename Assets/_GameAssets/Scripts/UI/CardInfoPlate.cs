using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Deckbuilder.UI
{
    [RequireComponent(typeof(Image))]
    public class CardInfoPlate : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField, Required] private Image _plate;

        public bool IsHovered { get; private set; }
        public TooltipContent Tooltip { get; private set; }

        private void Reset()
        {
            _plate = GetComponent<Image>();
        }

        public void Show(string _title, string _body)
        {
            Tooltip = new TooltipContent(_title, _body);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void SetHoverable(bool _isHoverable)
        {
            _plate.raycastTarget = _isHoverable;
        }

        public void OnPointerEnter(PointerEventData _eventData)
        {
            IsHovered = true;
        }

        public void OnPointerExit(PointerEventData _eventData)
        {
            IsHovered = false;
        }

        private void OnDisable()
        {
            IsHovered = false;
        }
    }
}
