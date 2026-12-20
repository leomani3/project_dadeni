using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.ActionResources
{
    [RequireComponent(typeof(RectTransform))]
    public class ActionResourceLabel : MonoBehaviour
    {
        [SerializeField, Required] private RectTransform _rectTransform;
        [SerializeField, Required] private ResourceBadge _badge;
        [SerializeField] private Color _numberColor = Color.white;
        [SerializeField] private Color _notEnoughColor = new Color(1f, 0.28f, 0.22f);
        [SerializeField, Min(0f)] private float _shakeDuration = 0.4f;
        [SerializeField, Min(0f)] private float _shakeStrength = 14f;
        [SerializeField, Min(1)] private int _shakeVibrato = 30;

        private Vector2 _restPosition;
        private Sequence _shakeTween;

        public Canvas Canvas => _badge.NumberLabel.canvas;

        private void Reset()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        private void OnDestroy()
        {
            _shakeTween?.Kill();
        }

        public void Show(ActionResourceConfig resource, Vector2 position)
        {
            _restPosition = position;
            _rectTransform.anchoredPosition = position;
            _badge.Show(resource, resource.BadgeAmountAndMaxOffset);
            SetAmount(0, 0);
        }

        public void SetAmount(int remaining, int max)
        {
            _badge.NumberLabel.text = $"{remaining}/{max}";
        }

        public void ShakeNotEnough()
        {
            _shakeTween?.Kill();
            _rectTransform.anchoredPosition = _restPosition;
            _badge.NumberLabel.color = _notEnoughColor;

            _shakeTween = DOTween.Sequence()
                .Join(_rectTransform.DOShakeAnchorPos(_shakeDuration, new Vector2(_shakeStrength, 0f), _shakeVibrato, 0f, false, true))
                .Join(_badge.NumberLabel.DOColor(_numberColor, _shakeDuration).SetEase(Ease.InQuad));
        }
    }
}
