using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards;
using Deckbuilder.Effects;
using Deckbuilder.Text;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class EntityHUD : MonoBehaviour
{
    [Serializable]
    private class HealthDisplay
    {
        [Required] public GenericGauge gauge;
        [Required] public Graphic blockFrame;
        [Required] public RectTransform blockBadge;
        [Required] public TMP_Text blockLabel;
        [Required, Tooltip("The health value written above the bar's left end.")] public RectTransform healthLabel;
    }

    private class MorphingPiece
    {
        public Transform compact;
        public RectTransform detailed;
        public RectTransform compactSizeReference;
        public RectTransform detailedSizeReference;
        public Vector3 restPosition;
        public Vector3 restScale;
        public Vector3 startPosition;
        public Vector3 startScale;
    }

    [Serializable]
    private class IntentDisplay
    {
        [Required] public GameObject root;
        [Required] public Image icon;
        [Required] public TMP_Text valueLabel;
    }

    [SerializeField, Required] private CanvasGroup _canvasGroup;
    [SerializeField, Required] private CanvasGroup _compactGroup;
    [SerializeField, Required] private CanvasGroup _detailedGroup;
    [SerializeField, Required, Tooltip("The detailed health bar and its badges, hidden while the compact bar morphs onto it.")] private CanvasGroup _detailedHealthRowGroup;
    [SerializeField, Required] private RectTransform _compactBar;
    [SerializeField, Required, Tooltip("The black border of the compact health bar.")] private Graphic _compactBarBorder;
    [SerializeField, Required, Tooltip("Drawn behind everything while the HUD morphs: grows from the compact bar's border into the detailed panel's background, and back.")] private Graphic _morphFrame;
    [SerializeField, Required] private Graphic _detailedBackground;
    [SerializeField, Required] private CanvasGroup _detailedBackgroundGroup;
    [SerializeField, Required, Tooltip("The detailed intent, hidden while the compact intent morphs onto it.")] private CanvasGroup _detailedIntentGroup;
    [SerializeField, Required] private RectTransform _detailedBar;
    [SerializeField, Required, Tooltip("Sized from the health label's gap so the panel hugs the label.")] private LayoutElement _detailedHealthRow;
    [SerializeField, Required, Tooltip("The compact bar's health label, shown only while it morphs, so the value travels with the bar.")] private CanvasGroup _compactHealthLabelGroup;
    [SerializeField, Required] private RectTransform _detailedPanel;
    [SerializeField, Required, Tooltip("The intent, skull and outcome text stacked above the panel. With the status effects, it rides the top edge of the morph frame.")] private RectTransform _detailedAbove;
    [SerializeField] private HealthDisplay _compactHealth = new HealthDisplay();
    [SerializeField] private HealthDisplay _detailedHealth = new HealthDisplay();
    [SerializeField] private IntentDisplay _compactIntent = new IntentDisplay();
    [SerializeField] private IntentDisplay _detailedIntent = new IntentDisplay();
    [SerializeField, Required, Tooltip("The unit's name, at the top of the detailed panel.")] private TMP_Text _nameLabel;
    [SerializeField, Required] private RectTransform _statusEffectContainer;
    [SerializeField, Required] private StatusEffectDisplay _statusEffectDisplayPrefab;
    [SerializeField, Required] private StatusEffectDisplay _triggeredEffectDisplayPrefab;
    [SerializeField, Required] private GameObject _lethalIcon;
    [SerializeField, Required, Tooltip("The previewed damage written over the unit's body, with its glow.")] private RectTransform _bodyDamage;
    [SerializeField, Required] private TMP_Text _bodyDamageLabel;
    [SerializeField, Required] private AccentText _outcomePreviewText;
    [SerializeField] private Color _outcomeHealColor = new Color(0.36f, 0.9f, 0.36f);
    [SerializeField] private Color _valueColor = Color.white;
    [SerializeField] private Color _previewIncreaseColor = new Color(0.36f, 0.9f, 0.36f);
    [SerializeField] private Color _previewDecreaseColor = new Color(1f, 0.28f, 0.22f);
    [SerializeField, Range(0f, 1f), Tooltip("Opacity of the blue frame around the health bar while a preview shows the block broken.")] private float _brokenBlockFrameAlpha = 0.25f;
    [SerializeField] private float _fadeInDuration = 0.2f;
    [SerializeField, Tooltip("How long the compact health bar takes to morph into the detailed one, and back.")] private float _morphDuration = 0.2f;
    [SerializeField, Range(0f, 1f), Tooltip("End of the opening morph during which the compact bar, block and intent cross-fade into the detailed ones, as a part of the morph. Closing swaps them at once.")] private float _barCrossfadePortion = 0.3f;
    [SerializeField, Tooltip("Gap between the top of the health bar and its label, without block.")] private float _healthLabelGap = 1f;
    [SerializeField, Tooltip("Gap between the top of the health bar and its label while the block frame and badge show.")] private float _healthLabelGapWithBlock = 7f;
    [SerializeField, Tooltip("How fast the HUD slides to the height that keeps it clear of the HUDs below it.")] private float _liftSharpness = 14f;
    [SerializeField] private float _blockGainPunch = 0.35f;
    [SerializeField] private float _blockGainPunchDuration = 0.3f;

    private readonly Dictionary<(EffectConfig effect, int turnsBeforeStart), StatusEffectDisplay> _effectDisplays = new Dictionary<(EffectConfig effect, int turnsBeforeStart), StatusEffectDisplay>();
    private readonly StringBuilder _outcomePreviewBuilder = new StringBuilder();
    private readonly List<(EffectConfig effect, int turnsBeforeStart)> _unusedEffectDisplays = new List<(EffectConfig effect, int turnsBeforeStart)>();
    private readonly Vector3[] _corners = new Vector3[4];
    private Vector2 _compactBarRestPosition;
    private Vector2 _compactBarRestSize;
    private MorphingPiece[] _morphingPieces;
    private float _riderOffset;
    private Vector2 _effectsRestPosition;
    private Vector2 _effectsPlacedPosition;
    private Vector2 _aboveRestPosition;
    private Vector2 _nameRestPosition;
    private Vector2 _namePlacedPosition;
    private Vector2 _abovePlacedPosition;
    private Vector2 _barStartPosition;
    private Vector2 _barStartSize;
    private Vector2 _frameStartPosition;
    private Vector2 _frameStartSize;
    private Color _frameStartColor;
    private Vector2 _morphFrameRestPosition;
    private Vector2 _morphFrameRestSize;
    private string _shownOutcomePreview = string.Empty;
    private Transform _target;
    private Transform _body;
    private Tween _fadeTween;
    private Sequence _detailTween;
    private int _block;
    private bool _isPreviewing;
    private bool _isVisible;
    private Vector2 _anchorScreenPosition;
    private Vector2 _offset;
    private Vector2 _targetOffset;

    public bool IsHovered { get; set; }
    public bool IsDetailed { get; private set; }
    public float Depth { get; private set; }
    public bool IsVisible => _isVisible;
    public Vector2 AnchorScreenPosition => _anchorScreenPosition;
    public RectTransform BodyDamage => _bodyDamage;

    private void Reset()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Awake()
    {
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.interactable = false;
        _compactGroup.alpha = 1f;
        _detailedGroup.alpha = 0f;
        _detailedHealthRowGroup.alpha = 0f;
        _detailedIntentGroup.alpha = 0f;
        _detailedBackgroundGroup.alpha = 0f;
        _compactHealthLabelGroup.alpha = 0f;
        _morphFrame.enabled = false;
        _effectsRestPosition = _effectsPlacedPosition = _statusEffectContainer.anchoredPosition;
        _aboveRestPosition = _abovePlacedPosition = _detailedAbove.anchoredPosition;
        _nameRestPosition = _namePlacedPosition = _nameLabel.rectTransform.anchoredPosition;
        _compactBarRestPosition = _compactBar.anchoredPosition;
        _compactBarRestSize = _compactBar.sizeDelta;
        _morphingPieces = new[]
        {
            CreateMorphingPiece(_compactIntent.root.transform, _detailedIntent.root.transform, _compactIntent.icon.rectTransform, _detailedIntent.icon.rectTransform),
            CreateMorphingPiece(_compactHealth.blockBadge, _detailedHealth.blockBadge, _compactHealth.blockBadge, _detailedHealth.blockBadge),
        };
        GetRectIn(_compactBarBorder.rectTransform, _morphFrame.rectTransform.parent, out _morphFrameRestPosition, out _morphFrameRestSize);
        _compactHealth.blockFrame.color = GameConfig.Instance.uiSettings.shieldColor;
        _detailedHealth.blockFrame.color = GameConfig.Instance.uiSettings.shieldColor;
        _outcomePreviewText.SetText(string.Empty, true);
        _lethalIcon.SetActive(false);
        _bodyDamage.gameObject.SetActive(false);
        _statusEffectContainer.gameObject.SetActive(false);
        HideIntent();
    }

    private void OnEnable()
    {
        Canvas.willRenderCanvases += PlaceRiders;
    }

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= PlaceRiders;
    }

    private void OnDestroy()
    {
        _fadeTween?.Kill();
        _detailTween?.Kill();
        DOTween.Kill(_compactHealth.blockBadge);
        DOTween.Kill(_detailedHealth.blockBadge);

        if (_bodyDamage != null)
            Destroy(_bodyDamage.gameObject);
    }

    public void Setup(Transform target, Transform body, string displayName, float currentHealth, float maxHealth, int block)
    {
        _target = target;
        _body = body;
        SetDisplayName(displayName);
        ApplyBlock(block, animate: false);
        _compactHealth.gauge.Setup(currentHealth, maxHealth);
        _detailedHealth.gauge.Setup(currentHealth, maxHealth);
        FollowTarget();
    }

    public void SetDisplayName(string displayName)
    {
        _nameLabel.text = displayName;
        _nameLabel.gameObject.SetActive(displayName.Length > 0);
    }

    public Rect GetContentBoundsAroundAnchor()
    {
        bool hasBounds = false;
        Rect bounds = default;

        if (_morphFrame.enabled)
            Encapsulate(_morphFrame.rectTransform, ref bounds, ref hasBounds);
        else if (IsDetailed)
            Encapsulate(_detailedBackground.rectTransform, ref bounds, ref hasBounds);
        else
            Encapsulate(_compactBar, ref bounds, ref hasBounds);

        if (IsDetailed)
            Encapsulate(_detailedAbove, ref bounds, ref hasBounds);
        else if (_compactIntent.root.activeSelf)
            Encapsulate((RectTransform)_compactIntent.root.transform, ref bounds, ref hasBounds);

        bounds.position -= (Vector2)transform.position;
        return bounds;
    }

    public bool TryGetBodyDamageBounds(out Rect bounds)
    {
        bounds = default;

        if (!_bodyDamage.gameObject.activeInHierarchy)
            return false;

        Bounds textBounds = _bodyDamageLabel.textBounds;
        Vector2 min = _bodyDamageLabel.transform.TransformPoint(textBounds.min);
        Vector2 max = _bodyDamageLabel.transform.TransformPoint(textBounds.max);
        bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return true;
    }

    public void SetTargetOffset(Vector2 offset)
    {
        _targetOffset = offset;
    }

    private void Encapsulate(RectTransform rect, ref Rect bounds, ref bool hasBounds)
    {
        rect.GetWorldCorners(_corners);
        Rect rectBounds = Rect.MinMaxRect(_corners[0].x, _corners[0].y, _corners[2].x, _corners[2].y);

        if (!hasBounds)
        {
            bounds = rectBounds;
            hasBounds = true;
            return;
        }

        bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, rectBounds.xMin), Mathf.Min(bounds.yMin, rectBounds.yMin), Mathf.Max(bounds.xMax, rectBounds.xMax), Mathf.Max(bounds.yMax, rectBounds.yMax));
    }

    public void SetHealth(float currentHealth, float maxHealth, bool showFeedback)
    {
        _compactHealth.gauge.SetValue(currentHealth, maxHealth, instant: false, showChunks: showFeedback);
        _detailedHealth.gauge.SetValue(currentHealth, maxHealth, instant: false, showChunks: showFeedback);
    }

    public void SetBlock(int block)
    {
        ApplyBlock(block, animate: true);
    }

    public void SetEffects(List<ShownEffect> shownEffects)
    {
        foreach (StatusEffectDisplay display in _effectDisplays.Values)
            display.CurrentStacks = 0;

        foreach (ShownEffect shown in shownEffects)
            GetOrCreateEffectDisplay(shown.Effect, shown.TurnsBeforeStart).CurrentStacks = shown.Amount;

        RefreshEffectDisplays();
    }

    public void ShowIntent(Sprite icon, string value)
    {
        ShowIntent(_compactIntent, icon, value);
        ShowIntent(_detailedIntent, icon, value);
    }

    public void HideIntent()
    {
        _compactIntent.root.SetActive(false);
        _detailedIntent.root.SetActive(false);
    }

    public void SetVisible(bool _visible, bool _instant)
    {
        if (_visible == _isVisible && !_instant)
            return;

        _isVisible = _visible;
        _fadeTween?.Kill();

        if (_instant)
            _canvasGroup.alpha = _visible ? 1f : 0f;
        else
            _fadeTween = _canvasGroup.DOFade(_visible ? 1f : 0f, _fadeInDuration);
    }

    public void SetDetailed(bool detailed)
    {
        if (detailed == IsDetailed)
            return;

        IsDetailed = detailed;
        _detailTween?.Kill();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_detailedPanel);

        RectTransform frame = _morphFrame.rectTransform;

        if (!_morphFrame.enabled)
        {
            GetRectIn(_detailedBackground.rectTransform, frame.parent, out Vector2 backgroundPosition, out Vector2 backgroundSize);
            frame.localPosition = detailed ? _morphFrameRestPosition : backgroundPosition;
            frame.sizeDelta = detailed ? _morphFrameRestSize : backgroundSize;
            _morphFrame.color = detailed ? _compactBarBorder.color : _detailedBackground.color;
            _morphFrame.enabled = true;
            _detailedBackgroundGroup.alpha = 0f;
        }

        _barStartPosition = _compactBar.anchoredPosition;
        _barStartSize = _compactBar.sizeDelta;
        _frameStartPosition = frame.localPosition;
        _frameStartSize = frame.sizeDelta;
        _frameStartColor = _morphFrame.color;

        foreach (MorphingPiece piece in _morphingPieces)
        {
            piece.startPosition = piece.compact.localPosition;
            piece.startScale = piece.compact.localScale;
        }

        float crossfadeDuration = _morphDuration * _barCrossfadePortion;
        float crossfadeStart = _morphDuration - crossfadeDuration;

        _detailTween = DOTween.Sequence()
            .Join(DOVirtual.Float(0f, 1f, _morphDuration, ApplyMorph).SetEase(Ease.OutCubic));

        if (detailed)
        {
            _detailTween
                .Join(_detailedGroup.DOFade(1f, _morphDuration).SetEase(Ease.OutSine))
                .Join(_compactHealthLabelGroup.DOFade(1f, _morphDuration).SetEase(Ease.InQuad))
                .Insert(crossfadeStart, _detailedHealthRowGroup.DOFade(1f, crossfadeDuration))
                .Insert(crossfadeStart, _detailedIntentGroup.DOFade(1f, crossfadeDuration))
                .Insert(crossfadeStart, _compactGroup.DOFade(0f, crossfadeDuration))
                .AppendCallback(() =>
                {
                    _detailedBackgroundGroup.alpha = 1f;
                    _morphFrame.enabled = false;
                    _riderOffset = 0f;
                });
        }
        else
        {
            float fadeOutDuration = _morphDuration * 0.5f;
            _compactGroup.alpha = 1f;
            _detailedHealthRowGroup.alpha = 0f;
            _detailedIntentGroup.alpha = 0f;
            _detailTween
                .Join(_detailedGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.OutQuad))
                .Join(_compactHealthLabelGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.OutQuad))
                .AppendCallback(() =>
                {
                    _morphFrame.enabled = false;
                    _riderOffset = 0f;
                });
        }
    }

    private void ApplyMorph(float progress)
    {
        RectTransform frame = _morphFrame.rectTransform;
        Vector2 barPosition = _compactBarRestPosition;
        Vector2 barSize = _compactBarRestSize;
        Vector2 framePosition = _morphFrameRestPosition;
        Vector2 frameSize = _morphFrameRestSize;
        Color frameColor = _compactBarBorder.color;

        if (IsDetailed)
        {
            GetDetailedBarRectInCompactSpace(out barPosition, out barSize);
            GetRectIn(_detailedBackground.rectTransform, frame.parent, out framePosition, out frameSize);
            frameColor = _detailedBackground.color;
        }

        _compactBar.anchoredPosition = Vector2.LerpUnclamped(_barStartPosition, barPosition, progress);
        _compactBar.sizeDelta = Vector2.LerpUnclamped(_barStartSize, barSize, progress);
        frame.localPosition = Vector2.LerpUnclamped(_frameStartPosition, framePosition, progress);
        frame.sizeDelta = Vector2.LerpUnclamped(_frameStartSize, frameSize, progress);
        _morphFrame.color = Color.LerpUnclamped(_frameStartColor, frameColor, progress);

        foreach (MorphingPiece piece in _morphingPieces)
        {
            Vector3 piecePosition = piece.restPosition;
            Vector3 pieceScale = piece.restScale;

            if (IsDetailed && piece.detailed.gameObject.activeSelf)
            {
                piecePosition = GetCenterWithoutRiderOffset(piece.detailed, piece.compact.parent);
                pieceScale = piece.restScale * (piece.detailedSizeReference.rect.height / piece.compactSizeReference.rect.height);
            }

            piece.compact.localPosition = Vector3.LerpUnclamped(piece.startPosition, piecePosition, progress);
            piece.compact.localScale = Vector3.LerpUnclamped(piece.startScale, pieceScale, progress);
        }

        _riderOffset = GetFrameTopOffset();
    }

    private void GetDetailedBarRectInCompactSpace(out Vector2 anchoredPosition, out Vector2 size)
    {
        _detailedBar.GetWorldCorners(_corners);

        Transform compactSpace = _compactBar.parent;
        Vector2 min = compactSpace.InverseTransformPoint(_corners[0]);
        Vector2 max = compactSpace.InverseTransformPoint(_corners[2]);
        size = max - min;

        RectTransform compactParent = (RectTransform)compactSpace;
        Vector2 anchorReference = compactParent.rect.min + Vector2.Scale(compactParent.rect.size, _compactBar.anchorMin);
        anchoredPosition = min + Vector2.Scale(size, _compactBar.pivot) - anchorReference;
    }

    private Vector3 GetCenterWithoutRiderOffset(RectTransform source, Transform space)
    {
        source.GetWorldCorners(_corners);
        Vector3 center = (_corners[0] + _corners[2]) * 0.5f;

        if (source.IsChildOf(_detailedAbove))
        {
            Vector3 panelCenter = _detailedPanel.InverseTransformPoint(center);
            panelCenter.y -= _detailedAbove.anchoredPosition.y - _aboveRestPosition.y;
            center = _detailedPanel.TransformPoint(panelCenter);
        }

        Vector3 localCenter = space.InverseTransformPoint(center);
        localCenter.z = 0f;
        return localCenter;
    }

    private float GetFrameTopOffset()
    {
        _morphFrame.rectTransform.GetWorldCorners(_corners);
        float frameTop = _detailedPanel.InverseTransformPoint(_corners[1]).y;
        _detailedBackground.rectTransform.GetWorldCorners(_corners);
        float backgroundTop = _detailedPanel.InverseTransformPoint(_corners[1]).y;
        return frameTop - backgroundTop;
    }

    private void PlaceRiders()
    {
        PlaceRider(_statusEffectContainer, ref _effectsRestPosition, ref _effectsPlacedPosition);
        PlaceRider(_detailedAbove, ref _aboveRestPosition, ref _abovePlacedPosition);
        PlaceRider(_nameLabel.rectTransform, ref _nameRestPosition, ref _namePlacedPosition);
    }

    private void PlaceRider(RectTransform rider, ref Vector2 restPosition, ref Vector2 placedPosition)
    {
        if (rider.anchoredPosition != placedPosition)
            restPosition = rider.anchoredPosition;

        placedPosition = restPosition + new Vector2(0f, _riderOffset);
        rider.anchoredPosition = placedPosition;
    }

    private MorphingPiece CreateMorphingPiece(Transform compact, Transform detailed, RectTransform compactSizeReference, RectTransform detailedSizeReference)
    {
        return new MorphingPiece
        {
            compact = compact,
            detailed = (RectTransform)detailed,
            compactSizeReference = compactSizeReference,
            detailedSizeReference = detailedSizeReference,
            restPosition = compact.localPosition,
            restScale = compact.localScale,
        };
    }

    private void GetRectIn(RectTransform source, Transform space, out Vector2 center, out Vector2 size)
    {
        source.GetWorldCorners(_corners);
        Vector2 min = space.InverseTransformPoint(_corners[0]);
        Vector2 max = space.InverseTransformPoint(_corners[2]);
        center = (min + max) * 0.5f;
        size = max - min;
    }

    public void ShowOutcomePreview(UnitOutcomePreview unit)
    {
        _isPreviewing = true;
        _detailedHealth.gauge.ShowPreview(unit.Health);
        ShowBlock(unit.Block);
        ShowDamage(unit);
        _lethalIcon.SetActive(unit.IsKilled);
        PreviewEffects(unit.Effects);
        SetOutcomePreviewText(BuildOutcomePreviewText(unit));
    }

    public void HideOutcomePreview()
    {
        if (!_isPreviewing)
            return;

        _isPreviewing = false;
        _detailedHealth.gauge.HidePreview();
        ShowBlock(_block);
        _bodyDamage.gameObject.SetActive(false);
        _lethalIcon.SetActive(false);
        RefreshEffectDisplays();
        SetOutcomePreviewText(string.Empty);
    }

    private static void ShowIntent(IntentDisplay intent, Sprite icon, string value)
    {
        intent.root.SetActive(true);
        intent.icon.sprite = icon;
        intent.valueLabel.text = value;
        intent.valueLabel.gameObject.SetActive(value.Length > 0);
    }

    private void ShowDamage(UnitOutcomePreview unit)
    {
        _bodyDamage.gameObject.SetActive(unit.TakesDamage);
        _bodyDamageLabel.text = unit.HealthLost.ToString("0", CultureInfo.InvariantCulture);
        PlaceBodyDamage();
    }

    private void ShowBlock(int shownBlock)
    {
        ShowBlock(_compactHealth, shownBlock);
        ShowBlock(_detailedHealth, shownBlock);

        float rowHeight = _detailedBar.rect.height + _detailedHealth.healthLabel.anchoredPosition.y + _detailedHealth.healthLabel.rect.height;
        _detailedHealthRow.minHeight = rowHeight;
        _detailedHealthRow.preferredHeight = rowHeight;
    }

    private void ShowBlock(HealthDisplay display, int shownBlock)
    {
        bool showsBlock = _block > 0 || shownBlock > 0;
        display.blockBadge.gameObject.SetActive(showsBlock);
        display.blockFrame.gameObject.SetActive(showsBlock);
        display.healthLabel.anchoredPosition = new Vector2(display.healthLabel.anchoredPosition.x, showsBlock ? _healthLabelGapWithBlock : _healthLabelGap);
        display.blockLabel.text = shownBlock.ToString(CultureInfo.InvariantCulture);
        display.blockLabel.color = GetValueColor(shownBlock, _block);

        Color frameColor = display.blockFrame.color;
        frameColor.a = shownBlock > 0 ? 1f : _brokenBlockFrameAlpha;
        display.blockFrame.color = frameColor;
    }

    private StatusEffectDisplay GetOrCreateEffectDisplay(EffectConfig effect, int turnsBeforeStart)
    {
        if (!_effectDisplays.TryGetValue((effect, turnsBeforeStart), out StatusEffectDisplay display))
        {
            bool isWaiting = turnsBeforeStart > 0;
            display = Instantiate(effect.IsSpelledOut || isWaiting ? _triggeredEffectDisplayPrefab : _statusEffectDisplayPrefab, _statusEffectContainer);
            display.Setup(effect.Icon, effect.UsesAmount, isWaiting);
            _effectDisplays.Add((effect, turnsBeforeStart), display);
        }

        return display;
    }

    private void PreviewEffects(IReadOnlyDictionary<EffectConfig, int> previewedAmounts)
    {
        foreach (EffectConfig effect in previewedAmounts.Keys)
            GetOrCreateEffectDisplay(effect, 0);

        foreach (KeyValuePair<(EffectConfig effect, int turnsBeforeStart), StatusEffectDisplay> entry in _effectDisplays)
        {
            if (entry.Key.turnsBeforeStart > 0)
                continue;

            previewedAmounts.TryGetValue(entry.Key.effect, out int previewedAmount);
            ShowStacks(entry.Value, previewedAmount);
        }

        DestroyUnusedEffectDisplays();
    }

    private void RefreshEffectDisplays()
    {
        foreach (StatusEffectDisplay display in _effectDisplays.Values)
            ShowStacks(display, display.CurrentStacks);

        DestroyUnusedEffectDisplays();
    }

    private void ShowStacks(StatusEffectDisplay display, int shownStacks)
    {
        display.ShowStacks(shownStacks, GetValueColor(shownStacks, display.CurrentStacks));
    }

    private void DestroyUnusedEffectDisplays()
    {
        _unusedEffectDisplays.Clear();

        foreach (KeyValuePair<(EffectConfig effect, int turnsBeforeStart), StatusEffectDisplay> entry in _effectDisplays)
            if (entry.Value.CurrentStacks == 0 && entry.Value.ShownStacks == 0)
                _unusedEffectDisplays.Add(entry.Key);

        foreach ((EffectConfig effect, int turnsBeforeStart) key in _unusedEffectDisplays)
        {
            _effectDisplays.Remove(key, out StatusEffectDisplay display);
            display.transform.SetParent(null, false);
            Destroy(display.gameObject);
        }

        _statusEffectContainer.gameObject.SetActive(_effectDisplays.Count > 0);
    }

    private Color GetValueColor(int shownValue, int currentValue)
    {
        if (shownValue == currentValue)
            return _valueColor;

        return shownValue > currentValue ? _previewIncreaseColor : _previewDecreaseColor;
    }

    private void SetOutcomePreviewText(string text)
    {
        if (text == _shownOutcomePreview)
            return;

        _shownOutcomePreview = text;
        _outcomePreviewText.SetText(text, true);
        _outcomePreviewText.gameObject.SetActive(text.Length > 0);
    }

    private string BuildOutcomePreviewText(UnitOutcomePreview unit)
    {
        _outcomePreviewBuilder.Clear();

        if (unit.IsKilled)
            return string.Empty;

        if (unit.HealthGained > 0f)
            AppendOutcomeLine(FormatOutcomeAmount(unit.HealthGained), _outcomeHealColor);

        foreach (KeyValuePair<ActionResourceConfig, int> gain in unit.ResourceGains)
            if (gain.Value != 0)
                AppendOutcomeLine($"{FormatOutcomeAmount(gain.Value)} {gain.Key.DisplayName}", null);

        return _outcomePreviewBuilder.ToString();
    }

    private void AppendOutcomeLine(string line, Color? color)
    {
        if (_outcomePreviewBuilder.Length > 0)
            _outcomePreviewBuilder.Append('\n');

        _outcomePreviewBuilder.Append(color.HasValue ? $"<color=#{ColorUtility.ToHtmlStringRGB(color.Value)}>{line}</color>" : line);
    }

    private static string FormatOutcomeAmount(float amount)
    {
        return amount.ToString("+0;-0;0", CultureInfo.InvariantCulture);
    }

    private void ApplyBlock(int block, bool animate)
    {
        bool gainedBlock = block > _block;
        _block = block;

        ShowBlock(block);

        if (animate && gainedBlock)
        {
            PunchBlockBadge(_compactHealth.blockBadge);
            PunchBlockBadge(_detailedHealth.blockBadge);
        }
    }

    private void PunchBlockBadge(RectTransform badge)
    {
        DOTween.Kill(badge);
        badge.localScale = Vector3.one;
        badge.DOPunchScale(Vector3.one * _blockGainPunch, _blockGainPunchDuration, 6, 0.5f).SetTarget(badge);
    }

    public void FollowTarget()
    {
        Vector3 screenPosition = CameraManager.Instance.MainCam.WorldToScreenPoint(_target.position);
        _anchorScreenPosition = screenPosition;
        _offset = _isVisible ? Vector2.Lerp(_offset, _targetOffset, 1f - Mathf.Exp(-_liftSharpness * Time.unscaledDeltaTime)) : _targetOffset;
        transform.position = new Vector3(screenPosition.x + _offset.x, screenPosition.y + _offset.y, screenPosition.z);
        Depth = screenPosition.z;
        PlaceBodyDamage();
    }

    private void PlaceBodyDamage()
    {
        if (_bodyDamage.gameObject.activeSelf)
            _bodyDamage.position = (Vector2)CameraManager.Instance.MainCam.WorldToScreenPoint(_body.position);
    }
}
