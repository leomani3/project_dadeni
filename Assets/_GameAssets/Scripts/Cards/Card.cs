using System;
using System.Collections.Generic;
using System.Globalization;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Text;
using Deckbuilder.UI;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Deckbuilder.Cards
{
    public enum CardForm
    {
        Full,
        Compact,
        Aiming
    }

    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class Card : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler, IPointerDownHandler, IPointerClickHandler
    {
        [Serializable]
        private class ValueBadge
        {
            public GameObject root;
            public CanvasGroup group;
            public Image icon;
            public TMP_Text label;
        }

        [Serializable]
        private struct TypeLook
        {
            public CardType type;
            public Sprite scenery;
            public Sprite window;
            public Sprite frame;
            public Sprite lowerFrameFront;
            public Sprite windowRing;
            public Sprite lowerWindowRing;
        }

        [Serializable]
        private struct RarityLook
        {
            public CardRarity rarity;
            public Color windowRingColor;
            public Color bannerColor;
        }

        private const string UPGRADED_TITLE_SUFFIX = "+";
        private const string EXHAUST_KEYWORD = "Exhaust";
        private const string RETAIN_KEYWORD = "Retain";

        public event Action<Card> onPressed;
        public event Action<Card> onClicked;
        public event Action<Card, bool> onHoverChanged;

        [SerializeField, Required] private RectTransform _rectTransform;
        [SerializeField, Required] private CanvasGroup _canvasGroup;
        [SerializeField, Required] private RectTransform _flipPivot;
        [SerializeField, Required] private GameObject _front;
        [SerializeField, Required] private GameObject _back;
        [SerializeField, Required] private TMP_Text _titleLabel;
        [SerializeField, Required] private ResourceBadge _costBadge;
        [SerializeField, Required] private AccentText _descriptionText;
        [SerializeField, Required] private CardTooltip _tooltip;
        [SerializeField, Required] private TMP_Text _hotkeyLabel;
        [SerializeField, Required] private Image _illustration;
        [SerializeField, Required] private Image _illustrationBackground;
        [SerializeField] private Color _unselectableIllustrationColor = new Color(0.6f, 0.6f, 0.65f);
        [SerializeField, Required] private CardOutline _outline;
        [SerializeField] private Color _upgradeHighlightColor = new Color(0.36f, 0.9f, 0.36f);
        [SerializeField] private Color _upgradedTitleSuffixColor = new Color(0.1f, 0.42f, 0.12f);
        [SerializeField] private Color _affordableCostColor = Color.white;
        [SerializeField] private Color _unaffordableCostColor = new Color(1f, 0.28f, 0.22f);
        [SerializeField] private Color _increasedAmountColor = new Color(0.36f, 0.9f, 0.36f);
        [SerializeField] private Color _decreasedAmountColor = new Color(1f, 0.28f, 0.22f);
        [SerializeField, Min(0f)] private float _changePunchScale = 0.18f;
        [SerializeField, Min(0f)] private float _changePunchDuration = 0.35f;
        [SerializeField, Required] private GameObject _unselectableShade;
        [SerializeField, Range(0f, 1f)] private float _flipPortionOfFlight = 0.3f;
        [SerializeField, Range(0.01f, 1f)] private float _shrinkPortionOfFlight = 0.35f;

        [SerializeField, Required] private Image _windowImage;
        [SerializeField, Required] private Image _frameImage;
        [SerializeField, Required] private Image _lowerFrameFrontImage;
        [SerializeField, Required] private Image _windowRingImage;
        [SerializeField, Required] private Image _lowerWindowRingImage;
        [SerializeField, Required] private Image _aimingWindowEdge;
        [SerializeField, Range(0f, 1f)] private float _aimingWindowEdgeShade = 0.6f;
        [SerializeField, Required] private Image _titleBanner;
        [SerializeField] private TypeLook[] _typeLooks;
        [SerializeField] private RarityLook[] _rarityLooks;
        [SerializeField] private Image[] _cornerOrnaments;

        [SerializeField] private Vector2 _illustrationParallax = new Vector2(5f, 4f);
        [SerializeField] private Vector2 _backgroundParallax = new Vector2(-6f, -4f);
        [SerializeField, Min(1f)] private float _parallaxFullSpeed = 2500f;
        [SerializeField, Min(0.1f)] private float _parallaxSharpness = 10f;

        [SerializeField, Required] private CanvasGroup _descriptionGroup;
        [SerializeField, Required] private TMP_Text _descriptionLabel;
        [SerializeField, Required] private CanvasGroup _badgesGroup;
        [SerializeField] private bool _showBadges;
        [SerializeField] private ValueBadge[] _badges;
        [SerializeField, Range(0f, 1f)] private float _unselectableBadgeAlpha = 0.35f;
        [SerializeField, Required] private CardTargetingLine _targetingLine;
        [SerializeField, Required] private Sprite _damageIcon;
        [SerializeField, Required] private Sprite _blockIcon;
        [SerializeField, Min(0f)] private float _fullHeight = 370f;
        [SerializeField, Min(0f)] private float _compactHeight = 196f;

        [SerializeField, Required] private RectTransform _lowerSection;
        [SerializeField] private Image[] _upperFrameImages;
        [SerializeField] private CanvasGroup[] _upperFrameGroups;
        [SerializeField, Required] private CanvasGroup _aimingFrameGroup;
        [SerializeField, Required] private Image _aimingBackground;
        [SerializeField, Min(1f)] private float _aimingWindowShrink = 105f;
        [SerializeField, Range(0.1f, 1f)] private float _aimingIllustrationScale = 0.8f;
        [SerializeField, Min(0f)] private float _maxAimingOverflow = 26f;
        [SerializeField] private Vector2 _aimingIllustrationParallax = new Vector2(9f, 4f);
        [SerializeField] private Vector2 _aimingBackgroundParallax = new Vector2(-8f, -4f);
        [SerializeField] private Vector2 _aimingBackgroundPosition = new Vector2(0f, 40f);

        private CardForm _form = CardForm.Full;
        private float _targetHeight;
        private Sequence _formTween;
        private CardInstance _displayedCard;
        private bool _isUpgradePreviewed;
        private bool _highlightUpgradeDifferences;
        private Sequence _motionTween;
        private Tween _punchTween;
        private Vector2 _pointerOffset;
        private Vector2? _aimOffset;
        private float _windowShrink;
        private Vector2 _parallax;
        private Vector2 _lastAnchoredPosition;
        private readonly Dictionary<CardAction, CardAmountPreview> _amountPreviews = new Dictionary<CardAction, CardAmountPreview>();

        public CardInstance Instance { get; private set; }
        public CardInstance DisplayedCard => _displayedCard;
        public Entity AmountsCaster { get; private set; }
        public CardTooltip Tooltip => _tooltip;
        public CardTargetingLine TargetingLine => _targetingLine;
        public RectTransform RectTransform => _rectTransform;
        public bool IsFaceUp { get; private set; } = true;

        private CardConfig Config => Instance.Config;
        private float IllustrationScale => Mathf.Lerp(1f, _aimingIllustrationScale, _windowShrink / _aimingWindowShrink);
        private Vector2 IllustrationCenter
        {
            get
            {
                Vector2 _center = Config.IllustrationPosition + Vector2.up * (_windowShrink - Config.IllustrationHeight * (1f - IllustrationScale) * 0.5f);
                float _overflow = _center.y + Config.IllustrationHeight * IllustrationScale * 0.5f;
                float _sink = Mathf.Max(0f, _overflow - _maxAimingOverflow) * _windowShrink / _aimingWindowShrink;
                return _center + Vector2.down * _sink;
            }
        }

        private void Reset()
        {
            _rectTransform = GetComponent<RectTransform>();
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        public void Initialize(CardInstance _instance, bool _highlightDifferences)
        {
            Instance = _instance;
            AmountsCaster = null;
            _isUpgradePreviewed = false;
            _pointerOffset = Vector2.zero;
            _aimOffset = null;
            _lastAnchoredPosition = _rectTransform.anchoredPosition;
            _parallax = Vector2.zero;
            Display(_instance, _highlightDifferences);

            if (Application.isPlaying)
                SetCharacterLook(GameFlow.Instance.SelectedCharacter);

            SetHotkey(string.Empty);
        }

        public void SetUpgradePreview(bool _isPreviewed)
        {
            if (_isUpgradePreviewed == _isPreviewed)
                return;

            _isUpgradePreviewed = _isPreviewed;
            Display(_isPreviewed ? CreateUpgradedCopy() : Instance, _isPreviewed);
        }

        private CardInstance CreateUpgradedCopy()
        {
            CardInstance _copy = Instance.CreateCopy();
            _copy.Upgrade();
            return _copy;
        }

        private void Display(CardInstance _card, bool _highlightDifferences)
        {
            _displayedCard = _card;
            _amountPreviews.Clear();
            _highlightUpgradeDifferences = _displayedCard.IsUpgraded && _highlightDifferences;

            _titleLabel.text = BuildTitle();
            _costBadge.Show(_displayedCard.CostResource);
            _costBadge.NumberLabel.text = HighlightIfChanged(FormatValue(_displayedCard.Cost), FormatValue(_displayedCard.CostModifiers.Apply(Config.GetCost(false))));
            _descriptionText.SetText(BuildDescription(), true);
            DisplayIllustration();
            DisplayTypeLook(GetTypeLook(Config.Type));
            DisplayRarityLook(GetRarityLook(Config.Rarity));
            RefreshBadges();
            _targetingLine.Show(_displayedCard, _highlightUpgradeDifferences);
        }

        public void SetCharacterLook(CharacterConfig _character)
        {
            foreach (Image _ornament in _cornerOrnaments)
                _ornament.sprite = _character.CardOrnament;
        }

        private void DisplayTypeLook(TypeLook _look)
        {
            _windowImage.sprite = _look.window;
            _frameImage.sprite = _look.frame;
            _lowerFrameFrontImage.sprite = _look.lowerFrameFront;
            _windowRingImage.sprite = _look.windowRing;
            _lowerWindowRingImage.sprite = _look.lowerWindowRing;
            _illustrationBackground.sprite = _look.scenery;
            _aimingBackground.sprite = _look.scenery;
        }

        private void DisplayRarityLook(RarityLook _look)
        {
            _windowRingImage.color = _look.windowRingColor;
            _lowerWindowRingImage.color = _look.windowRingColor;
            _aimingWindowEdge.color = Color.Lerp(Color.black, _look.windowRingColor, _aimingWindowEdgeShade);
            _titleBanner.color = _look.bannerColor;
        }

        private void DisplayIllustration()
        {
            _illustration.sprite = Config.Illustration;
            _illustration.enabled = Config.Illustration != null;
            _lowerFrameFrontImage.gameObject.SetActive(!Config.IllustrationCoversLowerFrame);
            _outline.SetSubject(Config.IllustrationOutline);

            if (Config.Illustration != null)
            {
                Vector2 _spriteSize = Config.Illustration.rect.size;
                _illustration.rectTransform.sizeDelta = new Vector2(Config.IllustrationHeight * _spriteSize.x / _spriteSize.y, Config.IllustrationHeight);
            }

            ApplyParallax();
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f)
                return;

            Vector2 _velocity = (_rectTransform.anchoredPosition - _lastAnchoredPosition) / Time.deltaTime;
            _lastAnchoredPosition = _rectTransform.anchoredPosition;

            Vector2 _target = Vector2.ClampMagnitude((_aimOffset ?? _pointerOffset) - _velocity / _parallaxFullSpeed, 1f);
            _aimOffset = null;
            Vector2 _next = Vector2.Lerp(_parallax, _target, 1f - Mathf.Exp(-_parallaxSharpness * Time.deltaTime));

            if ((_next - _parallax).sqrMagnitude < 0.000001f)
                return;

            _parallax = _next;
            ApplyParallax();
        }

        private void ApplyParallax()
        {
            float _aimingAmount = _windowShrink / _aimingWindowShrink;
            Vector2 _illustrationAmplitude = Vector2.Lerp(_illustrationParallax, _aimingIllustrationParallax, _aimingAmount);
            Vector2 _backgroundAmplitude = Vector2.Lerp(_backgroundParallax, _aimingBackgroundParallax, _aimingAmount);

            _illustration.rectTransform.localScale = Vector3.one * IllustrationScale;
            _illustration.rectTransform.anchoredPosition = IllustrationCenter + Vector2.Scale(_parallax, _illustrationAmplitude);
            _outline.PlaceSubject(_illustration.rectTransform.anchoredPosition, _illustration.rectTransform.sizeDelta * IllustrationScale);

            Vector2 _backgroundOffset = Vector2.Scale(_parallax, _backgroundAmplitude);
            _illustrationBackground.rectTransform.anchoredPosition = _backgroundOffset;
            _aimingBackground.rectTransform.anchoredPosition = _aimingBackgroundPosition + _backgroundOffset;
        }

        private void SetWindowShrink(float _shrink)
        {
            _windowShrink = _shrink;
            _lowerSection.offsetMax = new Vector2(_lowerSection.offsetMax.x, _shrink);

            foreach (Image _image in _upperFrameImages)
                _image.fillAmount = 1f - _shrink / _image.rectTransform.rect.height;

            float _aimingAmount = _shrink / _aimingWindowShrink;
            _aimingFrameGroup.alpha = Mathf.InverseLerp(0f, 0.3f, _aimingAmount);

            foreach (CanvasGroup _group in _upperFrameGroups)
                _group.alpha = 1f - Mathf.InverseLerp(0.2f, 0.6f, _aimingAmount);

            ApplyParallax();
        }

        public void AimTowardThisFrame(Vector2 _normalizedOffset)
        {
            _aimOffset = _normalizedOffset;
        }

        private TypeLook GetTypeLook(CardType _type)
        {
            int _index = Array.FindIndex(_typeLooks, _look => _look.type == _type);

            if (_index < 0)
                throw new ArgumentOutOfRangeException(nameof(_type), _type, "This card type has no look.");

            return _typeLooks[_index];
        }

        private RarityLook GetRarityLook(CardRarity _rarity)
        {
            int _index = Array.FindIndex(_rarityLooks, _look => _look.rarity == _rarity);

            if (_index < 0)
                throw new ArgumentOutOfRangeException(nameof(_rarity), _rarity, "This card rarity has no look.");

            return _rarityLooks[_index];
        }

        public float GetHeight(CardForm _cardForm)
        {
            return _cardForm switch
            {
                CardForm.Full => _fullHeight,
                CardForm.Compact => _compactHeight,
                CardForm.Aiming => _fullHeight - _aimingWindowShrink,
                _ => throw new ArgumentOutOfRangeException(nameof(_cardForm), _cardForm, "This card form has no height.")
            };
        }

        public void SetForm(CardForm _newForm, float _duration)
        {
            float _height = GetHeight(_newForm);

            if (_newForm == _form && Mathf.Approximately(_height, _targetHeight) && _duration > 0f)
                return;

            _form = _newForm;
            _targetingLine.SetHoverable(_newForm == CardForm.Full);
            _targetHeight = _height;
            _formTween?.Kill();

            Vector2 _size = new Vector2(_rectTransform.sizeDelta.x, _height);
            float _descriptionAlpha = _newForm == CardForm.Compact ? 0f : 1f;
            float _targetShrink = _newForm == CardForm.Aiming ? _aimingWindowShrink : 0f;

            if (_duration <= 0f)
            {
                _rectTransform.sizeDelta = _size;
                SetWindowShrink(_targetShrink);
                _descriptionGroup.alpha = _descriptionAlpha;
                _badgesGroup.alpha = 1f - _descriptionAlpha;
                return;
            }

            _formTween = DOTween.Sequence()
                .Join(_rectTransform.DOSizeDelta(_size, _duration).SetEase(Ease.OutCubic))
                .Join(DOVirtual.Float(_windowShrink, _targetShrink, _duration, SetWindowShrink).SetEase(Ease.OutCubic))
                .Join(_descriptionGroup.DOFade(_descriptionAlpha, _descriptionAlpha > 0f ? _duration : _duration * 0.5f))
                .Join(_badgesGroup.DOFade(1f - _descriptionAlpha, _duration));
        }

        private void RefreshBadges()
        {
            int _shownCount = 0;

            foreach (CardAction _action in _displayedCard.Actions)
            {
                if (!_showBadges || _shownCount == _badges.Length)
                    break;

                if (!TryGetBadge(_action, out Sprite _icon, out string _value))
                    continue;

                ValueBadge _badge = _badges[_shownCount++];
                _badge.root.SetActive(true);
                _badge.icon.sprite = _icon;
                _badge.label.text = _value;
                _badge.label.gameObject.SetActive(_value.Length > 0);
            }

            for (int _i = _shownCount; _i < _badges.Length; _i++)
                _badges[_i].root.SetActive(false);
        }

        private bool TryGetBadge(CardAction _action, out Sprite _icon, out string _value)
        {
            _icon = null;
            _value = string.Empty;

            switch (_action)
            {
                case DealDamageCardAction _damage when !_damage.TargetsCaster:
                    _icon = _damageIcon;
                    _value = BuildBadgeAmount(_action);
                    return true;

                case GainBlockCardAction:
                    _icon = _blockIcon;
                    _value = BuildBadgeAmount(_action);
                    return true;

                case ApplyEffectCardAction _effect:
                    _icon = _effect.Effect.Icon;
                    _value = _effect.UsesAmount ? BuildBadgeAmount(_action) : string.Empty;
                    return true;

                case GainActionResourceCardAction _resource:
                    _icon = _resource.Resource.BadgeFace;
                    _value = "+" + BuildBadgeAmount(_action);
                    return true;

                default:
                    return false;
            }
        }

        private string BuildBadgeAmount(CardAction _action)
        {
            return _amountPreviews.TryGetValue(_action, out CardAmountPreview _preview)
                ? BuildPreviewedAmount(_preview)
                : FormatValue(_action.DescriptionValues[0]);
        }

        public void RefreshAmounts(CardTargets _targets)
        {
            AmountsCaster = _targets.Caster;

            if (_isUpgradePreviewed)
                return;

            if (RefreshAmountPreviews(Instance.Actions, _targets, CardTargets.None(_targets.Caster), Instance.Type == CardType.Attack))
            {
                _descriptionText.SetText(BuildDescription(), true);
                RefreshBadges();
            }
        }

        private bool RefreshAmountPreviews(IReadOnlyList<CardAction> _actions, CardTargets _targets, CardTargets _triggeredTargets, bool _isAttack)
        {
            bool _hasChanged = false;

            foreach (CardAction _action in _actions)
            {
                _hasChanged |= _action.IsConditional
                    ? RefreshAmountPreviews(_action.NestedActions, _targets, _triggeredTargets, _isAttack)
                    : RefreshAmountPreviews(_action.NestedActions, _triggeredTargets, _triggeredTargets, false);

                CardAmountPreview? _preview = _action.PreviewFirstDescriptionValue(_targets, _isAttack);

                if (!_preview.HasValue)
                    continue;

                if (_amountPreviews.TryGetValue(_action, out CardAmountPreview _shown) && _shown.CurrentAmount == _preview.Value.CurrentAmount)
                    continue;

                _amountPreviews[_action] = _preview.Value;
                _hasChanged = true;
            }

            return _hasChanged;
        }

        public void SetBlocksRaycasts(bool _blocksRaycasts)
        {
            _canvasGroup.blocksRaycasts = _blocksRaycasts;
        }

        public void SetHotkey(string _hotkey)
        {
            _hotkeyLabel.text = _hotkey;
            _hotkeyLabel.gameObject.SetActive(!string.IsNullOrEmpty(_hotkey));
        }

        public void SetPlayable(bool _isPlayable)
        {
            _outline.SetGlowing(_isPlayable);
        }

        public void SetAffordable(bool _isAffordable)
        {
            if (!_isAffordable)
                _costBadge.NumberLabel.color = _unaffordableCostColor;
            else
                _costBadge.NumberLabel.color = Instance.Cost < Instance.BaseCost ? _increasedAmountColor : _affordableCostColor;
        }

        public void SetSelectable(bool _isSelectable)
        {
            _unselectableShade.SetActive(!_isSelectable);
            _illustration.color = _isSelectable ? Color.white : _unselectableIllustrationColor;

            foreach (ValueBadge _badge in _badges)
                _badge.group.alpha = _isSelectable ? 1f : _unselectableBadgeAlpha;

            _targetingLine.SetSelectable(_isSelectable);
        }

        public void Punch()
        {
            _punchTween?.Kill(true);
            _punchTween = _front.transform.DOPunchScale(Vector3.one * _changePunchScale, _changePunchDuration, 4, 0.5f);
        }

        public void SetFaceUp(bool _isFaceUp)
        {
            IsFaceUp = _isFaceUp;
            _front.SetActive(_isFaceUp);
            _back.SetActive(!_isFaceUp);
        }

        public void SnapTo(Vector2 _anchoredPosition, float _angle, float _scale)
        {
            _motionTween?.Kill();
            _flipPivot.localScale = Vector3.one;
            _rectTransform.anchoredPosition = _anchoredPosition;
            _rectTransform.localRotation = Quaternion.Euler(0f, 0f, _angle);
            _rectTransform.localScale = Vector3.one * _scale;
        }

        public void MoveTo(Vector2 _anchoredPosition, float _angle, float _scale, float _duration)
        {
            _motionTween?.Kill();
            _flipPivot.localScale = Vector3.one;

            _motionTween = DOTween.Sequence()
                .Join(_rectTransform.DOAnchorPos(_anchoredPosition, _duration))
                .Join(_rectTransform.DOLocalRotate(new Vector3(0f, 0f, _angle), _duration))
                .Join(_rectTransform.DOScale(_scale, _duration))
                .SetEase(Ease.OutCubic);
        }

        public void FlyTo(Vector2 _anchoredPosition, float _endAngle, float _endScale, float _duration, float _startTime, Action _onComplete)
        {
            _motionTween?.Kill();
            _flipPivot.localScale = Vector3.one;

            _motionTween = DOTween.Sequence()
                .Insert(0f, _rectTransform.DOAnchorPos(_anchoredPosition, _duration).SetEase(Ease.OutQuad))
                .Insert(0f, _rectTransform.DOScale(_endScale, _duration).SetEase(Ease.OutQuad))
                .Insert(0f, _rectTransform.DOLocalRotate(new Vector3(0f, 0f, _endAngle), _duration).SetEase(Ease.OutQuad))
                .SetDelay(Mathf.Max(0f, _startTime - Time.time))
                .OnComplete(() => _onComplete?.Invoke());
        }

        public void FlyAlongArcTo(Vector2 _anchoredPosition, float _inFlightScale, float _arcHeightRatio, float _duration, float _startTime, Action _onComplete)
        {
            _motionTween?.Kill();
            _flipPivot.localScale = Vector3.one;

            Vector2 _startPosition = _rectTransform.anchoredPosition;
            Vector2 _controlPoint = ComputeArcControlPoint(_startPosition, _anchoredPosition, _arcHeightRatio);
            float _startScale = _rectTransform.localScale.x;

            _motionTween = DOTween.Sequence()
                .Insert(0f, DOVirtual.Float(0f, 1f, _duration, _progress => PlaceAlongArc(_startPosition, _controlPoint, _anchoredPosition, _startScale, _inFlightScale, _progress)).SetEase(Ease.InOutSine));

            if (IsFaceUp)
                InsertFlipToFaceDown(_motionTween, _duration * _flipPortionOfFlight * 0.5f);

            _motionTween
                .SetDelay(Mathf.Max(0f, _startTime - Time.time))
                .OnStart(() =>
                {
                    _startPosition = _rectTransform.anchoredPosition;
                    _startScale = _rectTransform.localScale.x;
                    _controlPoint = ComputeArcControlPoint(_startPosition, _anchoredPosition, _arcHeightRatio);
                })
                .OnComplete(() => _onComplete?.Invoke());
        }

        private void PlaceAlongArc(Vector2 _start, Vector2 _control, Vector2 _end, float _startScale, float _inFlightScale, float _progress)
        {
            float _inverse = 1f - _progress;
            Vector2 _position = _inverse * _inverse * _start + 2f * _inverse * _progress * _control + _progress * _progress * _end;
            Vector2 _tangent = 2f * _inverse * (_control - _start) + 2f * _progress * (_end - _control);

            float _shrinkProgress = Mathf.Clamp01(_progress / _shrinkPortionOfFlight);
            float _scale = Mathf.Lerp(_startScale, _inFlightScale, 1f - (1f - _shrinkProgress) * (1f - _shrinkProgress));

            _rectTransform.anchoredPosition = _position;
            _rectTransform.localScale = Vector3.one * _scale;

            if (_tangent.sqrMagnitude > 0.01f)
                _rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_tangent.y, _tangent.x) * Mathf.Rad2Deg - 90f);
        }

        private static Vector2 ComputeArcControlPoint(Vector2 _start, Vector2 _end, float _arcHeightRatio)
        {
            float _distance = Vector2.Distance(_start, _end);
            return new Vector2(Mathf.Lerp(_start.x, _end.x, 0.35f), Mathf.Max(_start.y, _end.y) + _distance * _arcHeightRatio);
        }

        public void OnPointerEnter(PointerEventData _eventData)
        {
            onHoverChanged?.Invoke(this, true);
        }

        public void OnPointerExit(PointerEventData _eventData)
        {
            _pointerOffset = Vector2.zero;
            onHoverChanged?.Invoke(this, false);
        }

        public void OnPointerMove(PointerEventData _eventData)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rectTransform, _eventData.position, _eventData.enterEventCamera, out Vector2 _localPoint))
                return;

            Rect _rect = _rectTransform.rect;
            _pointerOffset = new Vector2(
                Mathf.Clamp((_localPoint.x - _rect.center.x) / (_rect.width * 0.5f), -1f, 1f),
                Mathf.Clamp((_localPoint.y - _rect.center.y) / (_rect.height * 0.5f), -1f, 1f));
        }

        public void OnPointerDown(PointerEventData _eventData)
        {
            if (_eventData.button == PointerEventData.InputButton.Left)
                onPressed?.Invoke(this);
        }

        public void OnPointerClick(PointerEventData _eventData)
        {
            if (_eventData.button == PointerEventData.InputButton.Left)
                onClicked?.Invoke(this);
        }

        private void OnDisable()
        {
            _motionTween?.Kill();
            _formTween?.Kill();
            _punchTween?.Kill(true);
        }

        private void InsertFlipToFaceDown(Sequence _sequence, float _halfFlipDuration)
        {
            _sequence.Insert(0f, _flipPivot.DOScaleX(0f, _halfFlipDuration).SetEase(Ease.InQuad));
            _sequence.InsertCallback(_halfFlipDuration, () => SetFaceUp(false));
            _sequence.Insert(_halfFlipDuration, _flipPivot.DOScaleX(1f, _halfFlipDuration).SetEase(Ease.OutQuad));
        }

        private string BuildTitle()
        {
            return _displayedCard.IsUpgraded ? Config.Title + BuildUpgradedTitleSuffix() : Config.Title;
        }

        private string BuildUpgradedTitleSuffix()
        {
            return _highlightUpgradeDifferences ? Colorize(UPGRADED_TITLE_SUFFIX, _upgradedTitleSuffixColor) : UPGRADED_TITLE_SUFFIX;
        }

        private string BuildDescription()
        {
            List<string> _lines = CardText.BuildLines(_displayedCard.Actions, Config.GetActions(false), false, BuildActionLine, HighlightIfChanged);

            if (Instance.IsRetainedThisTurn)
                _lines.Add(RETAIN_KEYWORD);

            if (_displayedCard.Exhausts && !_displayedCard.IsPower)
                _lines.Add(Config.GetExhausts(false) ? EXHAUST_KEYWORD : Highlight(EXHAUST_KEYWORD));

            return string.Join("\n", _lines);
        }

        private string BuildPreviewedActionLine(CardAction _action, CardAmountPreview _preview, bool _isClause)
        {
            object[] _values = _action.DescriptionValues;
            _values[0] = BuildPreviewedAmount(_preview);
            return CardText.FormatAction(_action, _values, _isClause);
        }

        private string BuildPreviewedAmount(CardAmountPreview _preview)
        {
            string _amount = FormatValue(_preview.CurrentAmount);

            if (_preview.CurrentAmount > _preview.BaseAmount)
                return Colorize(_amount, _increasedAmountColor);

            return _preview.CurrentAmount < _preview.BaseAmount ? Colorize(_amount, _decreasedAmountColor) : _amount;
        }

        private string BuildActionLine(CardAction _action, CardAction _comparedAction, bool _isClause)
        {
            if (_amountPreviews.TryGetValue(_action, out CardAmountPreview _preview))
                return BuildPreviewedActionLine(_action, _preview, _isClause);

            object[] _values = _action.DescriptionValues;
            bool _isSameKindOfAction = _comparedAction != null && _comparedAction.GetType() == _action.GetType() && _comparedAction.DescriptionFormat == _action.DescriptionFormat;

            if (!_isSameKindOfAction)
                return Highlight(CardText.FormatAction(_action, _values, _isClause));

            object[] _comparedValues = _comparedAction.DescriptionValues;
            object[] _displayedValues = new object[_values.Length];
            for (int i = 0; i < _values.Length; i++)
                _displayedValues[i] = HighlightIfChanged(FormatValue(_values[i]), FormatValue(_comparedValues[i]));

            return CardText.FormatAction(_action, _displayedValues, _isClause);
        }

        private string HighlightIfChanged(string _displayedText, string _comparedText)
        {
            return _displayedText == _comparedText ? _displayedText : Highlight(_displayedText);
        }

        private string Highlight(string _text)
        {
            if (!_highlightUpgradeDifferences)
                return _text;

            return Colorize(_text, _upgradeHighlightColor);
        }

        private static string Colorize(string _text, Color _color)
        {
            return $"<color=#{ColorUtility.ToHtmlStringRGBA(_color)}>{_text}</color>";
        }

        private static string FormatValue(object _value)
        {
            return Convert.ToString(_value, CultureInfo.InvariantCulture);
        }

        [Button]
        private void DebugInitialize(CardConfig _config, bool _isUpgraded, bool _highlightDifferences)
        {
            Initialize(new CardInstance(_config, _isUpgraded), _highlightDifferences);
        }
    }
}
