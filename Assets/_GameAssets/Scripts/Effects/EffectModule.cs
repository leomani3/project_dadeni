using System;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Grid;
using Deckbuilder.Text;
using Deckbuilder.UI;
using UnityEngine;

namespace Deckbuilder.Effects
{
    [RequireComponent(typeof(EntityHealthModule))]
    public class EffectModule : EntityModule
    {
        public Action OnEffectsChanged;
        public Action<EffectConfig, int> OnEffectApplied;

        private readonly List<EffectApplication> m_applications = new List<EffectApplication>();
        private readonly Dictionary<EffectConfig, int> m_activeAmounts = new Dictionary<EffectConfig, int>();
        private readonly HashSet<EffectConfig> m_skippingNextLoss = new HashSet<EffectConfig>();

        public bool IsRooted => m_activeAmounts.Keys.Any(_effect => _effect.PreventsMovement);
        public float BodyScale => 1f + m_activeAmounts.Sum(_active => _active.Key.BodyScalePerAmount * _active.Value);
        public IEnumerable<EffectConfig> PreservedOpponentsEffects => m_activeAmounts.Keys.SelectMany(_effect => _effect.PreservedOpponentsEffects);

        public override void Cleanup()
        {
            base.Cleanup();
            m_applications.Clear();
            m_activeAmounts.Clear();
            m_skippingNextLoss.Clear();
            OnEffectsChanged = null;
            OnEffectApplied = null;
        }

        public override void OnCombatExit()
        {
            base.OnCombatExit();
            RemoveAll();
        }

        public float ModifyDamageDealt(float _damage, bool _isAttack)
        {
            return ModifyDamageDealt(m_activeAmounts, _damage, _isAttack);
        }

        public static float ModifyDamageDealt(IReadOnlyDictionary<EffectConfig, int> _activeAmounts, float _damage, bool _isAttack)
        {
            return Modify(_activeAmounts, ModifiedNumber.DamageDealt, _damage, _isAttack);
        }

        public float ModifyDamageTaken(float _damage)
        {
            return ModifyDamageTaken(m_activeAmounts, _damage);
        }

        public static float ModifyDamageTaken(IReadOnlyDictionary<EffectConfig, int> _activeAmounts, float _damage)
        {
            return Modify(_activeAmounts, ModifiedNumber.DamageTaken, _damage, false);
        }

        public float ModifyBlockGained(float _block)
        {
            return ModifyBlockGained(m_activeAmounts, _block);
        }

        public static float ModifyBlockGained(IReadOnlyDictionary<EffectConfig, int> _activeAmounts, float _block)
        {
            return Modify(_activeAmounts, ModifiedNumber.BlockGained, _block, false);
        }

        public Dictionary<EffectConfig, int> CopyActiveAmounts()
        {
            return new Dictionary<EffectConfig, int>(m_activeAmounts);
        }

        public void Apply(CardActionContext _context, EffectConfig _effect, int _amount, TriggerSchedule _schedule, bool _staysOnTargetCell)
        {
            EffectApplication _application = new EffectApplication(_context, Owner, _effect, _amount, _schedule, _staysOnTargetCell);

            if (_application.HasStarted && (IsAlreadyRunning(_effect) || TryNegate(_application)))
                return;

            m_applications.Add(_application);
            _context.CombatManager.TriggeredEffects.Register(this);

            if (_application.HasStarted)
                HandleStarted(_application);

            RemoveExpiredAndRefresh();
        }

        public int GetAmount(EffectConfig _effect)
        {
            m_activeAmounts.TryGetValue(_effect, out int _amount);
            return _amount;
        }

        public ZoneDefinition GetEffectZone(EffectConfig _effect)
        {
            return m_applications.First(_application => _application.Effect == _effect && _application.HasStarted).EffectZone;
        }

        public void Remove(EffectConfig _effect)
        {
            m_applications.RemoveAll(_application => _application.Effect == _effect && _application.HasStarted);
            RemoveExpiredAndRefresh();
        }

        public void BeginTurn()
        {
            foreach (EffectApplication _application in m_applications.ToList())
            {
                bool _hadStarted = _application.HasStarted;
                _application.Subscription.BeginOwnerTurn();

                if (_hadStarted || !_application.HasStarted)
                    continue;

                if (TryNegate(_application))
                    m_applications.Remove(_application);
                else
                    HandleStarted(_application);
            }

            RemoveExpiredAndRefresh();
        }

        public void CompleteTurnStart(ICollection<EffectConfig> _preservedEffects)
        {
            foreach (EffectApplication _application in m_applications)
                _application.Subscription.CompleteOwnerTurnStart();

            LoseAmounts(AmountLossTiming.OwnerTurnStart, _preservedEffects);
            RemoveExpiredAndRefresh();
        }

        public void EndTurn(ICollection<EffectConfig> _preservedEffects)
        {
            foreach (EffectApplication _application in m_applications)
                _application.Subscription.EndOwnerTurn();

            LoseAmounts(AmountLossTiming.OwnerTurnEnd, _preservedEffects);
            LoseAmounts(AmountLossTiming.OwnerTurnEndIncludingCurrent, _preservedEffects);
            RemoveExpiredAndRefresh();
        }

        public List<EffectActivation> TakeActivations(CardTrigger _trigger, CardType? _playedCardType = null)
        {
            List<EffectActivation> _activations = new List<EffectActivation>();

            foreach (EffectApplication _application in m_applications)
            {
                List<ReactToEventBehaviour> _reactions = _application.Effect.Reactions.Where(_reaction => _reaction.ReactsTo(_trigger, _playedCardType)).ToList();

                if (_reactions.Count == 0 || !_application.Subscription.TryCountActivation())
                    continue;

                foreach (ReactToEventBehaviour _reaction in _reactions)
                    AddActivation(_activations, _application, _reaction);
            }

            RemoveExpiredAndRefresh();
            return _activations;
        }

        public void RemoveAll()
        {
            m_applications.Clear();
            m_skippingNextLoss.Clear();
            RemoveExpiredAndRefresh();
        }

        public List<ShownEffect> GetShownEffects()
        {
            return m_applications
                .GroupBy(_application => (_application.Effect, _application.TurnsBeforeStart))
                .Select(_group => new ShownEffect(_group.ToList()))
                .Where(_shown => !_shown.HasStarted || m_activeAmounts.ContainsKey(_shown.Effect))
                .ToList();
        }

        public void CollectTooltips(List<TooltipContent> _tooltips)
        {
            foreach (ShownEffect _shown in GetShownEffects().OrderBy(_shown => _shown.IsTitledByCard))
                _tooltips.Add(new TooltipContent(_shown.BuildTitle(), CardText.BuildEffectBody(_shown, Owner), _shown.IsNegative));
        }

        private static float Modify(IReadOnlyDictionary<EffectConfig, int> _activeAmounts, ModifiedNumber _number, float _value, bool _isAttack)
        {
            NumberModifiers _modifiers = new NumberModifiers();

            foreach (KeyValuePair<EffectConfig, int> _active in _activeAmounts)
                _active.Key.AddTo(_modifiers, _number, _active.Value, _isAttack);

            return _modifiers.Apply(_value);
        }

        private static void AddActivation(List<EffectActivation> _activations, EffectApplication _application, ReactToEventBehaviour _reaction)
        {
            EffectActivation _shared = _activations.Find(_activation => _activation.Reaction == _reaction && _activation.Application.ActivatesTogetherWith(_application));

            if (_shared != null)
                _shared.Amount = _application.Effect.LimitAmount(_shared.Amount + _application.Amount);
            else
                _activations.Add(new EffectActivation(_application, _reaction));
        }

        private bool TryNegate(EffectApplication _application)
        {
            if (!_application.Effect.IsDebuff || _application.Amount <= 0)
                return false;

            EffectConfig _negating = m_activeAmounts.Keys.FirstOrDefault(_effect => _effect.NegatesDebuffs);

            if (_negating == null)
                return false;

            LoseOne(_negating);
            RemoveExpiredAndRefresh();
            return true;
        }

        private void HandleStarted(EffectApplication _application)
        {
            if (_application.Amount > 0 && _application.Effect.LosesAmountAt(AmountLossTiming.OwnerTurnEnd) && Owner.IsTakingTurn)
                m_skippingNextLoss.Add(_application.Effect);

            if (!_application.Effect.IsSpelledOut)
                OnEffectApplied?.Invoke(_application.Effect, _application.Amount);
        }

        private bool IsAlreadyRunning(EffectConfig _effect)
        {
            return !_effect.UsesAmount && _effect.LosesAmount && m_activeAmounts.ContainsKey(_effect);
        }

        private void LoseAmounts(AmountLossTiming _timing, ICollection<EffectConfig> _preservedEffects)
        {
            foreach (EffectConfig _effect in GetStartedEffects())
            {
                if (_preservedEffects.Contains(_effect))
                    continue;

                if (_effect.LosesAmountAt(_timing) && !m_skippingNextLoss.Remove(_effect))
                    LoseOne(_effect);
            }
        }

        private void LoseOne(EffectConfig _effect)
        {
            EffectApplication _application = m_applications.Find(_candidate => _candidate.Effect == _effect && _candidate.HasStarted);
            _application.Amount--;

            if (_application.Amount == 0)
                m_applications.Remove(_application);
        }

        private List<EffectConfig> GetStartedEffects()
        {
            return m_applications.Where(_application => _application.HasStarted).Select(_application => _application.Effect).Distinct().ToList();
        }

        private void RemoveExpiredAndRefresh()
        {
            m_applications.RemoveAll(_application => _application.Subscription.IsOver);

            foreach (EffectConfig _effect in GetStartedEffects())
            {
                List<EffectApplication> _started = m_applications.FindAll(_application => _application.Effect == _effect && _application.HasStarted);

                if (_effect.IsExpiredAt(_started.Sum(_application => _application.Amount)) && _started.TrueForAll(_application => _application.LastsWholeCombat))
                    m_applications.RemoveAll(_started.Contains);
            }

            m_activeAmounts.Clear();

            foreach (IGrouping<EffectConfig, EffectApplication> _active in m_applications.Where(_application => _application.HasStarted).GroupBy(_application => _application.Effect))
            {
                int _amount = _active.Key.LimitAmount(_active.Sum(_application => _application.Amount));

                if (!_active.Key.IsExpiredAt(_amount))
                    m_activeAmounts.Add(_active.Key, _amount);
            }

            m_skippingNextLoss.IntersectWith(GetStartedEffects());
            OnEffectsChanged?.Invoke();
        }
    }

    public class EffectApplication
    {
        public readonly CardInstance Card;
        public readonly string CardName;
        public readonly Entity Owner;
        public readonly EffectConfig Effect;
        public readonly ZoneDefinition EffectZone;
        public readonly GridCell FixedCellOrNull;
        public readonly CardResolution Resolution;
        public readonly TriggerSubscription Subscription;

        public int Amount { get; set; }
        public bool HasStarted => Subscription.HasStarted;
        public bool LastsWholeCombat => Subscription.RemainingSchedule.Duration == TriggerDuration.WholeCombat;
        public int TurnsBeforeStart => HasStarted ? 0 : Subscription.RemainingSchedule.DelayInTurns;

        public EffectApplication(CardActionContext _context, Entity _owner, EffectConfig _effect, int _amount, TriggerSchedule _schedule, bool _staysOnTargetCell)
        {
            Card = _context.Card;
            CardName = _context.Card.AccentedName;
            Owner = _owner;
            Effect = _effect;
            Amount = _effect.LimitAmount(_amount);
            EffectZone = _context.EffectZone;
            FixedCellOrNull = _staysOnTargetCell ? _context.TargetCell : null;
            Resolution = _context.Resolution.Copy();
            Subscription = new TriggerSubscription(_schedule, _owner.IsTakingTurn);
        }

        public bool ActivatesTogetherWith(EffectApplication _other)
        {
            return FixedCellOrNull == _other.FixedCellOrNull
                && EffectZone.Shape == _other.EffectZone.Shape
                && EffectZone.MinRange == _other.EffectZone.MinRange
                && EffectZone.MaxRange == _other.EffectZone.MaxRange
                && Resolution.LastSelectedCardCount == _other.Resolution.LastSelectedCardCount;
        }
    }

    public class EffectActivation
    {
        public readonly EffectApplication Application;
        public readonly ReactToEventBehaviour Reaction;

        public int Amount { get; set; }

        public EffectActivation(EffectApplication _application, ReactToEventBehaviour _reaction)
        {
            Application = _application;
            Reaction = _reaction;
            Amount = _application.Amount;
        }
    }

    public class ShownEffect
    {
        private readonly List<EffectApplication> m_applications;

        public EffectConfig Effect { get; }
        public int Amount { get; }
        public int TurnsBeforeStart { get; }
        public bool HasStarted => TurnsBeforeStart == 0;
        public bool IsNegative => Effect.IsDebuff || Amount < 0;
        public bool IsTitledByCard => !HasStarted || Effect.IsSpelledOut;

        public TriggerSchedule Schedule
        {
            get
            {
                TriggerSchedule _first = m_applications[0].Subscription.RemainingSchedule;
                bool _isShared = m_applications.TrueForAll(_application => _application.Subscription.RemainingSchedule.Equals(_first));
                return _isShared ? _first : TriggerSchedule.WholeCombat(_first.Trigger, _first.PlayedCardFilter, TurnsBeforeStart);
            }
        }

        public ShownEffect(List<EffectApplication> _applications)
        {
            m_applications = _applications;
            Effect = _applications[0].Effect;
            TurnsBeforeStart = _applications[0].TurnsBeforeStart;
            Amount = Effect.LimitAmount(_applications.Sum(_application => _application.Amount));
        }

        public string BuildTitle()
        {
            if (!IsTitledByCard)
                return Effect.DisplayName;

            string _icon = AccentWordLibrary.Instance.BuildIconTag(Effect.Icon);

            if (m_applications.Select(_application => _application.CardName).Distinct().Count() == 1)
                return m_applications[0].CardName + _icon;

            if (m_applications.Select(_application => _application.Card.Rules).Distinct().Count() == 1)
                return AccentWordMatcher.TagCardName(m_applications[0].Card.Title) + _icon;

            return Effect.DisplayName;
        }
    }
}
