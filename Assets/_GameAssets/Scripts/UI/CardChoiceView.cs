using System.Collections.Generic;
using System.Globalization;
using Deckbuilder.Cards;
using Lean.Pool;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CardChoiceView : AUIElement
{
    [SerializeField, Required] private Card _cardPrefab;
    [SerializeField, Required] private GameObject _handBackdrop;
    [SerializeField, Required] private GameObject _pilePanel;
    [SerializeField, Required] private ScrollRect _pileScroll;
    [SerializeField, Required] private TMP_Text _promptLabel;
    [SerializeField, Required] private CustomButton _confirmButton;
    [SerializeField, Required] private TMP_Text _confirmLabel;
    [SerializeField, Required] private CustomButton _peekButton;
    [SerializeField, Required] private TMP_Text _peekLabel;

    [SerializeField] private string _confirmText = "Confirm";
    [SerializeField] private string _skipText = "Skip";
    [SerializeField] private string _peekText = "View board";
    [SerializeField] private string _returnText = "Back to cards";
    [SerializeField] private Vector2 _cardSpacing = new Vector2(270f, 400f);
    [SerializeField] private Vector2 _gridPadding = new Vector2(40f, 50f);
    [SerializeField, Min(1)] private int _maxColumns = 6;
    [SerializeField, Min(0f)] private float _hoverScale = 1.08f;
    [SerializeField, Min(0f)] private float _pickedScale = 1.08f;
    [SerializeField, Min(0f)] private float _scaleDuration = 0.12f;

    private readonly List<Card> _cards = new List<Card>();
    private CardChoice<CardInstance> _choice;
    private string _prompt;
    private bool _isPileChoice;
    private bool _isPeeking;
    private bool _areButtonsBound;
    private Card _hoveredCard;

    public void Open(CardChoice<CardInstance> _cardChoice, CardPileType _pile, string _promptText)
    {
        BindButtons();

        _choice = _cardChoice;
        _prompt = _promptText;
        _isPileChoice = _pile != CardPileType.Hand;
        _choice.onPicksChanged += Refresh;

        Show();
        _peekButton.SetActive(_isPileChoice);

        if (_isPileChoice)
            SpawnCards();

        SetPeeking(false);
        Refresh();
    }

    public void Close()
    {
        if (_choice == null)
            return;

        _choice.onPicksChanged -= Refresh;
        _choice = null;

        SetHoveredCard(null);

        foreach (Card _card in _cards)
        {
            _card.onClicked -= HandleCardClicked;
            _card.onHoverChanged -= HandleCardHoverChanged;
            LeanPool.Despawn(_card);
        }

        _cards.Clear();
        _handBackdrop.SetActive(false);
        Hide();
    }

    private void BindButtons()
    {
        if (_areButtonsBound)
            return;

        _areButtonsBound = true;
        _confirmButton.onClick += HandleConfirmClicked;
        _peekButton.onClick += HandlePeekClicked;
    }

    private void Update()
    {
        if (_choice == null || Keyboard.current == null)
            return;

        if (_isPileChoice && Keyboard.current.tabKey.wasPressedThisFrame)
            SetPeeking(!_isPeeking);

        bool _isConfirmPressed = Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame;

        if (_isConfirmPressed && _confirmButton.gameObject.activeInHierarchy)
            _confirmButton.Press();
    }

    private void SpawnCards()
    {
        IReadOnlyList<CardInstance> _shownCards = _choice.ShownCards;
        int _columns = Mathf.Min(_maxColumns, Mathf.Max(1, _shownCards.Count));
        int _rows = Mathf.CeilToInt(_shownCards.Count / (float)_columns);

        RectTransform _viewport = _pileScroll.viewport;
        float _gridHeight = _rows * _cardSpacing.y + _gridPadding.y * 2f;
        float _contentHeight = Mathf.Max(_gridHeight, _viewport.rect.height);

        _pileScroll.content.sizeDelta = new Vector2(_pileScroll.content.sizeDelta.x, _contentHeight);
        _pileScroll.verticalNormalizedPosition = 1f;
        _pileScroll.velocity = Vector2.zero;

        for (int _i = 0; _i < _shownCards.Count; _i++)
        {
            int _row = _i / _columns;
            int _cardsInRow = Mathf.Min(_columns, _shownCards.Count - _row * _columns);
            float _x = (_i % _columns - (_cardsInRow - 1) * 0.5f) * _cardSpacing.x;
            float _y = ((_rows - 1) * 0.5f - _row) * _cardSpacing.y;

            Card _card = LeanPool.Spawn(_cardPrefab, _pileScroll.content);
            _card.Initialize(_shownCards[_i], false);
            _card.SetFaceUp(true);
            _card.SnapTo(new Vector2(_x, _y), 0f, 1f);
            _card.SetBlocksRaycasts(true);
            _card.SetAffordable(true);
            _card.SetSelectable(_choice.IsCandidate(_shownCards[_i]));
            _card.onClicked += HandleCardClicked;
            _card.onHoverChanged += HandleCardHoverChanged;
            _cards.Add(_card);
        }
    }

    private void Refresh()
    {
        int _pickCount = _choice.Picks.Count;
        string _pickCountText = _pickCount.ToString(CultureInfo.InvariantCulture);
        string _progress = _choice.CountMode == CardCountMode.AnyNumber ? $"({_pickCountText})" : $"({_pickCountText}/{_choice.Max})";

        _promptLabel.text = $"{_prompt} {_progress}";
        _confirmLabel.text = _pickCount == 0 && _choice.Min == 0 ? _skipText : _confirmText;
        _confirmButton.SetInteractible(_choice.CanConfirm);

        foreach (Card _card in _cards)
            RefreshCard(_card);
    }

    private void RefreshCard(Card _card)
    {
        bool _isPicked = _choice.IsPicked(_card.Instance);
        float _scale = 1f;

        if (_isPicked)
            _scale = _pickedScale;
        else if (_card == _hoveredCard)
            _scale = _hoverScale;

        _card.SetPlayable(_isPicked);
        _card.SetUpgradePreview(_isPicked && _choice.PreviewsUpgrade);
        _card.SetHotkey(_isPicked && _choice.Max > 1 ? (_choice.GetPickOrder(_card.Instance) + 1).ToString(CultureInfo.InvariantCulture) : string.Empty);
        _card.MoveTo(_card.RectTransform.anchoredPosition, 0f, _scale, _scaleDuration);
    }

    private void SetPeeking(bool _peeking)
    {
        _isPeeking = _peeking;
        _pilePanel.SetActive(_isPileChoice && !_isPeeking);
        _handBackdrop.SetActive(!_isPileChoice);
        _confirmButton.SetActive(!_isPeeking);
        _promptLabel.gameObject.SetActive(!_isPeeking);
        _peekLabel.text = _isPeeking ? _returnText : _peekText;

        if (_isPeeking)
            SetHoveredCard(null);
        else
            _cards.ForEach(RefreshCard);
    }

    private void SetHoveredCard(Card _card)
    {
        if (_hoveredCard == _card)
            return;

        Card _previousCard = _hoveredCard;
        _hoveredCard = _card;

        if (_previousCard != null)
            _previousCard.Tooltip.HideTooltips();

        if (_hoveredCard != null)
            _hoveredCard.Tooltip.ShowTooltips();

        if (_choice == null)
            return;

        if (_previousCard != null)
            RefreshCard(_previousCard);

        if (_hoveredCard != null)
        {
            _hoveredCard.RectTransform.SetAsLastSibling();
            RefreshCard(_hoveredCard);
        }
    }

    private void HandleCardClicked(Card _card)
    {
        _choice.Toggle(_card.Instance);
    }

    private void HandleCardHoverChanged(Card _card, bool _isHovered)
    {
        if (_isHovered)
            SetHoveredCard(_card);
        else if (_hoveredCard == _card)
            SetHoveredCard(null);
    }

    private void HandleConfirmClicked(int _buttonIndex)
    {
        _choice.TryConfirm();
    }

    private void HandlePeekClicked(int _buttonIndex)
    {
        SetPeeking(!_isPeeking);
    }
}
