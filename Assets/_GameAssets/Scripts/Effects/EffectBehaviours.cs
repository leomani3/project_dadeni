using System;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using UnityEngine;

namespace Deckbuilder.Effects
{
    public enum ModifiedNumber
    {
        DamageDealt = 0,
        DamageTaken = 1,
        BlockGained = 2
    }

    public enum NumberOperation
    {
        Add = 0,
        Percent = 1
    }

    public enum AmountLossTiming
    {
        OwnerTurnStart = 0,
        OwnerTurnEnd = 1,
        OwnerTurnEndIncludingCurrent = 2
    }

    [Serializable]
    public class EffectStep
    {
        [SerializeReference] public CardAction action;
        [Tooltip("On: the action's number is multiplied by the effect's amount. Write 1 to get exactly the amount.")] public bool scalesWithAmount = true;
    }

    [Serializable]
    public abstract class EffectBehaviour
    {
    }

    [Serializable]
    public class ReactToEventBehaviour : EffectBehaviour
    {
        [SerializeField, Tooltip("The event that applies the steps.")] private CardTrigger m_trigger = CardTrigger.OwnerTurnStart;
        [SerializeField, Tooltip("Which played cards count.")] private CardTypeFilter m_playedCardFilter = CardTypeFilter.Any;
        [SerializeField] private List<EffectStep> m_steps = new List<EffectStep>();

        private readonly Dictionary<int, IReadOnlyList<CardAction>> m_actionsByAmount = new Dictionary<int, IReadOnlyList<CardAction>>();

        public CardTrigger Trigger => m_trigger;
        public CardTypeFilter PlayedCardFilter => m_playedCardFilter;
        public bool UsesPlayedCardFilter => m_trigger == CardTrigger.OwnerPlaysCard;

        public bool ReactsTo(CardTrigger _trigger, CardType? _playedCardType)
        {
            return m_trigger == _trigger && (!_playedCardType.HasValue || CardSelectionRule.Matches(m_playedCardFilter, _playedCardType.Value));
        }

        public IReadOnlyList<CardAction> GetActions(int _amount)
        {
            if (!m_actionsByAmount.TryGetValue(_amount, out IReadOnlyList<CardAction> _actions))
            {
                _actions = m_steps.Select(_step => _step.scalesWithAmount ? _step.action.CreateMultiplied(_amount) : _step.action).ToList();
                m_actionsByAmount.Add(_amount, _actions);
            }

            return _actions;
        }

        public void ForgetActions()
        {
            m_actionsByAmount.Clear();
        }
    }

    [Serializable]
    public class ModifyNumberBehaviour : EffectBehaviour
    {
        [SerializeField] private ModifiedNumber m_number;
        [SerializeField, Tooltip("Additions apply before percents.")] private NumberOperation m_operation;
        [SerializeField, Tooltip("Negative to reduce. 100 percent doubles.")] private float m_value = 1f;
        [SerializeField, Tooltip("On: the value is multiplied by the effect's amount.")] private bool m_scalesWithAmount = true;
        [SerializeField, Tooltip("Only for the direct damage of a played Attack card.")] private bool m_attacksOnly;

        public bool UsesAttacksOnly => m_number == ModifiedNumber.DamageDealt;
        public float Value => m_value;

        public void AddTo(NumberModifiers _modifiers, ModifiedNumber _number, int _amount, bool _isAttack)
        {
            if (m_number != _number || (UsesAttacksOnly && m_attacksOnly && !_isAttack))
                return;

            float _value = m_scalesWithAmount ? m_value * _amount : m_value;

            if (m_operation == NumberOperation.Add)
                _modifiers.Add(_value);
            else
                _modifiers.AddPercent(_value);
        }
    }

    [Serializable]
    public class LoseAmountBehaviour : EffectBehaviour
    {
        [SerializeField, Tooltip("OwnerTurnEnd skips the turn it was applied in when that is the owner's turn.")] private AmountLossTiming m_timing = AmountLossTiming.OwnerTurnEnd;

        public AmountLossTiming Timing => m_timing;
    }

    [Serializable]
    public class NegateDebuffsBehaviour : EffectBehaviour
    {
    }

    [Serializable]
    public class PreventMovementBehaviour : EffectBehaviour
    {
    }

    [Serializable]
    public class PreserveOpponentsEffectBehaviour : EffectBehaviour
    {
        [SerializeField, Tooltip("While a living unit has this behaviour, its opponents stop losing this effect each turn.")] private EffectConfig m_effect;

        public EffectConfig Effect => m_effect;
    }

    [Serializable]
    public class GrowBodyBehaviour : EffectBehaviour
    {
        [SerializeField, Tooltip("Added to the size of the model for each point of the effect's amount.")] private float m_scalePerAmount = 0.08f;

        public float ScalePerAmount => m_scalePerAmount;
    }
}
