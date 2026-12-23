using System.Collections.Generic;
using System.Linq;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Cards.Conditions;
using Deckbuilder.Effects;
using Deckbuilder.EnemyAI;
using Deckbuilder.Grid;
using Deckbuilder.Traps;
using Stats;
using UnityEngine;

namespace Deckbuilder.Cards
{
    public class CardOutcomePreview
    {
        private readonly CardOutcomePreview m_playedCard;
        private readonly List<UnitOutcomePreview> m_units;
        private readonly CardConditionResults m_conditions;
        private readonly ArenaGrid m_grid;
        private readonly CombatTraps m_traps;
        private readonly CombatPuddles m_puddles;
        private readonly CombatDeck m_deck;
        private readonly Dictionary<Entity, UnitOutcomePreview> m_carriedUnitsOrNull;
        private readonly TacticalBoard m_simulatedBoardOrNull;
        private readonly HashSet<Trap> m_triggeredTraps = new();
        private readonly HashSet<UnitOutcomePreview> m_previewedDeaths = new();
        private readonly Queue<(Trap Trap, UnitOutcomePreview Unit)> m_pendingTraps = new();
        private CardStep m_currentStep;
        private GridOccupancyOverlay m_board;

        public UnitOutcomePreview Caster { get; }
        public IReadOnlyList<UnitOutcomePreview> Units => m_units;
        public CardTargets Targets { get; }
        public bool IsStepActive => m_conditions.AreMet(m_currentStep);
        public GridCell TargetCell { get; }
        public bool IsTrap { get; }
        public ArenaGrid Grid => m_grid;
        public GridOccupancyOverlay Board => m_playedCard.m_board ??= new GridOccupancyOverlay(m_playedCard.m_simulatedBoardOrNull != null ? m_playedCard.m_simulatedBoardOrNull : m_grid);

        public CardOutcomePreview(CardInstance _card, CardTargets _targets, GridCell _targetCell, CombatDeck _deck, Dictionary<Entity, UnitOutcomePreview> _carriedUnits = null, TacticalBoard _simulatedBoard = null)
        {
            m_playedCard = this;
            m_units = new List<UnitOutcomePreview>();
            m_deck = _deck;
            m_carriedUnitsOrNull = _carriedUnits;
            m_simulatedBoardOrNull = _simulatedBoard;
            Targets = _targets;
            TargetCell = _targetCell;
            _targets.Caster.TryGetModule(out EntityCombatMoverModule _casterMover);
            m_grid = _casterMover.Grid;
            m_traps = _casterMover.CombatManager.Traps;
            m_puddles = _casterMover.CombatManager.Puddles;
            m_conditions = new CardConditionResults(_targets, _deck, _card, GetLivingUnitOrNull);
            Caster = new UnitOutcomePreview(_targets.Caster, _card.Type == CardType.Attack);
            PlaceOnSimulatedBoard(Caster);
            Caster.CellsTravelled = _targets.CasterCellsTravelled;
            Caster.PayCost(_card.CostResource, _card.Cost);
            m_units.Add(Caster);

            foreach (Entity _entity in _targets.Units)
            {
                bool _isConcerned = _targets.IsInEffectZone(_entity) || _card.Actions.Any(_action => _action.Affects(_entity, _targets));

                if (_entity != _targets.Caster && _isConcerned)
                    m_units.Add(CreateUnit(_entity));
            }

            PreviewSteps(_card.Actions);
            Caster.IsAttacking = false;
            PreviewReactions();
        }

        private CardOutcomePreview(CardOutcomePreview _playedCard, UnitOutcomePreview _caster, GridCell _targetCell, ZoneDefinition _zone, IReadOnlyList<CardAction> _actions, bool _isTrap, UnitOutcomePreview _triggeringUnitOrNull)
        {
            m_playedCard = _playedCard;
            m_units = _playedCard.m_units;
            m_grid = _playedCard.m_grid;
            m_traps = _playedCard.m_traps;
            m_puddles = _playedCard.m_puddles;
            Caster = _caster;
            TargetCell = _targetCell;
            IsTrap = _isTrap;
            Targets = _playedCard.CreateReactionTargets(_caster.Entity, _targetCell, _zone, _triggeringUnitOrNull);
            m_conditions = new CardConditionResults(Targets, _playedCard.m_deck, null, GetLivingUnitOrNull);
            PreviewSteps(_actions);
        }

        public IReadOnlyList<Trap> GetArmedTraps(UnitOutcomePreview _unit, Vector2Int _coordinate)
        {
            return m_traps.GetTriggeredBy(_unit.Entity, _coordinate).Where(_trap => !m_playedCard.m_triggeredTraps.Contains(_trap)).ToList();
        }

        public void TriggerGroundUnder(UnitOutcomePreview _unit)
        {
            if (_unit.IsKilled)
                return;

            if (m_puddles.TryGetSoaking(_unit.Entity, _unit.Coordinate, out Puddle _puddle))
                _unit.ApplyEffect(_puddle.Effect, _puddle.Amount);

            foreach (Trap _trap in GetArmedTraps(_unit, _unit.Coordinate))
            {
                m_playedCard.m_triggeredTraps.Add(_trap);
                m_playedCard.m_pendingTraps.Enqueue((_trap, _unit));
            }
        }

        private void PreviewReactions()
        {
            while (true)
            {
                while (m_pendingTraps.Count > 0)
                {
                    (Trap _trap, UnitOutcomePreview _unit) = m_pendingTraps.Dequeue();
                    UnitOutcomePreview _trapOwner = GetOrAddUnit(_trap.Owner);

                    if (!_trapOwner.IsKilled)
                        new CardOutcomePreview(this, _trapOwner, _trap.Cell, _trap.EffectZone, _trap.Actions, true, _unit);
                }

                UnitOutcomePreview _dead = m_units.Find(_unit => _unit.IsKilled && !m_previewedDeaths.Contains(_unit));

                if (_dead == null)
                    return;

                m_previewedDeaths.Add(_dead);
                PreviewDeathReactions(_dead);
            }
        }

        private void PreviewDeathReactions(UnitOutcomePreview _dead)
        {
            _dead.Entity.TryGetModule(out EffectModule _module);
            GridCell _cell = m_grid.GetCell(_dead.Coordinate);

            foreach (KeyValuePair<EffectConfig, int> _effect in _dead.TakeEffects())
            {
                foreach (ReactToEventBehaviour _reaction in _effect.Key.Reactions.Where(_reaction => _reaction.ReactsTo(CardTrigger.OwnerDeath, null)))
                    new CardOutcomePreview(this, _dead, _cell, _module.GetEffectZone(_effect.Key), _reaction.GetActions(_effect.Value), false, null);
            }
        }

        private CardTargets CreateReactionTargets(Entity _caster, GridCell _targetCell, ZoneDefinition _zone, UnitOutcomePreview _triggeringUnitOrNull)
        {
            HashSet<Vector2Int> _cells = new HashSet<Vector2Int>(GridShapeUtility.GetCoordinates(_targetCell.Coordinate, _zone.Shape, _zone.MaxRange, _zone.MinRange));
            ILookup<Vector2Int, UnitOutcomePreview> _livingByCell = Targets.Units.Select(GetOrAddUnit).Where(_unit => _unit.HasCell && !_unit.IsKilled).ToLookup(_unit => _unit.Coordinate);
            List<UnitOutcomePreview> _living = m_grid.Cells.SelectMany(_cell => _livingByCell[_cell.Coordinate]).ToList();
            IEnumerable<Entity> _hit = _living.Where(_unit => _unit == _triggeringUnitOrNull || _cells.Contains(_unit.Coordinate)).Select(_unit => _unit.Entity);
            return new CardTargets(_caster, _hit, _living.Select(_unit => _unit.Entity));
        }

        private UnitOutcomePreview GetOrAddUnit(Entity _entity)
        {
            UnitOutcomePreview _unit = m_units.Find(_candidate => _candidate.Entity == _entity);

            if (_unit == null)
            {
                _unit = CreateUnit(_entity);
                m_units.Add(_unit);
            }

            return _unit;
        }

        private UnitOutcomePreview CreateUnit(Entity _entity)
        {
            UnitOutcomePreview _unit = null;

            if (m_playedCard.m_carriedUnitsOrNull == null)
                _unit = new UnitOutcomePreview(_entity, false);
            else if (!m_playedCard.m_carriedUnitsOrNull.TryGetValue(_entity, out _unit))
                m_playedCard.m_carriedUnitsOrNull[_entity] = _unit = new UnitOutcomePreview(_entity, false);

            PlaceOnSimulatedBoard(_unit);
            return _unit;
        }

        private void PlaceOnSimulatedBoard(UnitOutcomePreview _unit)
        {
            TacticalBoard _board = m_playedCard.m_simulatedBoardOrNull;
            int _id = _unit.Entity.GetInstanceID();

            if (_board != null && _board.HasUnit(_id))
                _unit.PlaceAt(_board.GetUnit(_id).Coordinate);
        }

        public bool IsStepActiveFor(UnitOutcomePreview _unit)
        {
            return m_conditions.AreMetFor(m_currentStep, _unit.Entity);
        }

        private void PreviewSteps(IReadOnlyList<CardAction> _actions)
        {
            foreach (CardStep _step in CardStep.Expand(_actions, 0, _actions.Count))
                PreviewStep(_step);
        }

        private void PreviewStep(CardStep _step)
        {
            m_currentStep = _step;
            m_conditions.AreMet(_step);
            _step.Action.Preview(this);
        }

        private UnitOutcomePreview GetLivingUnitOrNull(Entity _entity)
        {
            UnitOutcomePreview _unit = m_units.Find(_candidate => _candidate.Entity == _entity);
            return _unit == null || _unit.IsKilled ? null : _unit;
        }
    }

    public class UnitOutcomePreview
    {
        private readonly Dictionary<EffectConfig, int> m_effects;
        private readonly List<KeyValuePair<ActionResourceConfig, int>> m_resourceGains = new();
        private readonly EntityActionResourceModule m_resources;
        private readonly float m_maxHealth;
        private float m_health;
        private int m_block;
        private Vector2Int m_coordinate;
        private ActionResourceConfig m_costResource;
        private int m_cost;

        public Entity Entity { get; }
        public bool IsAttacking { get; set; }
        public int CellsTravelled { get; set; }
        public float DamageMultiplier { get; }
        public bool TakesDamage { get; private set; }
        public float HealthLost { get; private set; }
        public float HealthGained { get; private set; }
        public int BlockLost { get; private set; }
        public int BlockGained { get; private set; }
        public bool IsKilled { get; private set; }
        public bool IsAffected { get; private set; }
        public bool HasCell { get; }
        public Vector2Int Coordinate => m_coordinate;
        public bool IsDisplaced { get; private set; }
        public float Health => m_health;
        public float MaxHealth => m_maxHealth;
        public int Block => m_block;
        public IReadOnlyDictionary<EffectConfig, int> Effects => m_effects;
        public IReadOnlyList<KeyValuePair<ActionResourceConfig, int>> ResourceGains => m_resourceGains;

        public UnitOutcomePreview(Entity _entity, bool _isAttacking)
        {
            IsAttacking = _isAttacking;
            Entity = _entity;
            _entity.TryGetModule(out EntityHealthModule _healthModule);
            _entity.TryGetModule(out EffectModule _effectModule);
            _entity.TryGetModule(out m_resources);
            _entity.TryGetModule(out EntityStatModule _stats);
            DamageMultiplier = _stats.DamageMultiplier;

            m_health = _healthModule.CurrentHealth;
            m_maxHealth = _healthModule.MaxHealth;
            m_block = _healthModule.Block;
            m_effects = _effectModule.CopyActiveAmounts();

            GridCell _cell = CardExecutor.GetEffectiveCell(_entity);
            HasCell = _cell != null;

            if (HasCell)
                m_coordinate = _cell.Coordinate;
        }

        public int GetEffectAmount(EffectConfig _effect)
        {
            m_effects.TryGetValue(_effect, out int _amount);
            return _amount;
        }

        public List<KeyValuePair<EffectConfig, int>> TakeEffects()
        {
            List<KeyValuePair<EffectConfig, int>> _effects = m_effects.ToList();
            m_effects.Clear();
            return _effects;
        }

        public void RemoveEffect(EffectConfig _effect)
        {
            m_effects.Remove(_effect);
        }

        public void PlaceAt(Vector2Int _coordinate)
        {
            m_coordinate = _coordinate;
        }

        public void Displace(Vector2Int _destination)
        {
            IsAffected = true;

            if (_destination == m_coordinate)
                return;

            m_coordinate = _destination;
            IsDisplaced = true;
        }

        public void PayCost(ActionResourceConfig _resource, int _cost)
        {
            m_costResource = _resource;
            m_cost = _cost;
        }

        public float ModifyDamageDealt(float _damage)
        {
            return EffectModule.ModifyDamageDealt(m_effects, _damage, IsAttacking);
        }

        public void TakeDamage(float _amount)
        {
            IsAffected = true;

            if (IsKilled)
                return;

            TakesDamage = true;

            if (_amount <= 0f)
                return;

            int _damage = Mathf.FloorToInt(EffectModule.ModifyDamageTaken(m_effects, _amount));
            int _blockedDamage = Mathf.Min(m_block, _damage);
            m_block -= _blockedDamage;
            BlockLost += _blockedDamage;

            float _healthLost = Mathf.Min(m_health, _damage - _blockedDamage);
            m_health -= _healthLost;
            HealthLost += _healthLost;
            IsKilled = m_health <= 0f;
        }

        public void GainBlock(float _amount)
        {
            IsAffected = true;

            if (IsKilled || _amount <= 0f)
                return;

            int _gainedBlock = Mathf.Max(0, Mathf.FloorToInt(EffectModule.ModifyBlockGained(m_effects, _amount)));
            m_block += _gainedBlock;
            BlockGained += _gainedBlock;
        }

        public void Heal(float _amount)
        {
            IsAffected = true;

            if (IsKilled || _amount <= 0f)
                return;

            float _healthGained = Mathf.Min(_amount, m_maxHealth - m_health);
            m_health += _healthGained;
            HealthGained += _healthGained;
        }

        public void LoseHealth(float _amount)
        {
            IsAffected = true;

            if (IsKilled)
                return;

            TakesDamage = true;
            float _healthLost = Mathf.Min(m_health, Mathf.FloorToInt(_amount));
            m_health -= _healthLost;
            HealthLost += _healthLost;
            IsKilled = m_health <= 0f;
        }

        public int GetRemaining(ActionResourceConfig _resource)
        {
            if (m_resources == null || !m_resources.Has(_resource))
                return 0;

            int _gained = m_resourceGains.Find(_gain => _gain.Key == _resource).Value;
            return m_resources.GetRemaining(_resource) - (_resource == m_costResource ? m_cost : 0) + _gained;
        }

        public void ApplyEffect(EffectConfig _effect, int _amount)
        {
            IsAffected = true;

            if (IsKilled)
                return;

            EffectConfig _negating = _effect.IsDebuff && _amount > 0 ? m_effects.Keys.FirstOrDefault(_active => _active.NegatesDebuffs) : null;

            if (_negating != null)
                AddAmount(_negating, -1);
            else
                AddAmount(_effect, _amount);
        }

        public void GainResource(ActionResourceConfig _resource, int _amount)
        {
            IsAffected = true;

            if (IsKilled || m_resources == null || !m_resources.Has(_resource))
                return;

            int _index = m_resourceGains.FindIndex(_gain => _gain.Key == _resource);
            int _alreadyGained = _index < 0 ? 0 : m_resourceGains[_index].Value;
            int _remaining = m_resources.GetRemaining(_resource) - (_resource == m_costResource ? m_cost : 0);
            int _current = _remaining + _alreadyGained;
            int _total = Mathf.Max(0, _current + _resource.LimitGain(_amount, _current, m_resources.GetMax(_resource))) - _remaining;

            KeyValuePair<ActionResourceConfig, int> _change = new KeyValuePair<ActionResourceConfig, int>(_resource, _total);

            if (_index < 0)
                m_resourceGains.Add(_change);
            else
                m_resourceGains[_index] = _change;
        }

        private void AddAmount(EffectConfig _effect, int _amount)
        {
            m_effects.TryGetValue(_effect, out int _current);
            m_effects[_effect] = _effect.LimitAmount(_current + _amount);

            if (_effect.IsExpiredAt(_current + _amount))
                m_effects.Remove(_effect);
        }
    }
}
