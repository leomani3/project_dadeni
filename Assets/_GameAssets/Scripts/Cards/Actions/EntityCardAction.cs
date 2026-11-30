using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    public enum CardActionTargets
    {
        EffectZone = 0,
        Self = 1
    }

    [Serializable]
    public abstract class EntityCardAction : CardAction
    {
        [SerializeField] private CardActionTargets m_targets = CardActionTargets.EffectZone;
        [SerializeField] private Team m_targetTeams = Team.Ally | Team.Enemy;

        public CardActionTargets Targets => m_targets;
        public Team TargetTeams => m_targetTeams;

        public override bool TargetsCaster => m_targets == CardActionTargets.Self;
        public sealed override string DescriptionFormat => TargetsCaster ? SelfDescriptionFormat : EffectZoneDescriptionFormat;

        protected abstract string EffectZoneDescriptionFormat { get; }
        protected abstract string SelfDescriptionFormat { get; }

        public bool CanAffect(Entity _entity)
        {
            return _entity != null && _entity.TryGetModule(out EntityTeamModule _teamModule) && _teamModule.BelongsTo(m_targetTeams);
        }

        public override void ApplyToCaster(CardActionContext _context)
        {
            if (m_targets == CardActionTargets.Self)
                ApplyTo(_context.Caster, _context);
        }

        public override bool Affects(Entity _entity)
        {
            return m_targets == CardActionTargets.EffectZone && CanAffect(_entity);
        }

        public override void ApplyToEntity(Entity _entity, CardActionContext _context)
        {
            if (Affects(_entity))
                ApplyTo(_entity, _context);
        }

        protected abstract void PreviewOn(UnitOutcomePreview _unit, UnitOutcomePreview _caster);

        public sealed override void Preview(CardOutcomePreview _preview)
        {
            if (TargetsCaster)
            {
                PreviewOn(_preview.Caster, _preview.Caster);
                return;
            }

            foreach (UnitOutcomePreview _unit in _preview.UnitsInEffectZone)
            {
                if (Affects(_unit.Entity))
                    PreviewOn(_unit, _preview.Caster);
            }
        }

        protected virtual float? AmountBeforeStatusEffects => null;

        protected virtual float ModifyAmountByStatusEffects(Entity _caster, Entity _targetOrNull)
        {
            throw new NotSupportedException($"{GetType().Name} has an amount but does not say how status effects modify it.");
        }

        public sealed override CardAmountPreview? PreviewFirstDescriptionValue(Entity _caster, IReadOnlyList<Entity> _entitiesInEffectZone)
        {
            float? _amount = AmountBeforeStatusEffects;

            if (!_amount.HasValue)
                return null;

            return new CardAmountPreview(ToAppliedAmount(_amount.Value), ComputeDisplayedAmount(_caster, _entitiesInEffectZone));
        }

        private int ComputeDisplayedAmount(Entity _caster, IReadOnlyList<Entity> _entitiesInEffectZone)
        {
            if (TargetsCaster)
                return ComputeAmountOn(_caster, _caster);

            int _amountWithoutTarget = ComputeAmountOn(_caster, null);
            bool _ignoresAllies = AffectsAnyOpponent(_caster, _entitiesInEffectZone);
            int? _sharedAmount = null;

            for (int i = 0; i < _entitiesInEffectZone.Count; i++)
            {
                Entity _entity = _entitiesInEffectZone[i];

                if (!Affects(_entity) || (_ignoresAllies && !AreOpponents(_caster, _entity)))
                    continue;

                int _amount = ComputeAmountOn(_caster, _entity);

                if (_sharedAmount.HasValue && _sharedAmount.Value != _amount)
                    return _amountWithoutTarget;

                _sharedAmount = _amount;
            }

            return _sharedAmount ?? _amountWithoutTarget;
        }

        private int ComputeAmountOn(Entity _caster, Entity _targetOrNull)
        {
            return ToAppliedAmount(ModifyAmountByStatusEffects(_caster, _targetOrNull));
        }

        private bool AffectsAnyOpponent(Entity _caster, IReadOnlyList<Entity> _entities)
        {
            for (int i = 0; i < _entities.Count; i++)
            {
                if (Affects(_entities[i]) && AreOpponents(_caster, _entities[i]))
                    return true;
            }

            return false;
        }

        private static bool AreOpponents(Entity _first, Entity _second)
        {
            _first.TryGetModule(out EntityTeamModule _firstTeam);
            _second.TryGetModule(out EntityTeamModule _secondTeam);
            return _firstTeam.Team != _secondTeam.Team;
        }

        private static int ToAppliedAmount(float _amount)
        {
            return Mathf.Max(0, Mathf.FloorToInt(_amount));
        }

        protected abstract void ApplyTo(Entity _entity, CardActionContext _context);
    }
}
