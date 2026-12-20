using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deckbuilder.ActionResources
{
    [RequireComponent(typeof(RectTransform))]
    public class ResourceBadge : MonoBehaviour
    {
        [SerializeField, Required] private RectTransform _rectTransform;
        [SerializeField, Required] private Image _back;
        [SerializeField, Required] private Image _face;
        [SerializeField, Required] private TMP_Text _numberLabel;

        public TMP_Text NumberLabel => _numberLabel;

        private void Reset()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        public void Show(ActionResourceConfig resource)
        {
            Show(resource, resource.BadgeNumberOffset);
        }

        public void Show(ActionResourceConfig resource, Vector2 numberOffset)
        {
            _back.sprite = resource.BadgeBack;
            _face.sprite = resource.BadgeFace;
            _numberLabel.rectTransform.anchoredPosition = Vector2.Scale(numberOffset, _rectTransform.rect.size);
        }
    }
}
