using System;
using System.Collections;
using System.Collections.Generic;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Combat;
using Deckbuilder.Grid;
using UnityEngine;
using Utils;

namespace Deckbuilder.Actions
{
    public class PlayCardAction : IEntityAction
    {
        private readonly CombatManager m_combatManager;
        private readonly CardInstance m_card;
        private readonly Entity m_caster;
        private readonly GridCell m_targetCell;
        private readonly bool m_isFromDeck;
        private CardActionContext m_context;
        private bool m_isResolved;
        private bool m_hasAppliedRelease;
        private int m_projectilesInFlight;
        private int m_runningEffects;

        public PlayCardAction(CombatManager _combatManager, CardInstance _card, Entity _caster, GridCell _targetCell, bool _isFromDeck = true)
        {
            m_isFromDeck = _isFromDeck;
            m_combatManager = _combatManager;
            m_card = _card;
            m_caster = _caster;
            m_targetCell = _targetCell;
        }

        public IEnumerator Execute()
        {
            while (m_combatManager.IsCombatRunning && m_combatManager.TriggeredEffects.IsResolving)
                yield return null;

            if (!m_combatManager.IsCombatRunning)
                yield break;

            m_combatManager.TriggeredEffects.BeginCardResolution();
            m_runningEffects = 1;

            if (CardExecutor.NeedsPlayerChoiceOnRelease(m_card) && TryResolve())
            {
                m_hasAppliedRelease = true;
                StartEffects(CardExecutor.ApplyOnRelease(m_context));

                while (m_combatManager.IsCombatRunning && m_runningEffects > 1)
                    yield return null;

                if (!m_combatManager.IsCombatRunning)
                    yield break;
            }

            if (m_caster.TryGetModule(out EntityCombatMoverModule _combatMover))
                _combatMover.FaceTowards(m_targetCell.transform.position);

            m_caster.TryGetModule(out EntityAnimationModule _animationModule);
            yield return _animationModule.PlayCast(m_card.Type, m_card.Rules.CastStyle, _move => Release(_move, _animationModule));

            while (m_combatManager.IsCombatRunning && m_runningEffects > 0)
                yield return null;

            while (m_combatManager.IsCombatRunning && m_isResolved && IsAnyUnitBeingDisplaced())
                yield return null;

            if (m_isFromDeck)
                m_combatManager.Deck.FinishPlaying(m_card);
        }

        private bool IsAnyUnitBeingDisplaced()
        {
            foreach (Entity _unit in m_context.Targets.Units)
            {
                if (_unit != null && _unit.TryGetModule(out EntityCombatMoverModule _mover) && _mover.IsBeingDisplaced)
                    return true;
            }

            return false;
        }

        private bool TryResolve()
        {
            if (m_isResolved)
                return true;

            m_isResolved = CardExecutor.TryResolve(m_combatManager, m_card, m_caster, m_targetCell, out m_context);

            if (m_isResolved)
                m_combatManager.TriggeredEffects.QueueCardPlayed(m_card, m_caster);
            else
                m_caster.LogWarning($"Failed to play '{m_card.Title}' on {m_targetCell.name}.");

            return m_isResolved;
        }

        private void Release(AnimationMove _move, EntityAnimationModule _casterAnimation)
        {
            if (!m_combatManager.IsCombatRunning)
                return;

            if (TryResolve())
                StartEffects(ApplyEffects(_move, _casterAnimation));

            EndEffects();
        }

        private IEnumerator ApplyEffects(AnimationMove _move, EntityAnimationModule _casterAnimation)
        {
            if (!m_hasAppliedRelease)
            {
                IEnumerator _release = CardExecutor.ApplyOnRelease(m_context);
                while (_release.MoveNext())
                    yield return _release.Current;
            }

            if (_move.Delivery == ImpactDelivery.Instant)
            {
                IEnumerator _arrival = CardExecutor.ApplyOnArrival(m_context);
                while (_arrival.MoveNext())
                    yield return _arrival.Current;

                yield break;
            }

            LaunchProjectiles(_move, _casterAnimation.CastOrigin.position);
        }

        private void LaunchProjectiles(AnimationMove _move, Vector3 _origin)
        {
            List<Entity> _targets = CardExecutor.GetAffectedEntities(m_context);

            if (_move.Delivery == ImpactDelivery.ProjectileToTargetCell || _targets.Count == 0)
            {
                LaunchProjectile(_move.Projectile, _origin, m_targetCell.transform.position, Vector3.up, () => StartEffects(CardExecutor.ApplyOnArrival(m_context)));
                return;
            }

            m_projectilesInFlight = _targets.Count;

            foreach (Entity _target in _targets)
            {
                _target.TryGetModule(out EntityAnimationModule _targetAnimation);
                Vector3 _hitPoint = _targetAnimation.HitPoint.position;
                Vector3 _impactNormal = Vector3.ProjectOnPlane(_origin - _hitPoint, Vector3.up).normalized;

                LaunchProjectile(_move.Projectile, _origin, _hitPoint, _impactNormal, () =>
                {
                    CardExecutor.ApplyToEntity(m_context, _target);

                    if (--m_projectilesInFlight == 0)
                        StartEffects(CardExecutor.ApplyOnLastArrival(m_context));
                });
            }
        }

        private void LaunchProjectile(Projectile _prefab, Vector3 _from, Vector3 _to, Vector3 _impactNormal, Action _onArrival)
        {
            m_runningEffects++;

            Projectile _projectile = UnityEngine.Object.Instantiate(_prefab, _from, Quaternion.identity);
            _projectile.Launch(_from, _to, _impactNormal, () =>
            {
                if (!m_combatManager.IsCombatRunning)
                    return;

                _onArrival();
                EndEffects();
            });
        }

        private void StartEffects(IEnumerator _effects)
        {
            m_runningEffects++;
            m_combatManager.StartCoroutine(RunEffects(_effects));
        }

        private IEnumerator RunEffects(IEnumerator _effects)
        {
            try
            {
                while (_effects.MoveNext())
                    yield return _effects.Current;
            }
            finally
            {
                EndEffects();
            }
        }

        private void EndEffects()
        {
            if (--m_runningEffects > 0)
                return;

            if (m_isResolved && m_isFromDeck)
                m_combatManager.Deck.CountAsPlayed(m_card);

            m_combatManager.TriggeredEffects.EndCardResolution();
        }
    }
}
