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
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private GenericGauge _healthBar;
    [SerializeField] private Graphic _healthBarFill;
    [SerializeField] private Image _blockIcon;
    [SerializeField] private TMP_Text _blockLabel;
    [SerializeField] private RectTransform _statusEffectContainer;
    [SerializeField] private StatusEffectDisplay _statusEffectDisplayPrefab;
    [SerializeField, Required] private StatusEffectDisplay _triggeredEffectDisplayPrefab;
    [SerializeField, Required] private GameObject _damagePreview;
    [SerializeField, Required] private TMP_Text _damagePreviewLabel;
    [SerializeField, Required] private GameObject _lethalIcon;
    [SerializeField, Required] private AccentText _outcomePreviewText;
    [SerializeField, Required] private CanvasGroup _intentGroup;
    [SerializeField, Required] private Image _intentIcon;
    [SerializeField, Required] private TMP_Text _intentValueLabel;
    [SerializeField, Required] private TMP_Text _intentOrderLabel;
    [SerializeField, Tooltip("Where the turn order is drawn from the unit's feet, in world units on the ground: x toward the right of the screen, y toward its bottom.")] private Vector2 _intentOrderOffset = new Vector2(0.65f, 0.1f);
    [SerializeField, Min(0f), Tooltip("Gap between the intent and the left end of the health bar, or of the shield when it shows, in canvas units.")] private float _intentGap = 4f;
    [SerializeField, Min(0f), Tooltip("Gap between the intent icon and its value, in canvas units.")] private float _intentValueSpacing = 2f;
    [SerializeField] private Color _outcomeHealColor = new Color(0.36f, 0.9f, 0.36f);
    [SerializeField] private Color _valueColor = Color.white;
    [SerializeField] private Color _previewIncreaseColor = new Color(0.36f, 0.9f, 0.36f);
    [SerializeField] private Color _previewDecreaseColor = new Color(1f, 0.28f, 0.22f);
    [SerializeField] private float _fadeInDuration = 0.2f;
    [SerializeField] private float _blockColorDuration = 0.2f;
    [SerializeField] private float _blockGainPunch = 0.35f;
    [SerializeField] private float _blockGainPunchDuration = 0.3f;

    private readonly Dictionary<(EffectConfig effect, int turnsBeforeStart), StatusEffectDisplay> _effectDisplays = new Dictionary<(EffectConfig effect, int turnsBeforeStart), StatusEffectDisplay>();
    private readonly StringBuilder _outcomePreviewBuilder = new StringBuilder();
    private readonly List<(EffectConfig effect, int turnsBeforeStart)> _unusedEffectDisplays = new List<(EffectConfig effect, int turnsBeforeStart)>();
    private string _shownOutcomePreview = string.Empty;
    private Transform _target;
    private Transform _feet;
    private Tween _fadeTween;
    private Tween _blockColorTween;
    private Tween _blockPunchTween;
    private Color _healthBarFillColor;
    private int _block;
    private bool _isPreviewing;
    private bool _isVisible;

    public bool IsHovered { get; set; }
    public float Depth { get; private set; }

    private void Reset()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Awake()
    {
        _healthBarFillColor = _healthBarFill.color;
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
        _outcomePreviewText.SetText(string.Empty, true);
        _damagePreview.SetActive(false);
        _lethalIcon.SetActive(false);
        HideIntent();
    }

    private void LateUpdate()
    {
        FollowTarget();
    }

    private void OnDestroy()
    {
        _fadeTween?.Kill();
        _blockColorTween?.Kill();
        _blockPunchTween?.Kill();
    }

    public void Setup(Transform target, Transform feet, float currentHealth, float maxHealth, int block)
    {
        _target = target;
        _feet = feet;
        ApplyBlock(block, animate: false);
        _healthBar.Setup(currentHealth, maxHealth);
        FollowTarget();
    }

    public void SetHealth(float currentHealth, float maxHealth, bool showFeedback)
    {
        _healthBar.SetValue(currentHealth, maxHealth, instant: false, showChunks: showFeedback);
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

    public void ShowIntent(Sprite icon, string value, int order)
    {
        _intentGroup.gameObject.SetActive(true);
        _intentOrderLabel.gameObject.SetActive(true);
        _intentIcon.sprite = icon;
        _intentValueLabel.text = value;
        _intentValueLabel.gameObject.SetActive(value.Length > 0);
        _intentOrderLabel.text = order.ToString(CultureInfo.InvariantCulture);
        LayoutIntent(value);
        PlaceIntent();
        FollowTarget();
    }

    public void HideIntent()
    {
        _intentGroup.gameObject.SetActive(false);
        _intentOrderLabel.gameObject.SetActive(false);
    }

    public void SetVisible(bool _visible, bool _instant)
    {
        if (_visible == _isVisible && !_instant)
            return;

        _isVisible = _visible;
        _canvasGroup.blocksRaycasts = _visible;
        _fadeTween?.Kill();

        if (_instant)
            _canvasGroup.alpha = _visible ? 1f : 0f;
        else
            _fadeTween = _canvasGroup.DOFade(_visible ? 1f : 0f, _fadeInDuration);
    }

    public void ShowOutcomePreview(UnitOutcomePreview unit)
    {
        _isPreviewing = true;
        _healthBar.ShowPreview(unit.Health);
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
        _healthBar.HidePreview();
        ShowBlock(_block);
        _damagePreview.SetActive(false);
        _lethalIcon.SetActive(false);
        RefreshEffectDisplays();
        SetOutcomePreviewText(string.Empty);
    }

    private void ShowDamage(UnitOutcomePreview unit)
    {
        _damagePreview.SetActive(unit.TakesDamage);
        _damagePreviewLabel.text = FormatOutcomeAmount(-unit.HealthLost);
    }

    private void LayoutIntent(string value)
    {
        float valueWidth = value.Length > 0 ? _intentValueLabel.GetPreferredValues(value).x : 0f;
        RectTransform valueRect = _intentValueLabel.rectTransform;
        valueRect.sizeDelta = new Vector2(valueWidth, valueRect.sizeDelta.y);

        float valueReach = value.Length > 0 ? valueWidth + _intentValueSpacing : 0f;
        RectTransform iconRect = _intentIcon.rectTransform;
        iconRect.anchoredPosition = new Vector2(-valueReach - iconRect.rect.width * (1f - iconRect.pivot.x), iconRect.anchoredPosition.y);

        RectTransform intent = (RectTransform)_intentGroup.transform;
        intent.sizeDelta = new Vector2(valueReach + iconRect.rect.width, intent.sizeDelta.y);
    }

    private void PlaceIntent()
    {
        float leftEdge = GetUnscaledLeftEdge((RectTransform)_healthBar.transform);

        if (_blockIcon.gameObject.activeSelf)
            leftEdge = Mathf.Min(leftEdge, GetUnscaledLeftEdge(_blockIcon.rectTransform));

        RectTransform intent = (RectTransform)_intentGroup.transform;
        Vector3 intentRightEdgeInParent = intent.localPosition + Vector3.right * intent.rect.xMax;
        float intentRightEdge = transform.InverseTransformPoint(intent.parent.TransformPoint(intentRightEdgeInParent)).x;
        intent.anchoredPosition += Vector2.right * (leftEdge - _intentGap - intentRightEdge);
    }

    private float GetUnscaledLeftEdge(RectTransform rect)
    {
        Vector3 leftEdgeInParent = rect.localPosition + Vector3.right * rect.rect.xMin;
        return transform.InverseTransformPoint(rect.parent.TransformPoint(leftEdgeInParent)).x;
    }

    private void ShowBlock(int shownBlock)
    {
        _blockIcon.gameObject.SetActive(_block > 0 || shownBlock > 0);
        _blockLabel.text = shownBlock.ToString();
        _blockLabel.color = GetValueColor(shownBlock, _block);
        PlaceIntent();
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
            Destroy(display.gameObject);
        }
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
        bool hasBlock = block > 0;
        bool gainedBlock = block > _block;
        _block = block;

        ShowBlock(block);

        Color fillColor = hasBlock ? GameConfig.Instance.uiSettings.shieldColor : _healthBarFillColor;
        _blockColorTween?.Kill();

        if (animate)
            _blockColorTween = _healthBarFill.DOColor(fillColor, _blockColorDuration);
        else
            _healthBarFill.color = fillColor;

        if (animate && gainedBlock)
            PunchBlockIcon();
    }

    private void PunchBlockIcon()
    {
        _blockPunchTween?.Kill();
        _blockIcon.rectTransform.localScale = Vector3.one;
        _blockPunchTween = _blockIcon.rectTransform.DOPunchScale(Vector3.one * _blockGainPunch, _blockGainPunchDuration, 6, 0.5f);
    }

    private void FollowTarget()
    {
        Camera camera = CameraManager.Instance.MainCam;
        Vector3 screenPosition = camera.WorldToScreenPoint(_target.position);
        transform.position = screenPosition;
        Depth = screenPosition.z;

        if (!_intentOrderLabel.gameObject.activeSelf)
            return;

        Vector3 screenRight = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
        Vector3 screenDown = -Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
        Vector3 offset = screenRight * _intentOrderOffset.x + screenDown * _intentOrderOffset.y;
        _intentOrderLabel.transform.position = camera.WorldToScreenPoint(_feet.position + offset);
    }
}
