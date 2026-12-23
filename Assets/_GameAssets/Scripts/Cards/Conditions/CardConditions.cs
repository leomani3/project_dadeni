using System;
using System.Linq;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Effects;
using Deckbuilder.Grid;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.Cards.Conditions
{
    [Serializable]
    public abstract class CardCondition
    {
        public abstract string Clause { get; }
    }

    [Serializable]
    public abstract class UnitCondition : CardCondition
    {
        [SerializeField, Tooltip("Target: only the units that meet the condition receive the actions. Actions on yourself or on cards apply once if any unit of the effect zone meets it.")] private ConditionSubject m_subject = ConditionSubject.Caster;
        [SerializeField, Tooltip("Which units count as targets.")] private Team m_targetTeams = Team.Ally | Team.Enemy;

        public virtual bool UsesSubject => true;
        public virtual bool IsMetByDeadUnit => false;
        public ConditionSubject Subject => UsesSubject ? m_subject : ConditionSubject.Target;
        public bool ChecksTarget => Subject == ConditionSubject.Target;

        public bool CanCheck(Entity _target)
        {
            _target.TryGetModule(out EntityTeamModule _team);
            return _team.BelongsTo(m_targetTeams);
        }

        public abstract bool IsMet(UnitOutcomePreview _unit);
    }

    [Serializable]
    public class BlockCondition : UnitCondition
    {
        [SerializeField] private NumberComparison m_comparison = NumberComparison.Exactly;
        [SerializeField, Min(0)] private int m_block;

        public override string Clause => ConditionWording.GetAmountClause(Subject, "block", m_comparison, m_block);

        public override bool IsMet(UnitOutcomePreview _unit)
        {
            return m_comparison.IsMet(_unit.Block, m_block);
        }
    }

    [Serializable]
    public class HealthCondition : UnitCondition
    {
        [SerializeField] private NumberComparison m_comparison = NumberComparison.AtMost;
        [SerializeField, Range(0, 100)] private int m_percent = 50;

        public override string Clause => ConditionWording.GetHealthClause(Subject, m_comparison, m_percent);

        public override bool IsMet(UnitOutcomePreview _unit)
        {
            return m_comparison.IsMet(_unit.Health * 100f, _unit.MaxHealth * m_percent);
        }
    }

    [Serializable]
    public class EffectCondition : UnitCondition
    {
        [SerializeField, Required] private EffectConfig m_effect;
        [SerializeField] private NumberComparison m_comparison = NumberComparison.AtLeast;
        [SerializeField] private int m_amount = 1;

        public override string Clause => ConditionWording.GetAmountClause(Subject, m_effect.DisplayName, m_comparison, m_amount);

        public override bool IsMet(UnitOutcomePreview _unit)
        {
            _unit.Effects.TryGetValue(m_effect, out int _amount);
            return m_comparison.IsMet(_amount, m_amount);
        }
    }

    [Serializable]
    public class OpponentDistanceCondition : UnitCondition
    {
        [SerializeField, Min(1)] private int m_minDistance = 3;

        public override string Clause => $"no opponent is within {m_minDistance - 1} cells";

        public override bool IsMet(UnitOutcomePreview _unit)
        {
            _unit.Entity.TryGetModule(out EntityCombatMoverModule _mover);
            return !_mover.Grid.Cells.Any(_cell => _cell.Occupant != null && EntityCardAction.AreOpponents(_unit.Entity, _cell.Occupant) && GridShapeUtility.ManhattanDistance(_unit.Coordinate, _cell.Coordinate) < m_minDistance);
        }
    }

    [Serializable]
    public class ResourceCondition : UnitCondition
    {
        [SerializeField, Required] private ActionResourceConfig m_resource;
        [SerializeField] private NumberComparison m_comparison = NumberComparison.AtLeast;
        [SerializeField, Min(0)] private int m_amount = 1;

        public override string Clause => ConditionWording.GetAmountClause(Subject, m_resource.BuildIcons(1), m_comparison, m_amount);

        public override bool IsMet(UnitOutcomePreview _unit)
        {
            return m_comparison.IsMet(_unit.GetRemaining(m_resource), m_amount);
        }
    }

    [Serializable]
    public class KillCondition : UnitCondition
    {
        public override bool UsesSubject => false;
        public override bool IsMetByDeadUnit => true;
        public override string Clause => ConditionWording.GetKillClause();

        public override bool IsMet(UnitOutcomePreview _unit)
        {
            return false;
        }
    }

    [Serializable]
    public abstract class DeckCondition : CardCondition
    {
        [SerializeField] private CardTypeFilter m_typeFilter = CardTypeFilter.Any;
        [SerializeField] private NumberComparison m_comparison = NumberComparison.Exactly;
        [SerializeField, Min(0)] private int m_count;

        protected CardTypeFilter TypeFilter => m_typeFilter;
        protected NumberComparison Comparison => m_comparison;
        protected int Count => m_count;

        public abstract bool IsMet(CombatDeck _deck, CardInstance _aimedCardOrNull);

        protected bool Matches(CardType _type)
        {
            return CardSelectionRule.Matches(m_typeFilter, _type);
        }
    }

    [Serializable]
    public class PileCondition : DeckCondition
    {
        [SerializeField] private CardPileType m_pile = CardPileType.Hand;

        public override string Clause => ConditionWording.GetPileClause(m_pile, TypeFilter, Comparison, Count);

        public override bool IsMet(CombatDeck _deck, CardInstance _aimedCardOrNull)
        {
            int _matchingCount = _deck.GetSelectableCardsTopFirst(m_pile).Count(_card => _card != _aimedCardOrNull && Matches(_card.Type));
            return Comparison.IsMet(_matchingCount, Count);
        }
    }

    [Serializable]
    public class CardsPlayedCondition : DeckCondition
    {
        public override string Clause => ConditionWording.GetPlayedClause(TypeFilter, Comparison, Count);

        public override bool IsMet(CombatDeck _deck, CardInstance _aimedCardOrNull)
        {
            return Comparison.IsMet(_deck.TypesPlayedThisTurn.Count(Matches), Count);
        }
    }
}
