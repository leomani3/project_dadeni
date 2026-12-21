using System.Collections.Generic;
using Deckbuilder.Cards;
using UnityEngine;

public class CardReward
{
    public IReadOnlyList<CardInstance> Choices { get; }

    public CardReward(IReadOnlyList<CardInstance> _choices)
    {
        Choices = _choices;
    }

    public static CardReward Roll(CharacterConfig _character, int _choiceCount)
    {
        List<CardConfig> _pool = new List<CardConfig>();

        foreach (CardConfig _card in _character.CardPool)
        {
            if (_card.Rarity != CardRarity.Starter)
                _pool.Add(_card);
        }

        RunRandom.GetStream(RandomChannel.CardReward).Shuffle(_pool);

        List<CardInstance> _choices = new List<CardInstance>();

        for (int _index = 0; _index < Mathf.Min(_choiceCount, _pool.Count); _index++)
            _choices.Add(new CardInstance(_pool[_index], false));

        return new CardReward(_choices);
    }
}
