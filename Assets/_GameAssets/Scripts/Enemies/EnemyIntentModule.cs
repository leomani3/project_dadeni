using System;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Combat;
using Deckbuilder.EnemyAI;
using Deckbuilder.Grid;
using Deckbuilder.UI;
using Sirenix.OdinInspector;
using UnityEngine;
using Utils;

namespace Deckbuilder.Enemies
{
    public class EnemyIntent
    {
        public readonly EnemyAbility Ability;
        public readonly CardInstance Card;
        public readonly CardInstance FallbackCardOrNull;
        public readonly Entity TargetOrNull;
        public readonly GridCell LockedCellOrNull;

        public AbilityGeometry Geometry => Ability.GetGeometry(Card.EffectZone);

        public EnemyIntent(EnemyAbility _ability, Entity _targetOrNull, GridCell _lockedCellOrNull, ZoneDefinition _effectZoneOverrideOrNull)
        {
            Ability = _ability;
            Card = new CardInstance(_ability, false) { EffectZoneOverrideOrNull = _effectZoneOverrideOrNull };
            FallbackCardOrNull = _ability.Fallback != null ? new CardInstance(_ability.Fallback, false) : null;
            TargetOrNull = _targetOrNull;
            LockedCellOrNull = _lockedCellOrNull;
        }
    }

    [RequireComponent(typeof(EntityHUDModule))]
    public class EnemyIntentModule : EntityModule
    {
        [SerializeField, Required] private EntityHUDModule m_hud;
        [SerializeField, Required] private List<EnemyAbility> m_pattern = new();
        [SerializeField, Tooltip("Scored: the first ability is the one used when no other is worth anything.")] private EnemyPatternOrder m_order;
        [SerializeField, Tooltip("Applied to the enemy itself when it enters the fight. Only their actions on Self count.")] private List<EnemyAbility> m_passives = new();

        private readonly Dictionary<EnemyAbility, int> m_lastUsedTurns = new();
        private readonly Dictionary<EnemyAbility, int> m_useCounts = new();
        private int m_turn;
        private int m_nextIndex;
        private EnemyAbility m_lastAbility;
        private bool m_fellBackLastTurn;
        private string m_value = string.Empty;

        public EnemyIntent Intent { get; private set; }
        public bool IsFallingBack { get; private set; }

        private void Reset()
        {
            m_hud = GetComponent<EntityHUDModule>();
        }

        public override void OnCombatEnter()
        {
            base.OnCombatEnter();

            m_nextIndex = 0;
            m_turn = 0;
            m_lastUsedTurns.Clear();
            m_useCounts.Clear();
            m_lastAbility = null;
            m_fellBackLastTurn = false;
            ClearIntent();
        }

        public override void OnCombatExit()
        {
            base.OnCombatExit();

            ClearIntent();
        }

        public override void Cleanup()
        {
            base.Cleanup();

            Intent = null;
        }

        public void ApplyPassives(CombatManager _combatManager)
        {
            foreach (EnemyAbility _passive in m_passives)
            {
                CardActionContext _context = CardExecutor.CreateTriggeredContext(_combatManager, new CardInstance(_passive, false), _passive.Actions, _passive.EffectZone, Owner, CardExecutor.GetEffectiveCell(Owner), new CardResolution());

                foreach (CardAction _action in _passive.Actions)
                    _action.ApplyToCaster(_context);
            }
        }

        public int CountPreviousUses(EnemyAbility _ability)
        {
            return m_useCounts[_ability] - 1;
        }

        public EnemyAbility TakeNextAbility(RandomStream _random, Func<EnemyAbility, IntentSituation> _describeSituation)
        {
            EnemyAbility _ability;
            m_turn++;

            if (m_order == EnemyPatternOrder.Scored)
            {
                _ability = m_pattern[IntentScoring.Choose(m_pattern.ConvertAll(_candidate => _candidate.Scoring), m_pattern.ConvertAll(_candidate => CompleteSituation(_candidate, _describeSituation(_candidate))), _random)];
            }
            else if (m_order == EnemyPatternOrder.RandomNoRepeat && m_pattern.Count > 1)
            {
                List<EnemyAbility> _candidates = m_pattern.FindAll(_candidate => _candidate != m_lastAbility);

                if (m_fellBackLastTurn && m_pattern.Exists(_candidate => _candidate.Target != EnemyAbilityTarget.Self))
                    _candidates = m_pattern.FindAll(_candidate => _candidate.Target != EnemyAbilityTarget.Self);

                _ability = _random.Pick(_candidates);
            }
            else
            {
                List<bool> _isSelfAbility = m_pattern.ConvertAll(_candidate => _candidate.Target == EnemyAbilityTarget.Self);
                int _index = EnemyPlanner.ChoosePatternIndex(_isSelfAbility, m_nextIndex, m_fellBackLastTurn);
                _ability = m_pattern[_index];
                m_nextIndex = _index + 1;
            }

            m_useCounts.TryGetValue(_ability, out int _useCount);
            m_useCounts[_ability] = _useCount + 1;
            m_lastUsedTurns[_ability] = m_turn;
            m_lastAbility = _ability;
            return _ability;
        }

        private IntentSituation CompleteSituation(EnemyAbility _ability, IntentSituation _situation)
        {
            _situation.Turn = m_turn;
            _situation.LastUsedTurn = m_lastUsedTurns.TryGetValue(_ability, out int _lastUsedTurn) ? _lastUsedTurn : null;

            if (m_fellBackLastTurn && _ability.Target == EnemyAbilityTarget.Self)
                _situation.Factor = 0f;

            return _situation;
        }

        public void RecordTurn(bool _fellBack)
        {
            m_fellBackLastTurn = _fellBack;
        }

        public void SetIntent(EnemyIntent _intent)
        {
            Intent = _intent;
            IsFallingBack = false;
        }

        public void ClearIntent()
        {
            Intent = null;
            IsFallingBack = false;
            m_hud.HideIntent();
        }

        public void ShowForecast(bool _isFallingBack, string _value)
        {
            m_value = _value;
            IsFallingBack = _isFallingBack;

            if (_isFallingBack && Intent.Ability.Fallback == null)
            {
                m_hud.HideIntent();
                return;
            }

            EnemyAbility _shown = _isFallingBack ? Intent.Ability.Fallback : Intent.Ability;
            m_hud.ShowIntent(_shown.IntentIcon, _value);
        }

        public void HideForecast()
        {
            m_hud.HideIntent();
        }

        public void CollectTooltips(List<TooltipContent> _tooltips)
        {
            if (Intent == null)
                return;

            EnemyAbility _fallback = Intent.Ability.Fallback;

            if (IsFallingBack && _fallback == null)
                return;

            if (IsFallingBack)
            {
                _tooltips.Insert(0, new TooltipContent(_fallback.Title, DescribeIntent(_fallback, Owner)));
                return;
            }

            _tooltips.Insert(0, new TooltipContent(Intent.Ability.Title, DescribeIntent(Intent.Ability, Intent.TargetOrNull)));
        }

        private string DescribeIntent(EnemyAbility _ability, Entity _targetOrNull)
        {
            if (!string.IsNullOrEmpty(_ability.IntentSentence))
                return string.Format(_ability.IntentSentence, m_value);

            string _target = DescribeTarget(_targetOrNull);

            switch (_ability.Actions.Count > 0 ? _ability.Actions[0] : null)
            {
                case DealDamageCardAction:
                    string _attacked = _ability.Target == EnemyAbilityTarget.MarkedCells ? "the marked cells" : _target;
                    return $"Intends to attack {_attacked}{WithValue(" for {0} damage")}{DescribeDisplacement(_ability, _target)}.";

                case GainBlockCardAction:
                    return $"Intends to give{WithValue(" {0}")} block.";

                case ApplyEffectCardAction _applyEffect:
                    return _applyEffect.Effect.IsDebuff ? $"Intends to debuff {_target}." : "Intends to buff.";

                default:
                    return "Intends to act.";
            }
        }

        private static string DescribeDisplacement(EnemyAbility _ability, string _target)
        {
            DisplaceCardAction _displacement = _ability.Actions.OfType<DisplaceCardAction>().FirstOrDefault();

            if (_displacement == null)
                return string.Empty;

            return _displacement.Kind == DisplacementKind.Pull ? $" and pull {_target}" : $" and push {_target}";
        }

        private string DescribeTarget(Entity _targetOrNull)
        {
            if (_targetOrNull == null || _targetOrNull == Owner)
                return "itself";

            _targetOrNull.TryGetModule(out EntityTeamModule _targetTeam);
            Owner.TryGetModule(out EntityTeamModule _ownTeam);
            return _targetTeam.Team != _ownTeam.Team ? "you" : "an ally";
        }

        private string WithValue(string _format)
        {
            return string.IsNullOrEmpty(m_value) ? string.Empty : string.Format(_format, m_value);
        }
    }
}
