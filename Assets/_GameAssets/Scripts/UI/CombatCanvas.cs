using System;
using System.Collections.Generic;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards;
using Deckbuilder.Combat;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;

public class CombatCanvas : CanvasHandler
{
    public Action onEndTurnClicked;
    public Action onLockPlacementClicked;
    public Action<CardPileType> onPileClicked;
    public Action onWinCombatClicked;

    [SerializeField] private CustomButton _endTurnButton;
    [SerializeField, Required] private CustomButton _lockPlacementButton;
    [SerializeField, Required] private CustomButton _winCombatButton;
    [SerializeField, Required] private TurnBanner _turnBanner;
    [SerializeField, Required] private CombatDeckView _deckView;
    [SerializeField, Required] private TargetingArrow _targetingArrowTemplate;
    [SerializeField, Required] private CardChoiceView _cardChoiceView;
    [SerializeField, Required] private CardPileView _cardPileView;
    [SerializeField, Required] private CombatRewardView _rewardView;
    [SerializeField, Required] private CustomButton _drawPileButton;
    [SerializeField, Required] private CustomButton _discardPileButton;
    [SerializeField, Required] private CustomButton _exhaustPileButton;
    [SerializeField, Required] private RectTransform _resourceLabelContainer;
    [SerializeField, Required] private ActionResourceLabel _resourceLabelPrefab;
    [SerializeField, Min(0f)] private float _resourceLabelSpacing = 62f;
    [SerializeField] private string _notEnoughResourceMessageFormat = "Not enough {0}";

    private readonly Dictionary<ActionResourceConfig, ActionResourceLabel> _resourceLabels = new Dictionary<ActionResourceConfig, ActionResourceLabel>();
    private readonly List<TargetingArrow> _targetingArrows = new List<TargetingArrow>();

    public CombatDeckView DeckView => _deckView;
    public bool IsViewingPile => _cardPileView.IsOpen;

    public override void Init()
    {
        base.Init();
        _endTurnButton.onClick += HandleEndTurnButtonClicked;
        _lockPlacementButton.onClick += HandleLockPlacementButtonClicked;
        _winCombatButton.onClick += _ => onWinCombatClicked?.Invoke();
        _deckView.onUnaffordableCardRejected += HandleUnaffordableCardRejected;
        _drawPileButton.onClick += _ => onPileClicked?.Invoke(CardPileType.DrawPile);
        _discardPileButton.onClick += _ => onPileClicked?.Invoke(CardPileType.DiscardPile);
        _exhaustPileButton.onClick += _ => onPileClicked?.Invoke(CardPileType.ExhaustPile);
        _cardPileView.onClosed += HandlePileViewClosed;
    }

    private void Update()
    {
        if (!IsOpen || IsViewingPile || _rewardView.IsOpen || Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame)
            return;

        CustomButton _spaceButton = _lockPlacementButton.gameObject.activeInHierarchy ? _lockPlacementButton : _endTurnButton;

        if (_spaceButton.gameObject.activeInHierarchy)
            _spaceButton.Press();
    }

    public void ShowResources(IReadOnlyList<ActionResourceConfig> resources)
    {
        ClearResources();

        for (int i = 0; i < resources.Count; i++)
        {
            ActionResourceConfig resource = resources[i];
            ActionResourceLabel label = Instantiate(_resourceLabelPrefab, _resourceLabelContainer);
            label.name = resource.name + "Label";
            label.Show(resource, new Vector2(0f, (resources.Count - 1 - i) * _resourceLabelSpacing));
            _resourceLabels.Add(resource, label);
        }
    }

    public void ClearResources()
    {
        foreach (ActionResourceLabel label in _resourceLabels.Values)
            Destroy(label.gameObject);

        _resourceLabels.Clear();
    }

    public void SetResource(ActionResourceConfig resource, int remaining, int max)
    {
        if (_resourceLabels.TryGetValue(resource, out ActionResourceLabel label))
            label.SetAmount(remaining, max);
    }

    public void ShowNotEnoughResource(ActionResourceConfig resource)
    {
        string message = string.Format(_notEnoughResourceMessageFormat, resource.ShortName);

        if (!_resourceLabels.TryGetValue(resource, out ActionResourceLabel label))
        {
            FloatingTextManager.Instance.SpawnScreenText(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f), message, FloatingTextType.Warning);
            return;
        }

        label.ShakeNotEnough();

        Canvas labelCanvas = label.Canvas;
        Camera labelCamera = labelCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : labelCanvas.worldCamera;
        Vector2 labelScreenPosition = RectTransformUtility.WorldToScreenPoint(labelCamera, label.transform.position);
        FloatingTextManager.Instance.SpawnScreenText(labelScreenPosition, message, FloatingTextType.Warning);
    }

    public void SetEndTurnButtonInteractable(bool interactable)
    {
        _endTurnButton.SetInteractible(interactable);
    }

    public void SetPlacementModeActive(bool active)
    {
        _lockPlacementButton.SetActive(active);
        _endTurnButton.SetActive(!active);
    }

    public void ShowCardChoice(CardChoice<CardInstance> choice, CardPileType pile, string prompt)
    {
        _endTurnButton.SetActive(false);
        _cardChoiceView.Open(choice, pile, prompt);
    }

    public void HideCardChoice()
    {
        _cardChoiceView.Close();
        _endTurnButton.SetActive(true);
    }

    public void ShowRewards(IReadOnlyList<CardReward> cardRewards, Action<CardInstance> onCardPicked, Action onFinished)
    {
        _cardPileView.Close();
        _endTurnButton.SetActive(false);
        _winCombatButton.SetActive(false);
        _deckView.SetInputBlocked(true);
        _rewardView.Open(cardRewards, onCardPicked, onFinished);
    }

    public void HideRewards()
    {
        _rewardView.Close();
        _deckView.SetInputBlocked(false);
        _winCombatButton.SetActive(true);
        Close();
    }

    public void ShowPile(CombatDeck deck, CardPileType pile, Entity caster)
    {
        _cardPileView.Open(deck, pile, caster);
        _deckView.SetInputBlocked(true);
    }

    public void HidePile()
    {
        _cardPileView.Close();
    }

    private void HandlePileViewClosed()
    {
        _deckView.SetInputBlocked(false);
    }

    public void ShowTargetingArrowThisFrame(TargetingArrowRequest request)
    {
        Canvas canvas = _targetingArrowTemplate.GetComponentInParent<Canvas>(true);
        Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        GetFreeTargetingArrow().ShowThisFrame(request, CameraManager.Instance.MainCam, canvasCamera);
    }

    private TargetingArrow GetFreeTargetingArrow()
    {
        foreach (TargetingArrow arrow in _targetingArrows)
        {
            if (!arrow.IsShownThisFrame)
                return arrow;
        }

        TargetingArrow newArrow = Instantiate(_targetingArrowTemplate, _targetingArrowTemplate.transform.parent);
        _targetingArrows.Add(newArrow);
        return newArrow;
    }

    public void ShowTurnBanner(CombatPhase phase)
    {
        _turnBanner.Show(phase);
    }

    private void HandleUnaffordableCardRejected(CardInstance card)
    {
        if (!card.IsUnplayable)
            ShowNotEnoughResource(card.CostResource);
    }

    private void HandleEndTurnButtonClicked(int buttonIndex)
    {
        onEndTurnClicked?.Invoke();
    }

    private void HandleLockPlacementButtonClicked(int buttonIndex)
    {
        onLockPlacementClicked?.Invoke();
    }
}
