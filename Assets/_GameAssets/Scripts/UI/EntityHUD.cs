using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards;
using Deckbuilder.Effects;
using Deckbuilder.StatusEffects;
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
    [SerializeField] private Color _outcomeHealColor = new Color(0.36f, 0.9f, 0.36f);
    [SerializeField] private Color _valueColor = Color.white;
    [SerializeField] private Color _previewIncreaseColor = new Color(0.36f, 0.9f, 0.36f);
    [SerializeField] private Color _previewDecreaseColor = new Color(1f, 0.28f, 0.22f);
    [SerializeField] private float _fadeInDuration = 0.2f;
    [SerializeField] private float _blockColorDuration = 0.2f;
    [SerializeField] private float _blockGainPunch = 0.35f;
    [SerializeField] private float _blockGainPunchDuration = 0.3f;

    private readonly Dictionary<StatusEffectType, StatusEffectDisplay> _statusEffectDisplays = new Dictionary<StatusEffectType, StatusEffectDisplay>();
    private readonly List<StatusEffectDisplay> _triggeredEffectDisplays = new List<StatusEffectDisplay>();
    private readonly StringBuilder _outcomePreviewBuilder = new StringBuilder();
    private readonly List<StatusEffectType> _unusedStatusEffectDisplays = new List<StatusEffectType>();
    private string _shownOutcomePreview = string.Empty;
    private Transform _target;
    private Tween _fadeTween;
    private Tween _blockColorTween;
    private Tween _blockPunchTween;
    private Color _healthBarFillColor;
    private int _block;
    private bool _isPreviewing;

    private void Reset()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Awake()
    {
        _healthBarFillColor = _healthBarFill.color;
        _canvasGroup.alpha = 0f;
        _fadeTween = _canvasGroup.DOFade(1f, _fadeInDuration);
        _outcomePreviewText.SetText(string.Empty, true);
        _damagePreview.SetActive(false);
        _lethalIcon.SetActive(false);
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

    public void Setup(Transform target, float currentHealth, float maxHealth, int block)
    {
        _target = target;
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

    public void SetStatusEffect(StatusEffect statusEffect)
    {
        GetOrCreateStatusEffectDisplay(statusEffect.Config).CurrentStacks = statusEffect.Stacks;
        RefreshStatusEffectDisplays();
    }

    public void RemoveStatusEffect(StatusEffect statusEffect)
    {
        GetOrCreateStatusEffectDisplay(statusEffect.Config).CurrentStacks = 0;
        RefreshStatusEffectDisplays();
    }

    public void ShowTriggeredEffects(IEnumerable<TriggeredEffectIcon> icons)
    {
        foreach (StatusEffectDisplay display in _triggeredEffectDisplays)
            Destroy(display.gameObject);

        _triggeredEffectDisplays.Clear();

        foreach (TriggeredEffectIcon icon in icons)
        {
            StatusEffectDisplay display = Instantiate(_triggeredEffectDisplayPrefab, _statusEffectContainer);
            display.Setup(icon.Sprite);
            display.ShowCopies(icon.Copies);
            _triggeredEffectDisplays.Add(display);
        }
    }

    public void SetHidden(bool _isHidden)
    {
        _fadeTween?.Kill();

        if (_isHidden)
            _canvasGroup.alpha = 0f;
        else
            _fadeTween = _canvasGroup.DOFade(1f, _fadeInDuration);
    }

    public void ShowOutcomePreview(UnitOutcomePreview unit)
    {
        _isPreviewing = true;
        _healthBar.ShowPreview(unit.Health);
        ShowBlock(unit.Block);
        ShowDamage(unit);
        _lethalIcon.SetActive(unit.IsKilled);
        PreviewStatusEffects(unit.StatusEffects);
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
        RefreshStatusEffectDisplays();
        SetOutcomePreviewText(string.Empty);
    }

    private void ShowDamage(UnitOutcomePreview unit)
    {
        _damagePreview.SetActive(unit.TakesDamage);
        _damagePreviewLabel.text = FormatOutcomeAmount(-unit.HealthLost);
    }

    private void ShowBlock(int shownBlock)
    {
        _blockIcon.gameObject.SetActive(_block > 0 || shownBlock > 0);
        _blockLabel.text = shownBlock.ToString();
        _blockLabel.color = GetValueColor(shownBlock, _block);
    }

    private StatusEffectDisplay GetOrCreateStatusEffectDisplay(EffectConfig config)
    {
        if (!_statusEffectDisplays.TryGetValue(config.Type, out StatusEffectDisplay display))
        {
            display = Instantiate(_statusEffectDisplayPrefab, _statusEffectContainer);
            display.transform.SetSiblingIndex(_statusEffectDisplays.Count);
            display.Setup(config.Icon);
            _statusEffectDisplays.Add(config.Type, display);
        }

        return display;
    }

    private void PreviewStatusEffects(IReadOnlyDictionary<StatusEffectType, StatusEffect> previewedStatusEffects)
    {
        foreach (StatusEffect statusEffect in previewedStatusEffects.Values)
            GetOrCreateStatusEffectDisplay(statusEffect.Config);

        foreach (KeyValuePair<StatusEffectType, StatusEffectDisplay> entry in _statusEffectDisplays)
        {
            int previewedStacks = previewedStatusEffects.TryGetValue(entry.Key, out StatusEffect statusEffect) ? statusEffect.Stacks : 0;
            ShowStacks(entry.Value, previewedStacks);
        }

        DestroyUnusedStatusEffectDisplays();
    }

    private void RefreshStatusEffectDisplays()
    {
        foreach (StatusEffectDisplay display in _statusEffectDisplays.Values)
            ShowStacks(display, display.CurrentStacks);

        DestroyUnusedStatusEffectDisplays();
    }

    private void ShowStacks(StatusEffectDisplay display, int shownStacks)
    {
        display.ShowStacks(shownStacks, GetValueColor(shownStacks, display.CurrentStacks));
    }

    private void DestroyUnusedStatusEffectDisplays()
    {
        _unusedStatusEffectDisplays.Clear();

        foreach (KeyValuePair<StatusEffectType, StatusEffectDisplay> entry in _statusEffectDisplays)
            if (entry.Value.CurrentStacks == 0 && entry.Value.ShownStacks == 0)
                _unusedStatusEffectDisplays.Add(entry.Key);

        foreach (StatusEffectType type in _unusedStatusEffectDisplays)
        {
            _statusEffectDisplays.Remove(type, out StatusEffectDisplay display);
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
        transform.position = CameraManager.Instance.MainCam.WorldToScreenPoint(_target.position);
    }
}
