using System.Globalization;
using Deckbuilder.Cards;
using Deckbuilder.UI;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class CardChoiceView : AUIElement
{
    [SerializeField, Required] private GameObject _handBackdrop;
    [SerializeField, Required] private GameObject _pilePanel;
    [SerializeField, Required] private HorizontalCardLayout _pileRow;
    [SerializeField, Required] private GridCardLayout _pileGrid;
    [SerializeField, Required] private TMP_Text _promptLabel;
    [SerializeField, Required] private CustomButton _confirmButton;
    [SerializeField, Required] private TMP_Text _confirmLabel;
    [SerializeField, Required] private CustomButton _peekButton;
    [SerializeField, Required] private TMP_Text _peekLabel;

    [SerializeField] private string _confirmText = "Confirm";
    [SerializeField] private string _skipText = "Skip";
    [SerializeField] private string _peekText = "View board";
    [SerializeField] private string _returnText = "Back to cards";

    private CardChoice<CardInstance> _choice;
    private string _prompt;
    private bool _isPileChoice;
    private bool _isPeeking;
    private bool _areButtonsBound;
    private CardLayout _pileLayout;

    public void Open(CardChoice<CardInstance> _cardChoice, CardPileType _pile, string _promptText)
    {
        BindButtons();

        _choice = _cardChoice;
        _prompt = _promptText;
        _isPileChoice = _pile != CardPileType.Hand;
        _choice.onPicksChanged += Refresh;

        Show();
        _peekButton.SetActive(_isPileChoice);

        SetPeeking(false);

        if (_isPileChoice)
            ShowPileCards();

        Refresh();
    }

    public void Close()
    {
        if (_choice == null)
            return;

        _choice.onPicksChanged -= Refresh;
        _choice = null;

        _pileRow.Clear();
        _pileGrid.Clear();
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
        _pileRow.onCardClicked += HandleCardClicked;
        _pileGrid.onCardClicked += HandleCardClicked;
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

    private void ShowPileCards()
    {
        bool _isRow = _pileRow.FitsWithoutOverlap(_choice.ShownCards.Count);

        _pileLayout = _isRow ? _pileRow : _pileGrid;
        _pileRow.gameObject.SetActive(_isRow);
        _pileGrid.gameObject.SetActive(!_isRow);
        _pileLayout.Show(_choice.ShownCards);

        foreach (Card _card in _pileLayout.Cards)
            _card.SetSelectable(_choice.IsCandidate(_card.Instance));
    }

    private void Refresh()
    {
        int _pickCount = _choice.Picks.Count;
        string _pickCountText = _pickCount.ToString(CultureInfo.InvariantCulture);
        string _progress = _choice.CountMode == CardCountMode.AnyNumber ? $"({_pickCountText})" : $"({_pickCountText}/{_choice.Max})";

        _promptLabel.text = $"{_prompt} {_progress}";
        _confirmLabel.text = _pickCount == 0 && _choice.Min == 0 ? _skipText : _confirmText;
        _confirmButton.SetInteractible(_choice.CanConfirm);

        if (!_isPileChoice)
            return;

        foreach (Card _card in _pileLayout.Cards)
            RefreshPileCard(_card);
    }

    private void RefreshPileCard(Card _card)
    {
        bool _isPicked = _choice.IsPicked(_card.Instance);

        _card.SetPlayable(_isPicked);
        _card.SetUpgradePreview(_isPicked && _choice.PreviewsUpgrade);
        _card.SetHotkey(_isPicked && _choice.Max > 1 ? (_choice.GetPickOrder(_card.Instance) + 1).ToString(CultureInfo.InvariantCulture) : string.Empty);
        _pileLayout.SetEmphasized(_card, _isPicked);
    }

    private void SetPeeking(bool _peeking)
    {
        _isPeeking = _peeking;
        _pilePanel.SetActive(_isPileChoice && !_isPeeking);
        _handBackdrop.SetActive(!_isPileChoice);
        _confirmButton.SetActive(!_isPeeking);
        _promptLabel.gameObject.SetActive(!_isPeeking);
        _peekLabel.text = _isPeeking ? _returnText : _peekText;
    }

    private void HandleCardClicked(Card _card)
    {
        _choice.Toggle(_card.Instance);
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
