using System;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    public enum CardActionTargets
    {
        EffectZone = 0,
        Self = 1,
        AllEnemies = 2,
        AllAllies = 3,
        AllUnits = 4
    }

    [Serializable]
    public abstract class EntityCardAction : CardAction
    {
        [SerializeField] private CardActionTargets m_targets = CardActionTargets.EffectZone;
        [SerializeField] private Team m_targetTeams = Team.Ally | Team.Enemy;

        public CardActionTargets Targets => m_targets;
        public Team TargetTeams => m_targetTeams;
        public bool UsesTargetTeams => m_targets == CardActionTargets.EffectZone;

        public override bool TargetsCaster => m_targets == CardActionTargets.Self;
        public sealed override string DescriptionFormat => m_targets switch
        {
            CardActionTargets.EffectZone => EffectZoneDescriptionFormat,
            CardActionTargets.Self => SelfDescriptionFormat,
            CardActionTargets.AllEnemies => GetGroupDescriptionFormat("all enemies"),
            CardActionTargets.AllAllies => GetGroupDescriptionFormat("all allies"),
            CardActionTargets.AllUnits => GetGroupDescriptionFormat("all units"),
            _ => throw new ArgumentOutOfRangeException(nameof(m_targets), m_targets, "These targets have no description.")
        };

        protected abstract string EffectZoneDescriptionFormat { get; }
        protected abstract string SelfDescriptionFormat { get; }

        protected abstract string GetGroupDescriptionFormat(string _group);

        public bool CanAffect(Entity _entity)
        {
            return _entity != null && _entity.TryGetModule(out EntityTeamModule _teamModule) && _teamModule.BelongsTo(m_targetTeams);
        }

        public override void ApplyToCaster(CardActionContext _context)
        {
            if (m_targets == CardActionTargets.Self)
                ApplyTo(_context.Caster, _context);
        }

        public override bool Affects(Entity _entity, CardTargets _targets)
        {
            switch (m_targets)
            {
                case CardActionTargets.EffectZone:
                    return _targets.IsInEffectZone(_entity) && CanAffect(_entity);

                case CardActionTargets.AllEnemies:
                    return AreOpponents(_targets.Caster, _entity);

                case CardActionTargets.AllAllies:
                    return !AreOpponents(_targets.Caster, _entity);

                case CardActionTargets.AllUnits:
                    return true;

                default:
                    return false;
            }
        }

        public override void ApplyToEntity(Entity _entity, CardActionContext _context)
        {
            if (Affects(_entity, _context.Targets))
                ApplyTo(_entity, _context);
        }

        protected abstract void PreviewOn(UnitOutcomePreview _unit, UnitOutcomePreview _caster);

        public override void Preview(CardOutcomePreview _preview)
        {
            if (TargetsCaster)
            {
                if (_preview.IsStepActive)
                    PreviewOn(_preview.Caster, _preview.Caster);

                return;
            }

            foreach (UnitOutcomePreview _unit in _preview.Units)
            {
                if (Affects(_unit.Entity, _preview.Targets) && _preview.IsStepActiveFor(_unit))
                    PreviewOn(_unit, _preview.Caster);
            }
        }

        protected virtual float? AmountBeforeStatusEffects => null;

        protected virtual float ModifyAmountByStatusEffects(CardTargets _targets, Entity _targetOrNull, bool _isAttack)
        {
            throw new NotSupportedException($"{GetType().Name} has an amount but does not say how status effects modify it.");
        }

        public sealed override CardAmountPreview? PreviewFirstDescriptionValue(CardTargets _targets, bool _isAttack)
        {
            float? _amount = AmountBeforeStatusEffects;

            if (!_amount.HasValue)
                return null;

            return new CardAmountPreview(ToAppliedAmount(_amount.Value), ComputeDisplayedAmount(_targets, _isAttack));
        }

        private int ComputeDisplayedAmount(CardTargets _targets, bool _isAttack)
        {
            Entity _caster = _targets.Caster;

            if (TargetsCaster)
                return ComputeAmountOn(_targets, _caster, _isAttack);

            int _amountWithoutTarget = ComputeAmountOn(_targets, null, _isAttack);
            bool _ignoresAllies = AffectsAnyOpponent(_targets);
            int? _sharedAmount = null;

            foreach (Entity _entity in _targets.Units)
            {
                if (!Affects(_entity, _targets) || (_ignoresAllies && !AreOpponents(_caster, _entity)))
                    continue;

                int _amount = ComputeAmountOn(_targets, _entity, _isAttack);

                if (_sharedAmount.HasValue && _sharedAmount.Value != _amount)
                    return _amountWithoutTarget;

                _sharedAmount = _amount;
            }

            return _sharedAmount ?? _amountWithoutTarget;
        }

        private int ComputeAmountOn(CardTargets _targets, Entity _targetOrNull, bool _isAttack)
        {
            return ToAppliedAmount(ModifyAmountByStatusEffects(_targets, _targetOrNull, _isAttack));
        }

        private bool AffectsAnyOpponent(CardTargets _targets)
        {
            foreach (Entity _entity in _targets.Units)
            {
                if (Affects(_entity, _targets) && AreOpponents(_targets.Caster, _entity))
                    return true;
            }

            return false;
        }

        public static bool AreOpponents(Entity _first, Entity _second)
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
