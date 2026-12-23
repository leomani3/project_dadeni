using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Combat;
using Deckbuilder.Effects;
using Deckbuilder.Grid;
using Deckbuilder.Traps;
using UnityEngine;

namespace Deckbuilder.Cards
{
    public class TriggeredEffects
    {
        private readonly struct PendingActivation
        {
            public readonly Entity Owner;
            public readonly Func<IEnumerator> Activate;

            public PendingActivation(Entity _owner, Func<IEnumerator> _activate)
            {
                Owner = _owner;
                Activate = _activate;
            }
        }

        private readonly CombatManager m_combatManager;
        private readonly List<EffectModule> m_modules = new();
        private readonly List<PendingActivation> m_pendingActivations = new();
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
            m_pendingActivations.RemoveAll(_activation => _activation.Owner == _owner);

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
            Queue(_module.TakeActivations(CardTrigger.OwnerTurnStart));
            _module.CompleteTurnStart(CollectEffectsPreservedOn(_owner));
        }

        public void QueueTurnEnd(Entity _owner)
        {
            _owner.TryGetModule(out EffectModule _module);
            Queue(_module.TakeActivations(CardTrigger.OwnerTurnEnd));
        }

        public void EndTurn(Entity _owner)
        {
            _owner.TryGetModule(out EffectModule _module);
            _module.EndTurn(CollectEffectsPreservedOn(_owner));
        }

        public void QueueUnitDeath()
        {
            foreach (EffectModule _module in m_modules.ToList())
                Queue(_module.TakeActivations(CardTrigger.UnitDeath));
        }

        public List<EffectActivation> TakeDeathActivations(Entity _dyingUnit)
        {
            _dyingUnit.TryGetModule(out EffectModule _module);
            return _module.TakeActivations(CardTrigger.OwnerDeath);
        }

        public void QueueDeath(IEnumerable<EffectActivation> _activations, GridCell _deathCell)
        {
            m_pendingActivations.AddRange(_activations.Select(_activation => new PendingActivation(_activation.Application.Owner, () => ActivateAfterDeath(_activation, _deathCell))));
        }

        public void QueueCardsHeldAtTurnEnd(Entity _owner, IReadOnlyList<CardInstance> _hand)
        {
            foreach (CardInstance _card in _hand)
            {
                foreach (HeldAtTurnEndCardAction _held in _card.Actions.OfType<HeldAtTurnEndCardAction>())
                    m_pendingActivations.Add(new PendingActivation(_owner, () => Apply(CardExecutor.CreateTriggeredContext(m_combatManager, _card, _held.NestedActions, ZoneDefinition.Self, _owner, CardExecutor.GetEffectiveCell(_owner), new CardResolution()))));
            }
        }

        public void QueuePuddle(Puddle _puddle, Entity _unit)
        {
            CardInstance _card = _puddle.Card;
            EffectConfig _effect = _puddle.Effect;
            int _amount = _puddle.Amount;
            m_pendingActivations.Add(new PendingActivation(_unit, () => SoakIn(_card, _effect, _amount, _unit)));
        }

        public void QueueCardPlayed(CardInstance _card, Entity _caster)
        {
            _caster.TryGetModule(out EffectModule _module);
            Queue(_module.TakeActivations(CardTrigger.OwnerPlaysCard, _card.Type));
        }

        public void QueueTrap(Trap _trap, Entity _triggeringUnit)
        {
            m_pendingActivations.Add(new PendingActivation(_trap.Owner, () => SpringTrap(_trap, _triggeringUnit)));
        }

        private void Queue(IEnumerable<EffectActivation> _activations)
        {
            m_pendingActivations.AddRange(_activations.Select(_activation => new PendingActivation(_activation.Application.Owner, () => Activate(_activation))));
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
                    PendingActivation _pending = m_pendingActivations[0];
                    m_pendingActivations.RemoveAt(0);

                    IEnumerator _activation = _pending.Activate();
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
            return Apply(_context);
        }

        private IEnumerator ActivateAfterDeath(EffectActivation _activation, GridCell _deathCell)
        {
            EffectApplication _application = _activation.Application;
            CardActionContext _context = CardExecutor.CreateTriggeredContext(m_combatManager, _application.Card, _activation.Reaction.GetActions(_activation.Amount), _application.EffectZone, _application.Owner, _deathCell, _application.Resolution.Copy());

            yield return new WaitForSeconds(m_combatManager.DeathReactionDelay);

            if (_context.Actions.OfType<DealDamageCardAction>().Any())
                m_combatManager.PlayDeathReactionVFX(_deathCell);

            IEnumerator _effects = Apply(_context);
            while (_effects.MoveNext())
                yield return _effects.Current;
        }

        private IEnumerator SoakIn(CardInstance _card, EffectConfig _effect, int _amount, Entity _unit)
        {
            CardActionContext _context = CardExecutor.CreateTriggeredContext(m_combatManager, _card, Array.Empty<CardAction>(), ZoneDefinition.Self, _unit, CardExecutor.GetEffectiveCell(_unit), new CardResolution());
            _unit.TryGetModule(out EffectModule _effects);
            _effects.Apply(_context, _effect, _amount, TriggerSchedule.WholeCombat(CardTrigger.None, CardTypeFilter.Any), false);
            yield break;
        }

        private List<EffectConfig> CollectEffectsPreservedOn(Entity _unit)
        {
            return m_modules.Where(_module => EntityCardAction.AreOpponents(_module.Owner, _unit)).SelectMany(_module => _module.PreservedOpponentsEffects).ToList();
        }

        private IEnumerator SpringTrap(Trap _trap, Entity _triggeringUnit)
        {
            _triggeringUnit.TryGetModule(out EntityCombatMoverModule _mover);
            _triggeringUnit.TryGetModule(out EntityHealthModule _health);

            while (_triggeringUnit != null && _mover.IsBeingDisplaced)
                yield return null;

            float _springDuration = _trap.SpringDuration;
            m_combatManager.Traps.Spring(_trap);
            yield return new WaitForSeconds(_springDuration);

            Entity _livingUnitOrNull = _triggeringUnit != null && !_health.IsDead ? _triggeringUnit : null;
            IEnumerator _effects = Apply(CardExecutor.CreateTriggeredContext(m_combatManager, _trap.Card, _trap.Actions, _trap.EffectZone, _trap.Owner, _trap.Cell, _trap.Resolution, true, _livingUnitOrNull));
            while (_effects.MoveNext())
                yield return _effects.Current;
        }

        private static IEnumerator Apply(CardActionContext _context)
        {
            IEnumerator _release = CardExecutor.ApplyOnRelease(_context);
            while (_release.MoveNext())
                yield return _release.Current;

            IEnumerator _arrival = CardExecutor.ApplyOnArrival(_context);
            while (_arrival.MoveNext())
                yield return _arrival.Current;
        }
    }
}
