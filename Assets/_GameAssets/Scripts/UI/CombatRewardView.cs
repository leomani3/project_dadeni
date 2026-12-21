using System;
using System.Collections.Generic;
using Deckbuilder.Cards;
using Deckbuilder.UI;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;

public class CombatRewardView : AUIElement
{
    [SerializeField, Required] private CanvasGroup _contentGroup;
    [SerializeField, Min(0f)] private float _fadeInDuration = 0.25f;
    [SerializeField, Required] private GameObject _rewardListPanel;
    [SerializeField, Required] private RectTransform _rewardRowContainer;
    [SerializeField, Required] private CustomButton _cardRewardRowTemplate;
    [SerializeField, Required] private CustomButton _skipRewardsButton;
    [SerializeField, Required] private GameObject _cardChoicePanel;
    [SerializeField, Required] private HorizontalCardLayout _cardChoiceRow;
    [SerializeField, Required] private CustomButton _backButton;

    private readonly Dictionary<CustomButton, CardReward> _cardRewardsByRow = new Dictionary<CustomButton, CardReward>();
    private CustomButton _openedRow;
    private Action<CardInstance> _onCardPicked;
    private Action _onFinished;
    private bool _areButtonsBound;
    private Tween _fadeTween;

    public bool IsOpen { get; private set; }
    private bool IsAcceptingInput => _onFinished != null;
    private bool IsChoosingCard => _openedRow != null;

    public void Open(IReadOnlyList<CardReward> _cardRewards, Action<CardInstance> _cardPickedCallback, Action _finishedCallback)
    {
        BindButtons();

        _onCardPicked = _cardPickedCallback;
        _onFinished = _finishedCallback;
        IsOpen = true;

        foreach (CardReward _reward in _cardRewards)
            AddCardRewardRow(_reward);

        Show();
        ShowRewardList();
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        _onFinished = null;
        _onCardPicked = null;
        _openedRow = null;

        _cardChoiceRow.Clear();

        foreach (CustomButton _row in _cardRewardsByRow.Keys)
            Destroy(_row.gameObject);

        _cardRewardsByRow.Clear();
        _fadeTween?.Kill();
        Hide();
    }

    public override void Show()
    {
        base.Show();

        _fadeTween?.Kill();
        _contentGroup.alpha = 0f;
        _fadeTween = _contentGroup.DOFade(1f, _fadeInDuration);
    }

    private void BindButtons()
    {
        if (_areButtonsBound)
            return;

        _areButtonsBound = true;
        _cardRewardRowTemplate.SetActive(false);
        _skipRewardsButton.onClick += _ => Finish();
        _backButton.onClick += _ => ShowRewardList();
        _cardChoiceRow.onCardClicked += HandleCardClicked;
    }

    private void Update()
    {
        if (!IsAcceptingInput || !IsChoosingCard || Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            _backButton.Press();
    }

    private void AddCardRewardRow(CardReward _reward)
    {
        CustomButton _row = Instantiate(_cardRewardRowTemplate, _rewardRowContainer);
        _row.SetActive(true);
        _row.onClick += _ => ShowCardChoice(_row);
        _cardRewardsByRow.Add(_row, _reward);
    }

    private void ShowRewardList()
    {
        if (!IsAcceptingInput)
            return;

        _openedRow = null;
        _cardChoiceRow.Clear();
        _cardChoicePanel.SetActive(false);
        _rewardListPanel.SetActive(true);
    }

    private void ShowCardChoice(CustomButton _row)
    {
        if (!IsAcceptingInput)
            return;

        _openedRow = _row;
        _rewardListPanel.SetActive(false);
        _cardChoicePanel.SetActive(true);
        _cardChoiceRow.Show(_cardRewardsByRow[_row].Choices);
    }

    private void HandleCardClicked(Card _card)
    {
        if (!IsAcceptingInput || !IsChoosingCard)
            return;

        CustomButton _takenRow = _openedRow;
        _onCardPicked(_card.Instance);

        _cardRewardsByRow.Remove(_takenRow);
        Destroy(_takenRow.gameObject);

        ShowRewardList();

        if (_cardRewardsByRow.Count == 0)
            Finish();
    }

    private void Finish()
    {
        if (!IsAcceptingInput)
            return;

        Action _finishedCallback = _onFinished;
        _onFinished = null;
        _finishedCallback();
    }
}
