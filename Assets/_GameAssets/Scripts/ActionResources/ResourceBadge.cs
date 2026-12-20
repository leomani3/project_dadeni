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
        [SerializeField, Min(0.1f)] private float _motionDuration = 2.2f;
        [SerializeField] private AnimationCurve _motionCurve = AnimationCurve.Constant(0f, 1f, 0f);

        private ActionResourceConfig _resource;
        private bool _isMoving;

        public TMP_Text NumberLabel => _numberLabel;

        private void Reset()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        private void Update()
        {
            if (_isMoving)
                ApplyMotion(_motionCurve.Evaluate(Mathf.Repeat(Time.unscaledTime / _motionDuration, 1f)));
        }

        public void Show(ActionResourceConfig resource)
        {
            _resource = resource;
            _back.sprite = resource.BadgeBack;
            _face.sprite = resource.BadgeFace;
            _numberLabel.rectTransform.anchoredPosition = Vector2.Scale(resource.BadgeNumberOffset, _rectTransform.rect.size);
            ApplyMotion(0f);
        }

        public void SetMoving(bool isMoving)
        {
            _isMoving = isMoving;

            if (!isMoving)
                ApplyMotion(0f);
        }

        private void ApplyMotion(float progress)
        {
            _back.rectTransform.anchoredPosition = Vector2.Scale(_resource.BadgeBackSlide, _rectTransform.rect.size) * progress;
            _back.rectTransform.localScale = Vector3.one * (1f + _resource.BadgeBackGrowth * progress);
        }
    }
}
