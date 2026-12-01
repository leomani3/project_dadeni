using System;
using System.Collections.Generic;
using Deckbuilder.Cards;
using Deckbuilder.UI;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class CardPileView : AUIElement
{
    public event Action onClosed;

    [SerializeField, Required] private GridCardLayout _grid;
    [SerializeField, Required] private TMP_Text _titleLabel;
    [SerializeField, Required] private GameObject _emptyMessage;
    [SerializeField, Required] private CustomButton _closeButton;

    private CombatDeck _deck;
    private CardPileType _pileType;
    private CardPile _pile;
    private CardTargets _amountsTargets;
    private bool _isDirty;
    private bool _isCloseButtonBound;

    public bool IsOpen => _pile != null;

    public void Open(CombatDeck _combatDeck, CardPileType _type, Entity _caster)
    {
        Close();
        BindCloseButton();

        _deck = _combatDeck;
        _pileType = _type;
        _pile = _deck.GetPile(_type);
        _amountsTargets = CardTargets.None(_caster);

        _pile.onCardAdded += HandleCardsChanged;
        _pile.onCardRemoved += HandleCardsChanged;

        Show();
        Refresh();
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        _pile.onCardAdded -= HandleCardsChanged;
        _pile.onCardRemoved -= HandleCardsChanged;
        _pile = null;
        _deck = null;

        _grid.Clear();
        Hide();
        onClosed?.Invoke();
    }

    private void BindCloseButton()
    {
        if (_isCloseButtonBound)
            return;

        _isCloseButtonBound = true;
        _closeButton.onClick += _ => Close();
    }

    private void Update()
    {
        if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    private void LateUpdate()
    {
        if (!IsOpen)
            return;

        if (_isDirty)
            Refresh();

        if (_amountsTargets.Caster == null)
            return;

        foreach (Card _card in _grid.Cards)
            _card.RefreshAmounts(_amountsTargets);
    }

    private void Refresh()
    {
        _isDirty = false;

        List<CardInstance> _cards = _deck.GetCardsForDisplay(_pileType);

        _titleLabel.text = $"{_pile.Name} pile ({_cards.Count})";
        _emptyMessage.SetActive(_cards.Count == 0);
        _grid.Show(_cards);
    }

    private void HandleCardsChanged(CardPile _changedPile, CardInstance _card)
    {
        _isDirty = true;
    }
}
