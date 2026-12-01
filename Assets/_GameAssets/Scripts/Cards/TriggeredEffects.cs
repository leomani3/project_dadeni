using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Combat;
using Deckbuilder.Effects;
using Deckbuilder.Grid;

namespace Deckbuilder.Cards
{
    public class TriggeredEffects
    {
        private readonly CombatManager m_combatManager;
        private readonly List<EffectModule> m_modules = new();
        private readonly List<EffectActivation> m_pendingActivations = new();
        private int m_cardsResolving;
        private bool m_isResolvingActivations;

        public bool IsResolving => m_isResolvingActivations || (m_pendingActivations.Count > 0 && m_cardsResolving == 0);

        public TriggeredEffects(CombatManager _combatManager)
        {
            m_combatManager = _combatManager;
        }

        public void Register(EffectModule _module)
        {
            if (!m_modules.Contains(_module))
                m_modules.Add(_module);
        }

        public void RemoveAllOwnedBy(Entity _owner)
        {
            m_pendingActivations.RemoveAll(_activation => _activation.Application.Owner == _owner);

            if (!_owner.TryGetModule(out EffectModule _module))
                return;

            m_modules.Remove(_module);
            _module.RemoveAll();
        }

        public void Clear()
        {
            foreach (EffectModule _module in m_modules)
                _module.RemoveAll();

            m_modules.Clear();
            m_pendingActivations.Clear();
        }

        public void QueueTurnStart(Entity _owner)
        {
            _owner.TryGetModule(out EffectModule _module);
            _module.BeginTurn();
            m_pendingActivations.AddRange(_module.TakeActivations(CardTrigger.OwnerTurnStart));
            _module.CompleteTurnStart();
        }

        public void QueueTurnEnd(Entity _owner)
        {
            _owner.TryGetModule(out EffectModule _module);
            m_pendingActivations.AddRange(_module.TakeActivations(CardTrigger.OwnerTurnEnd));
        }

        public void EndTurn(Entity _owner)
        {
            _owner.TryGetModule(out EffectModule _module);
            _module.EndTurn();
        }

        public void QueueUnitDeath()
        {
            foreach (EffectModule _module in m_modules.ToList())
                m_pendingActivations.AddRange(_module.TakeActivations(CardTrigger.UnitDeath));
        }

        public void QueueCardPlayed(CardInstance _card, Entity _caster)
        {
            _caster.TryGetModule(out EffectModule _module);
            m_pendingActivations.AddRange(_module.TakeActivations(CardTrigger.OwnerPlaysCard, _card.Type));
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
                    EffectActivation _pending = m_pendingActivations[0];
                    m_pendingActivations.RemoveAt(0);

                    IEnumerator _activation = Activate(_pending);
                    while (_activation.MoveNext())
                        yield return _activation.Current;
                }
            }
            finally
            {
                m_isResolvingActivations = false;
            }
        }

        private IEnumerator Activate(EffectActivation _activation)
        {
            EffectApplication _application = _activation.Application;
            GridCell _cell = _application.FixedCellOrNull != null ? _application.FixedCellOrNull : CardExecutor.GetEffectiveCell(_application.Owner);
            CardActionContext _context = CardExecutor.CreateTriggeredContext(m_combatManager, _application.Card, _activation.Reaction.GetActions(_activation.Amount), _application.EffectZone, _application.Owner, _cell, _application.Resolution.Copy());

            IEnumerator _release = CardExecutor.ApplyOnRelease(_context);
            while (_release.MoveNext())
                yield return _release.Current;

            IEnumerator _arrival = CardExecutor.ApplyOnArrival(_context);
            while (_arrival.MoveNext())
                yield return _arrival.Current;
        }
    }
}
