using System;
using System.Collections.Generic;

namespace Deckbuilder.Cards
{
    public class CardCostModifiers
    {
        private readonly struct Modifier
        {
            public readonly CardCostChange Change;
            public readonly int Amount;
            public readonly CardChangeDuration Duration;

            public Modifier(CardCostChange _change, int _amount, CardChangeDuration _duration)
            {
                Change = _change;
                Amount = _amount;
                Duration = _duration;
            }
        }

        private readonly List<Modifier> m_modifiers = new List<Modifier>();

        public void Add(CardCostChange _change, int _amount, CardChangeDuration _duration)
        {
            m_modifiers.Add(new Modifier(_change, _amount, _duration));
        }

        public void CopyFrom(CardCostModifiers _other)
        {
            m_modifiers.AddRange(_other.m_modifiers);
        }

        public bool RemoveAllLasting(CardChangeDuration _duration)
        {
            return m_modifiers.RemoveAll(_modifier => _modifier.Duration == _duration) > 0;
        }

        public int Apply(int _cost)
        {
            foreach (Modifier _modifier in m_modifiers)
                _cost = Math.Max(0, Apply(_modifier, _cost));

            return _cost;
        }

        private static int Apply(Modifier _modifier, int _cost)
        {
            switch (_modifier.Change)
            {
                case CardCostChange.SetTo:
                    return _modifier.Amount;

                case CardCostChange.Reduce:
                    return _cost - _modifier.Amount;

                case CardCostChange.Increase:
                    return _cost + _modifier.Amount;

                default:
                    throw new ArgumentOutOfRangeException(nameof(_modifier), _modifier.Change, "This cost change has no rule.");
            }
        }
    }
}
