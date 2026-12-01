using System;
using System.Collections;
using System.Collections.Generic;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Combat;

namespace Deckbuilder.Cards
{
    public class CombatPowers
    {
        private readonly struct ActivePower
        {
            public readonly CardInstance Card;
            public readonly Entity Owner;

            public ActivePower(CardInstance _card, Entity _owner)
            {
                Card = _card;
                Owner = _owner;
            }
        }

        private readonly CombatManager m_combatManager;
        private readonly List<ActivePower> m_activePowers = new();
        private readonly List<ActivePower> m_pendingActivations = new();
        private int m_cardsResolving;
        private bool m_isResolvingActivations;

        public bool IsResolving => m_isResolvingActivations || (m_pendingActivations.Count > 0 && m_cardsResolving == 0);

        public CombatPowers(CombatManager _combatManager)
        {
            m_combatManager = _combatManager;
        }

        public void Add(CardInstance _card, Entity _owner)
        {
            if (!_card.IsPower)
                throw new InvalidOperationException($"{_card} is not a power card.");

            m_activePowers.Add(new ActivePower(_card, _owner));
        }

        public void RemoveAllOwnedBy(Entity _owner)
        {
            m_activePowers.RemoveAll(_power => _power.Owner == _owner);
            m_pendingActivations.RemoveAll(_power => _power.Owner == _owner);
        }

        public void Clear()
        {
            m_activePowers.Clear();
            m_pendingActivations.Clear();
        }

        public void QueueTrigger(PowerTrigger _trigger)
        {
            foreach (ActivePower _power in m_activePowers)
            {
                if (_power.Card.PowerTrigger == _trigger)
                    m_pendingActivations.Add(_power);
            }
        }

        public void QueueTriggerOwnedBy(Entity _owner, PowerTrigger _trigger)
        {
            foreach (ActivePower _power in m_activePowers)
            {
                if (_power.Owner == _owner && _power.Card.PowerTrigger == _trigger)
                    m_pendingActivations.Add(_power);
            }
        }

        public void BeginCardResolution()
        {
            m_cardsResolving++;
        }

        public void EndCardResolution()
        {
            m_cardsResolving--;
            ResolvePendingActivations();
        }

        public void ResolvePendingActivations()
        {
            if (m_isResolvingActivations || m_cardsResolving > 0)
                return;

            if (m_pendingActivations.Count > 0)
                m_combatManager.StartCoroutine(ActivatePending());
        }

        private IEnumerator ActivatePending()
        {
            m_isResolvingActivations = true;

            try
            {
                while (m_pendingActivations.Count > 0)
                {
                    ActivePower _power = m_pendingActivations[0];
                    m_pendingActivations.RemoveAt(0);

                    IEnumerator _activation = Activate(_power);
                    while (_activation.MoveNext())
                        yield return _activation.Current;
                }
            }
            finally
            {
                m_isResolvingActivations = false;
            }
        }

        private IEnumerator Activate(ActivePower _power)
        {
            CardActionContext _context = CardExecutor.CreateContext(m_combatManager, _power.Card, _power.Owner, CardExecutor.GetEffectiveCell(_power.Owner));

            IEnumerator _release = CardExecutor.ApplyOnRelease(_context);
            while (_release.MoveNext())
                yield return _release.Current;

            IEnumerator _arrival = CardExecutor.ApplyOnArrival(_context);
            while (_arrival.MoveNext())
                yield return _arrival.Current;
        }
    }
}
