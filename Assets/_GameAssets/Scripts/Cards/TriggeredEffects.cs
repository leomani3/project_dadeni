using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Combat;
using Deckbuilder.Effects;
using Deckbuilder.Grid;
using Deckbuilder.Text;
using Deckbuilder.UI;
using UnityEngine;

namespace Deckbuilder.Cards
{
    public readonly struct TriggeredEffectIcon
    {
        public readonly Sprite Sprite;
        public readonly int Copies;

        public TriggeredEffectIcon(Sprite _sprite, int _copies)
        {
            Sprite = _sprite;
            Copies = _copies;
        }
    }

    public class TriggeredEffects
    {
        private class ActiveEffect
        {
            public readonly CardInstance Card;
            public readonly string CardName;
            public readonly EffectConfig Config;
            public readonly Entity Owner;
            public readonly IReadOnlyList<CardAction> Actions;
            public readonly ZoneDefinition EffectZone;
            public readonly GridCell FixedCellOrNull;
            public readonly CardResolution Resolution;
            public readonly TriggerSubscription Subscription;

            public ActiveEffect(CardInstance _card, Entity _owner, IReadOnlyList<CardAction> _actions, EffectConfig _config, ZoneDefinition _effectZone, GridCell _fixedCellOrNull, CardResolution _resolution, TriggerSchedule _schedule)
            {
                Card = _card;
                CardName = _card.AccentedName;
                Owner = _owner;
                Actions = _actions;
                Config = _config;
                EffectZone = _effectZone;
                FixedCellOrNull = _fixedCellOrNull;
                Resolution = _resolution;
                Subscription = new TriggerSubscription(_schedule, _owner.IsTakingTurn);
            }
        }

        private readonly CombatManager m_combatManager;
        private readonly List<ActiveEffect> m_activeEffects = new();
        private readonly List<ActiveEffect> m_pendingActivations = new();
        private int m_cardsResolving;
        private bool m_isResolvingActivations;

        public bool IsResolving => m_isResolvingActivations || (m_pendingActivations.Count > 0 && m_cardsResolving == 0);

        public TriggeredEffects(CombatManager _combatManager)
        {
            m_combatManager = _combatManager;
        }

        public void AddPower(CardInstance _card, Entity _owner)
        {
            if (!_card.IsPower)
                throw new InvalidOperationException($"{_card} is not a power card.");

            Register(new ActiveEffect(_card, _owner, _card.Actions, _card.Config.PowerEffect, _card.EffectZone, null, new CardResolution(), _card.PowerSchedule));
        }

        public void Add(CardActionContext _context, IReadOnlyList<CardAction> _actions, EffectConfig _config, TriggerSchedule _schedule, bool _staysOnTargetCell)
        {
            GridCell _fixedCellOrNull = _staysOnTargetCell ? _context.TargetCell : null;
            Register(new ActiveEffect(_context.Card, _context.Caster, _actions, _config, _context.EffectZone, _fixedCellOrNull, _context.Resolution.Copy(), _schedule));
        }

        public void RemoveAllOwnedBy(Entity _owner)
        {
            RemoveAll(_effect => _effect.Owner == _owner);
            m_pendingActivations.RemoveAll(_effect => _effect.Owner == _owner);
        }

        public void Clear()
        {
            RemoveAll(_effect => true);
            m_pendingActivations.Clear();
        }

        public void CollectTooltips(Entity _owner, List<TooltipContent> _tooltips)
        {
            var _effects = GetAllOwnedBy(_owner).GroupBy(_effect => (
                name: _effect.CardName,
                config: _effect.Config,
                body: CardText.BuildTriggeredEffectBody(_effect.Subscription.RemainingSchedule, _effect.Actions, _owner)));

            foreach (var _copies in _effects)
            {
                string _count = _copies.Count() > 1 ? $" x{_copies.Count()}" : string.Empty;
                string _icon = AccentWordLibrary.Instance.BuildIconTag(_copies.Key.config.Icon);
                _tooltips.Add(new TooltipContent(_copies.Key.name + _count + _icon, _copies.Key.body));
            }
        }

        public void QueueTurnStart(Entity _owner)
        {
            List<ActiveEffect> _owned = GetAllOwnedBy(_owner);

            foreach (ActiveEffect _effect in _owned)
                _effect.Subscription.BeginOwnerTurn();

            QueueActivations(_owned, _subscription => _subscription.TryActivate(CardTrigger.OwnerTurnStart));

            foreach (ActiveEffect _effect in _owned)
                _effect.Subscription.CompleteOwnerTurnStart();

            RemoveAllOver();
        }

        public void QueueTurnEnd(Entity _owner)
        {
            QueueActivations(GetAllOwnedBy(_owner), _subscription => _subscription.TryActivate(CardTrigger.OwnerTurnEnd));
        }

        public void ExpireAtTurnEnd(Entity _owner)
        {
            foreach (ActiveEffect _effect in GetAllOwnedBy(_owner))
                _effect.Subscription.EndOwnerTurn();

            RemoveAllOver();
        }

        public void QueueUnitDeath()
        {
            QueueActivations(m_activeEffects, _subscription => _subscription.TryActivate(CardTrigger.UnitDeath));
        }

        public void QueueCardPlayed(CardInstance _card, Entity _caster)
        {
            QueueActivations(GetAllOwnedBy(_caster), _subscription => _subscription.TryActivateOnCardPlayed(_card.Type));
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

        private List<ActiveEffect> GetAllOwnedBy(Entity _owner)
        {
            return m_activeEffects.FindAll(_effect => _effect.Owner == _owner);
        }

        private void QueueActivations(List<ActiveEffect> _effects, Predicate<TriggerSubscription> _tryActivate)
        {
            m_pendingActivations.AddRange(_effects.FindAll(_effect => _tryActivate(_effect.Subscription)));
            RemoveAllOver();
        }

        private void RemoveAllOver()
        {
            RemoveAll(_effect => _effect.Subscription.IsOver);
        }

        private void Register(ActiveEffect _effect)
        {
            m_activeEffects.Add(_effect);
            RefreshHUD(_effect.Owner);
        }

        private void RemoveAll(Predicate<ActiveEffect> _match)
        {
            List<ActiveEffect> _removed = m_activeEffects.FindAll(_match);
            m_activeEffects.RemoveAll(_match);

            foreach (Entity _owner in _removed.Select(_effect => _effect.Owner).Distinct())
                RefreshHUD(_owner);
        }

        private void RefreshHUD(Entity _owner)
        {
            if (!_owner.TryGetModule(out EntityHUDModule _hud))
                return;

            IEnumerable<TriggeredEffectIcon> _icons = GetAllOwnedBy(_owner)
                .GroupBy(_effect => _effect.Actions)
                .Select(_copies => new TriggeredEffectIcon(_copies.First().Config.Icon, _copies.Count()));

            _hud.ShowTriggeredEffects(_icons);
        }

        private IEnumerator ActivatePending()
        {
            m_isResolvingActivations = true;

            try
            {
                while (m_pendingActivations.Count > 0)
                {
                    ActiveEffect _effect = m_pendingActivations[0];
                    m_pendingActivations.RemoveAt(0);

                    IEnumerator _activation = Activate(_effect);
                    while (_activation.MoveNext())
                        yield return _activation.Current;
                }
            }
            finally
            {
                m_isResolvingActivations = false;
            }
        }

        private IEnumerator Activate(ActiveEffect _effect)
        {
            GridCell _cell = _effect.FixedCellOrNull != null ? _effect.FixedCellOrNull : CardExecutor.GetEffectiveCell(_effect.Owner);
            CardActionContext _context = CardExecutor.CreateTriggeredContext(m_combatManager, _effect.Card, _effect.Actions, _effect.EffectZone, _effect.Owner, _cell, _effect.Resolution.Copy());

            IEnumerator _release = CardExecutor.ApplyOnRelease(_context);
            while (_release.MoveNext())
                yield return _release.Current;

            IEnumerator _arrival = CardExecutor.ApplyOnArrival(_context);
            while (_arrival.MoveNext())
                yield return _arrival.Current;
        }
    }
}
