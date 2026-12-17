using System.Collections.Generic;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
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

        public EnemyIntent(EnemyAbility _ability, Entity _targetOrNull, GridCell _lockedCellOrNull)
        {
            Ability = _ability;
            Card = new CardInstance(_ability, false);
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
        [SerializeField] private EnemyPatternOrder m_order;

        private int m_nextIndex;
        private EnemyAbility m_lastAbility;
        private string m_value = string.Empty;

        public EnemyIntent Intent { get; private set; }
        public bool IsFallingBack { get; private set; }
        public int Order { get; private set; }

        private void Reset()
        {
            m_hud = GetComponent<EntityHUDModule>();
        }

        public override void OnCombatEnter()
        {
            base.OnCombatEnter();

            m_nextIndex = 0;
            m_lastAbility = null;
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

        public EnemyAbility TakeNextAbility(RandomStream _random)
        {
            EnemyAbility _ability;

            if (m_order == EnemyPatternOrder.RandomNoRepeat && m_pattern.Count > 1)
            {
                List<EnemyAbility> _candidates = m_pattern.FindAll(_candidate => _candidate != m_lastAbility);
                _ability = _random.Pick(_candidates);
            }
            else
            {
                _ability = m_pattern[m_nextIndex % m_pattern.Count];
                m_nextIndex++;
            }

            m_lastAbility = _ability;
            return _ability;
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

        public void ShowForecast(int _order, bool _isFallingBack, string _value)
        {
            Order = _order;
            m_value = _value;
            IsFallingBack = _isFallingBack;

            if (_isFallingBack && Intent.Ability.Fallback == null)
            {
                m_hud.HideIntent();
                return;
            }

            EnemyAbility _shown = _isFallingBack ? Intent.Ability.Fallback : Intent.Ability;
            m_hud.ShowIntent(_shown.IntentIcon, _value, _order);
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
            string _target = DescribeTarget(_targetOrNull);

            switch (_ability.Actions.Count > 0 ? _ability.Actions[0] : null)
            {
                case DealDamageCardAction:
                    string _attacked = _ability.Target == EnemyAbilityTarget.MarkedCells ? "the marked cells" : _target;
                    return $"Intends to attack {_attacked}{WithValue(" for {0} damage")}.";

                case GainBlockCardAction:
                    return $"Intends to give{WithValue(" {0}")} block.";

                case ApplyEffectCardAction _applyEffect:
                    return _applyEffect.Effect.IsDebuff ? $"Intends to debuff {_target}." : "Intends to buff.";

                default:
                    return "Intends to act.";
            }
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
