using System;
using System.Collections.Generic;

namespace Deckbuilder.Cards
{
    public class CardChoice<TCard>
    {
        public event Action onPicksChanged;

        private readonly List<TCard> m_shownCards;
        private readonly HashSet<TCard> m_candidates;
        private readonly List<TCard> m_picks = new List<TCard>();

        public IReadOnlyList<TCard> ShownCards => m_shownCards;
        public IReadOnlyList<TCard> Picks => m_picks;
        public CardCountMode CountMode { get; }
        public bool PreviewsUpgrade { get; set; }
        public int Min { get; }
        public int Max { get; }
        public bool IsConfirmed { get; private set; }
        public bool CanConfirm => !IsConfirmed && m_picks.Count >= Min;
        public bool IsForced => Min == m_candidates.Count;

        public CardChoice(IEnumerable<TCard> _shownCards, IEnumerable<TCard> _candidates, CardCountMode _countMode, int _count)
        {
            m_shownCards = new List<TCard>(_shownCards);
            m_candidates = new HashSet<TCard>(_candidates);
            CountMode = _countMode;
            Max = _countMode == CardCountMode.AnyNumber ? m_candidates.Count : Math.Min(Math.Max(0, _count), m_candidates.Count);
            Min = _countMode == CardCountMode.Exactly ? Max : 0;
        }

        public bool IsCandidate(TCard _card)
        {
            return m_candidates.Contains(_card);
        }

        public bool IsPicked(TCard _card)
        {
            return m_picks.Contains(_card);
        }

        public int GetPickOrder(TCard _card)
        {
            return m_picks.IndexOf(_card);
        }

        public void Toggle(TCard _card)
        {
            if (IsConfirmed || !IsCandidate(_card) || Max == 0)
                return;

            if (!m_picks.Remove(_card))
            {
                if (m_picks.Count == Max && Max > 1)
                    return;

                if (m_picks.Count == Max)
                    m_picks.Clear();

                m_picks.Add(_card);
            }

            onPicksChanged?.Invoke();
        }

        public void PickAllCandidates()
        {
            foreach (TCard _card in m_shownCards)
            {
                if (m_picks.Count < Max && IsCandidate(_card) && !IsPicked(_card))
                    m_picks.Add(_card);
            }
        }

        public bool TryConfirm()
        {
            if (!CanConfirm)
                return false;

            IsConfirmed = true;
            return true;
        }
    }
}
