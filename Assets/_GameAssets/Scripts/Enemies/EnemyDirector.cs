using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Deckbuilder.Actions;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Combat;
using Deckbuilder.EnemyAI;
using Deckbuilder.Grid;
using UnityEngine;
using Utils;

namespace Deckbuilder.Enemies
{
    public class EnemyDirector
    {
        private const int NoUnit = int.MinValue;
        private const int MaxTrapDistance = 3;

        private readonly CombatManager m_combatManager;
        private readonly CellHighlightStyle m_pathStyle;
        private readonly CellHighlightSource m_threatHighlight;
        private readonly CellHighlightSource m_telegraphHighlight;
        private readonly CellHighlightSource m_movementRangeHighlight;
        private readonly CellHighlightSource m_outOfSightHighlight;
        private readonly Dictionary<Entity, CellHighlightSource> m_pathHighlights = new();
        private readonly Dictionary<int, Entity> m_entitiesById = new();
        private readonly HashSet<Entity> m_enemiesShowingPath = new();
        private readonly List<GridCell> m_threatCells = new();
        private readonly List<GridCell> m_telegraphCells = new();
        private readonly List<GridCell> m_forecastHitCells = new();
        private readonly List<GridCell> m_dangerCells = new();
        private readonly List<GridCell> m_pathCells = new();
        private readonly HashSet<Vector2Int> m_avoidedCells = new();
        private readonly HashSet<Vector2Int> m_rangeCells = new();
        private readonly List<GridCell> m_movementRangeCells = new();
        private readonly HashSet<Vector2Int> m_outOfSightCoordinates = new();
        private readonly List<GridCell> m_outOfSightCells = new();
        private readonly HashSet<Vector2Int> m_plannedTrapCells = new();
        private readonly EnemyPlan m_plan = new();

        public bool RevealsMovement { get; set; }

        private ArenaGrid Grid => m_combatManager.Grid;

        public EnemyDirector(CombatManager _combatManager, CellHighlightStyle _pathStyle, CellHighlightStyle _threatStyle, CellHighlightStyle _telegraphStyle, CellHighlightStyle _movementRangeStyle, CellHighlightStyle _outOfSightStyle, bool _revealsMovement)
        {
            m_combatManager = _combatManager;
            RevealsMovement = _revealsMovement;
            m_pathStyle = _pathStyle;
            m_threatHighlight = Grid.CreateHighlightSource(_threatStyle);
            m_telegraphHighlight = Grid.CreateHighlightSource(_telegraphStyle);
            m_movementRangeHighlight = Grid.CreateHighlightSource(_movementRangeStyle);
            m_outOfSightHighlight = Grid.CreateHighlightSource(_outOfSightStyle);
        }

        public void Release()
        {
            m_threatHighlight.Release();
            m_telegraphHighlight.Release();
            m_movementRangeHighlight.Release();
            m_outOfSightHighlight.Release();

            foreach (CellHighlightSource _highlight in m_pathHighlights.Values)
                _highlight.Release();

            m_pathHighlights.Clear();
            m_enemiesShowingPath.Clear();
        }

        public void AnnounceIntents()
        {
            TacticalBoard _board = BuildBoard(null, null);
            RandomStream _random = RunRandom.GetStream(RandomChannel.EnemyIntent);

            List<EnemyIntent> _announcedIntents = new List<EnemyIntent>();
            HashSet<Vector2Int> _claimedCells = new HashSet<Vector2Int>();

            foreach (Entity _enemy in m_combatManager.Enemies)
            {
                _enemy.TryGetModule(out EnemyIntentModule _module);

                EnemyAbility _ability = _module.TakeNextAbility(_random, _candidate => DescribeSituation(_enemy, _candidate, _announcedIntents));
                Entity _target = ChooseTarget(_enemy, _ability);
                GridCell _lockedCell = null;
                ZoneDefinition _effectZoneOverride = null;

                if (_ability.Target == EnemyAbilityTarget.ArenaOutskirts)
                {
                    _lockedCell = Grid.GetCell(EnemyPlanner.FindCenter(_board));
                    _effectZoneOverride = _ability.GetOutskirtsZone(_module.CountPreviousUses(_ability));
                }
                else if (_ability.Target == EnemyAbilityTarget.MarkedCells && _target != null)
                {
                    bool _avoidsClaimedCells = _claimedCells.Count > 0 && _random.Value() < _ability.Scoring.diminishingReturns;

                    if (EnemyPlanner.TryChooseLockedCell(_board, GetId(_enemy), _ability.GetGeometry(_ability.EffectZone), GetId(_target), out Vector2Int _cell, _avoidsClaimedCells ? _claimedCells : null))
                    {
                        _lockedCell = Grid.GetCell(_cell);
                        _claimedCells.UnionWith(_ability.GetGeometry(_ability.EffectZone).GetEffectCells(_cell));
                    }
                }

                EnemyIntent _intent = new EnemyIntent(_ability, _target, _lockedCell, _effectZoneOverride);
                _announcedIntents.Add(_intent);
                _module.SetIntent(_intent);
            }

            RefreshTelegraphs();
        }

        private IntentSituation DescribeSituation(Entity _enemy, EnemyAbility _ability, IReadOnlyList<EnemyIntent> _announcedIntents)
        {
            Entity _target = ChooseTarget(_enemy, _ability);

            return new IntentSituation
            {
                DistanceToTarget = GetDistanceToNearestOpponent(_enemy),
                AlliesWithSameIntent = _ability.Target == EnemyAbilityTarget.MarkedCells ? 0 : _announcedIntents.Count(_intent => _intent.TargetOrNull == _target && _intent.Ability.SharesIntentWith(_ability)),
                Factor = _ability.GetEffectFactor(_target) * GetTrapFactor(_enemy, _ability) * GetDeckFactor(_ability)
            };
        }

        private float GetTrapFactor(Entity _enemy, EnemyAbility _ability)
        {
            return _ability.MaxOwnedTraps > 0 && m_combatManager.Traps.CountOwnedBy(_enemy) >= _ability.MaxOwnedTraps ? 0f : 1f;
        }

        private float GetDeckFactor(EnemyAbility _ability)
        {
            if (_ability.AddedCards == null)
                return 1f;

            CombatDeck _deck = m_combatManager.Deck;
            int _copies = new[] { _deck.Hand, _deck.DrawPile, _deck.DiscardPile }.Sum(_pile => _pile.Cards.Count(_card => _card.Rules == _ability.AddedCards.Card));
            return Mathf.Pow(_ability.FactorPerCopyInDeck, _copies);
        }

        public void UpdateForecast(GridCell _playerPreviewCellOrNull, Entity _hoveredEntityOrNull)
        {
            Entity _player = m_combatManager.Player;
            TacticalBoard _board = BuildBoard(_playerPreviewCellOrNull != null ? _player : null, _playerPreviewCellOrNull);
            Dictionary<Entity, UnitOutcomePreview> _carriedUnits = new Dictionary<Entity, UnitOutcomePreview>();
            int _playerId = GetId(_player);
            IReadOnlyList<Entity> _enemies = m_combatManager.Enemies;
            TacticalBoard _boardBeforeEnemiesMove = _board.Clone();

            m_threatCells.Clear();
            m_movementRangeCells.Clear();
            m_outOfSightCells.Clear();
            m_forecastHitCells.Clear();
            m_enemiesShowingPath.Clear();
            m_plannedTrapCells.Clear();

            for (int _index = 0; _index < _enemies.Count; _index++)
            {
                Entity _enemy = _enemies[_index];
                _enemy.TryGetModule(out EnemyIntentModule _module);
                EnemyIntent _intent = _module.Intent;

                if (_intent == null)
                    continue;

                int _enemyId = GetId(_enemy);

                if (!_board.HasUnit(_enemyId))
                {
                    _module.HideForecast();
                    continue;
                }

                CollectAvoidedCells(_enemy, _index + 1);
                EnemyPlanner.Plan(_board, BuildRequest(_board, _enemy, _intent, GetMaxMovementPoints(_enemy)), m_plan);

                if (m_plan.CanAct && _intent.Ability.Target == EnemyAbilityTarget.ExitCell)
                    m_plannedTrapCells.Add(m_plan.TargetCell);

                CardInstance _card = m_plan.CanAct ? _intent.Card : _intent.FallbackCardOrNull;
                _module.ShowForecast(!m_plan.CanAct, FormatIntentValue(_enemy, _intent, _card));

                bool _hitsPlayer = m_plan.CanAct && m_plan.HitUnitIds.Contains(_playerId);

                if (_enemy == _hoveredEntityOrNull)
                    ShowRange(_boardBeforeEnemiesMove, _enemy, _intent);

                bool _hitsPreviewedPlayer = (_playerPreviewCellOrNull != null || _hoveredEntityOrNull == _player) && _hitsPlayer;

                bool _aimsAtAnotherCell = m_plan.CanAct && m_plan.TargetCell != m_plan.ActionCell;

                if (_aimsAtAnotherCell && (_enemy == _hoveredEntityOrNull || _hitsPreviewedPlayer))
                    m_combatManager.ShowTargetingArrowThisFrame(_enemy, Grid.GetCell(m_plan.TargetCell), TargetingArrowType.EnemyAttack);

                if (RevealsMovement && (_enemy == _hoveredEntityOrNull || _hitsPreviewedPlayer))
                    ShowPath(_enemy, m_plan);

                if (_hitsPreviewedPlayer)
                {
                    foreach (Vector2Int _coordinate in m_plan.EffectCells)
                        m_forecastHitCells.Add(Grid.GetCell(_coordinate));
                }

                List<Entity> _entitiesInZone = CollectEntitiesInZone(_board, _card, _enemyId);
                _board.MoveUnit(_enemyId, m_plan.ActionCell);

                if (_card == null)
                    continue;

                CardTargets _targets = new CardTargets(_enemy, _entitiesInZone, CollectLivingEntities(_board), m_plan.Path.Count - 1);
                CardOutcomePreview _preview = new CardOutcomePreview(_card, _targets, Grid.GetCell(m_plan.TargetCell), m_combatManager.Deck, _carriedUnits, _board);

                if (_enemy == _hoveredEntityOrNull && _hitsPlayer)
                    ShowHoveredEnemyOutcomeOnPlayer(_card, _targets, Grid.GetCell(m_plan.TargetCell), _player, _board);

                foreach (UnitOutcomePreview _unit in _preview.Units)
                {
                    if (_unit.IsKilled)
                        _board.RemoveUnit(GetId(_unit.Entity));
                }

                ApplyDisplacements(_board, _preview);

                if (_board.HasUnit(_enemyId))
                    EnemyPlanner.ApplyToBoard(_board, _enemyId, m_plan);
            }

            if (_hoveredEntityOrNull == _player && _carriedUnits.TryGetValue(_player, out UnitOutcomePreview _incomingTotal) && _incomingTotal.IsAffected)
            {
                _player.TryGetModule(out EntityHUDModule _playerHud);
                _playerHud.ShowOutcomePreviewThisFrame(_incomingTotal);
            }

            m_threatHighlight.Set(m_threatCells, m_movementRangeCells);
            m_movementRangeHighlight.Set(m_movementRangeCells);
            m_outOfSightHighlight.Set(m_outOfSightCells);
            RefreshDangerHighlight();
            ClearPathsNotShown();
        }

        private static void ApplyDisplacements(TacticalBoard _board, CardOutcomePreview _preview)
        {
            Dictionary<int, Vector2Int> _destinations = new Dictionary<int, Vector2Int>();

            foreach (UnitOutcomePreview _unit in _preview.Units)
            {
                if (_unit.IsDisplaced && !_unit.IsKilled)
                    _destinations[GetId(_unit.Entity)] = _unit.Coordinate;
            }

            _board.MoveUnits(_destinations);
        }

        private void ShowHoveredEnemyOutcomeOnPlayer(CardInstance _card, CardTargets _targets, GridCell _targetCell, Entity _player, TacticalBoard _board)
        {
            CardOutcomePreview _hoveredEnemyPreview = new CardOutcomePreview(_card, _targets, _targetCell, m_combatManager.Deck, null, _board);
            UnitOutcomePreview _playerOutcome = _hoveredEnemyPreview.Units.FirstOrDefault(_unit => _unit.Entity == _player);

            if (_playerOutcome == null || !_playerOutcome.IsAffected)
                return;

            _player.TryGetModule(out EntityHUDModule _playerHud);
            _playerHud.ShowOutcomePreviewThisFrame(_playerOutcome);
        }

        public void HideDetails()
        {
            m_threatHighlight.Clear();
            m_movementRangeHighlight.Clear();
            m_outOfSightHighlight.Clear();
            m_forecastHitCells.Clear();
            RefreshDangerHighlight();
            m_enemiesShowingPath.Clear();
            ClearPathsNotShown();
        }

        public IEnumerator PlayTurn(Entity _enemy)
        {
            _enemy.TryGetModule(out EnemyIntentModule _module);
            EnemyIntent _intent = _module.Intent;

            if (_intent == null)
                yield break;

            _enemy.TryGetModule(out EntityCombatMoverModule _mover);
            _enemy.TryGetModule(out EntityActionQueueModule _queue);

            CollectAvoidedCells(_enemy, 0);
            m_plannedTrapCells.Clear();
            TacticalBoard _board = BuildBoard(null, null);
            EnemyPlanner.Plan(_board, BuildRequest(_board, _enemy, _intent, _mover.RemainingMovementPoints), m_plan);
            _module.RecordTurn(!m_plan.CanAct);
            CardInstance _card = m_plan.CanAct ? _intent.Card : _intent.FallbackCardOrNull;

            if (m_plan.Path.Count > 1)
                _queue.Enqueue(new MoveAction(_enemy, ToCells(m_plan.Path)));

            if (_card != null)
                _queue.Enqueue(new PlayCardAction(m_combatManager, _card, _enemy, Grid.GetCell(m_plan.TargetCell), false));

            if (m_plan.RetreatPath.Count > 1)
                _queue.Enqueue(new MoveAction(_enemy, ToCells(m_plan.RetreatPath)));

            yield return null;

            while (_enemy != null && _queue.IsProcessing)
                yield return null;

            while (m_combatManager.TriggeredEffects.IsResolving)
                yield return null;

            if (_enemy != null)
                _module.ClearIntent();

            RefreshTelegraphs();
        }

        private void RefreshTelegraphs()
        {
            m_telegraphCells.Clear();

            foreach (Entity _enemy in m_combatManager.Enemies)
            {
                _enemy.TryGetModule(out EnemyIntentModule _module);
                EnemyIntent _intent = _module.Intent;

                if (_intent == null || _intent.LockedCellOrNull == null)
                    continue;

                ZoneDefinition _zone = _intent.Card.EffectZone;
                m_telegraphCells.AddRange(Grid.GetCellsInZone(_intent.LockedCellOrNull.Coordinate, _zone.Shape, _zone.MaxRange, _zone.MinRange));
            }

            RefreshDangerHighlight();
        }

        private void RefreshDangerHighlight()
        {
            m_dangerCells.Clear();
            m_dangerCells.AddRange(m_telegraphCells);
            m_dangerCells.AddRange(m_forecastHitCells);
            m_telegraphHighlight.Set(m_dangerCells);
        }

        private void CollectAvoidedCells(Entity _actor, int _firstPendingIndex)
        {
            m_avoidedCells.Clear();
            IReadOnlyList<Entity> _enemies = m_combatManager.Enemies;

            for (int _index = _firstPendingIndex; _index < _enemies.Count; _index++)
            {
                Entity _enemy = _enemies[_index];

                if (_enemy == _actor)
                    continue;

                _enemy.TryGetModule(out EnemyIntentModule _module);
                EnemyIntent _intent = _module.Intent;

                if (_intent == null || _intent.LockedCellOrNull == null || !_intent.Ability.CanAffect(_actor))
                    continue;

                ZoneDefinition _zone = _intent.Card.EffectZone;

                foreach (Vector2Int _coordinate in GridShapeUtility.GetCoordinates(_intent.LockedCellOrNull.Coordinate, _zone.Shape, _zone.MaxRange, _zone.MinRange))
                    m_avoidedCells.Add(_coordinate);
            }
        }

        private void ShowRange(TacticalBoard _board, Entity _enemy, EnemyIntent _intent)
        {
            EnemyAbility _ability = _intent.Ability;
            int _enemyId = GetId(_enemy);
            int _movementPoints = GetMaxMovementPoints(_enemy);

            bool _isRooted = _intent.LockedCellOrNull != null && !_ability.RetreatsAfterActing;

            if (!_isRooted)
            {
                m_rangeCells.Clear();
                EnemyPlanner.CollectReachableCells(_board, _enemyId, _movementPoints, _ability.Movement, m_rangeCells);

                foreach (Vector2Int _coordinate in m_rangeCells)
                    m_movementRangeCells.Add(Grid.GetCell(_coordinate));

                if (m_movementRangeCells.Count > 0)
                    m_movementRangeCells.Add(Grid.GetCell(_board.GetUnit(_enemyId).Coordinate));
            }

            if (_intent.LockedCellOrNull != null)
            {
                ZoneDefinition _zone = _intent.Card.EffectZone;

                foreach (GridCell _cell in Grid.GetCellsInZone(_intent.LockedCellOrNull.Coordinate, _zone.Shape, _zone.MaxRange, _zone.MinRange))
                    AddThreatCell(_cell);

                return;
            }

            if (_ability.Target != EnemyAbilityTarget.Opponent)
                return;

            m_rangeCells.Clear();
            m_outOfSightCoordinates.Clear();
            EnemyPlanner.CollectThreatenedCells(_board, _enemyId, _movementPoints, _ability.Movement, _intent.Geometry, m_rangeCells, m_outOfSightCoordinates);

            foreach (Vector2Int _coordinate in m_rangeCells)
                AddThreatCell(Grid.GetCell(_coordinate));

            foreach (Vector2Int _coordinate in m_outOfSightCoordinates)
            {
                GridCell _cell = Grid.GetCell(_coordinate);

                if (!m_movementRangeCells.Contains(_cell))
                    m_outOfSightCells.Add(_cell);
            }

            foreach (GridCell _cell in m_movementRangeCells)
                AddThreatCell(_cell);
        }

        private void AddThreatCell(GridCell _cell)
        {
            if (!m_threatCells.Contains(_cell))
                m_threatCells.Add(_cell);
        }

        private void ShowPath(Entity _enemy, EnemyPlan _plan)
        {
            m_enemiesShowingPath.Add(_enemy);

            if (!m_pathHighlights.TryGetValue(_enemy, out CellHighlightSource _pathHighlight))
                m_pathHighlights[_enemy] = _pathHighlight = Grid.CreateHighlightSource(m_pathStyle);

            m_pathCells.Clear();

            foreach (Vector2Int _coordinate in _plan.Path)
                m_pathCells.Add(Grid.GetCell(_coordinate));

            for (int _i = 1; _i < _plan.RetreatPath.Count; _i++)
                m_pathCells.Add(Grid.GetCell(_plan.RetreatPath[_i]));

            if (m_pathCells.Count > 1)
                _pathHighlight.Set(m_pathCells);
            else
                _pathHighlight.Clear();
        }

        private void ClearPathsNotShown()
        {
            List<Entity> _gone = null;

            foreach (KeyValuePair<Entity, CellHighlightSource> _entry in m_pathHighlights)
            {
                if (_entry.Key == null)
                {
                    _entry.Value.Release();
                    (_gone ??= new List<Entity>()).Add(_entry.Key);
                    continue;
                }

                if (!m_enemiesShowingPath.Contains(_entry.Key))
                    _entry.Value.Clear();
            }

            if (_gone == null)
                return;

            foreach (Entity _entity in _gone)
                m_pathHighlights.Remove(_entity);
        }

        private List<Entity> CollectEntitiesInZone(TacticalBoard _board, CardInstance _card, int _enemyId)
        {
            List<Entity> _entities = new List<Entity>();

            if (_card == null)
                return _entities;

            if (m_plan.CanAct)
            {
                foreach (int _id in m_plan.HitUnitIds)
                    _entities.Add(m_entitiesById[_id]);

                return _entities;
            }

            ZoneDefinition _zone = _card.EffectZone;

            foreach (Vector2Int _coordinate in GridShapeUtility.GetCoordinates(m_plan.TargetCell, _zone.Shape, _zone.MaxRange, _zone.MinRange))
            {
                if (_coordinate == m_plan.ActionCell)
                    _entities.Add(m_entitiesById[_enemyId]);
                else if (_board.TryGetUnitAt(_coordinate, out BoardUnit _unit) && _unit.Id != _enemyId)
                    _entities.Add(m_entitiesById[_unit.Id]);
            }

            return _entities;
        }

        private List<Entity> CollectLivingEntities(TacticalBoard _board)
        {
            List<Entity> _entities = new List<Entity>();

            foreach (BoardUnit _unit in _board.Units)
                _entities.Add(m_entitiesById[_unit.Id]);

            return _entities;
        }

        private string FormatIntentValue(Entity _enemy, EnemyIntent _intent, CardInstance _cardOrNull)
        {
            CardAction _valuedAction = _cardOrNull?.Actions.FirstOrDefault(_action => _action is DealDamageCardAction or GainBlockCardAction);

            if (_valuedAction == null)
                return string.Empty;

            bool _isFallback = _cardOrNull != _intent.Card;
            List<Entity> _targets = new List<Entity>();

            if (_isFallback)
                _targets.Add(_enemy);
            else if (_intent.TargetOrNull != null)
                _targets.Add(_intent.TargetOrNull);

            CardAmountPreview? _amount = _valuedAction.PreviewFirstDescriptionValue(new CardTargets(_enemy, _targets, _targets, m_plan.Path.Count - 1), _cardOrNull.Type == CardType.Attack);
            return _amount.HasValue ? _amount.Value.CurrentAmount.ToString(CultureInfo.InvariantCulture) : string.Empty;
        }

        private Entity ChooseTarget(Entity _enemy, EnemyAbility _ability)
        {
            switch (_ability.Target)
            {
                case EnemyAbilityTarget.Self:
                    return _enemy;

                case EnemyAbilityTarget.AllyInDanger:
                    return FindAllyInDanger(_enemy);

                default:
                    return FindNearestOpponent(_enemy);
            }
        }

        private Entity FindNearestOpponent(Entity _enemy)
        {
            Vector2Int _origin = CardExecutor.GetEffectiveCell(_enemy).Coordinate;
            Entity _nearest = null;
            int _nearestDistance = int.MaxValue;

            foreach (Entity _unit in EnumerateLivingUnits())
            {
                if (!AreOpponents(_enemy, _unit))
                    continue;

                int _distance = GridShapeUtility.ManhattanDistance(_origin, CardExecutor.GetEffectiveCell(_unit).Coordinate);
                bool _isPlayerTie = _distance == _nearestDistance && _unit == m_combatManager.Player;

                if (_distance < _nearestDistance || _isPlayerTie)
                {
                    _nearest = _unit;
                    _nearestDistance = _distance;
                }
            }

            return _nearest;
        }

        private Entity FindAllyInDanger(Entity _enemy)
        {
            Entity _inDanger = null;
            int _bestDistance = int.MaxValue;
            float _bestHealth = float.MaxValue;

            foreach (Entity _unit in EnumerateLivingUnits())
            {
                if (AreOpponents(_enemy, _unit))
                    continue;

                int _distance = GetDistanceToNearestOpponent(_unit);
                float _health = GetHealthWithBlock(_unit);

                if (_distance < _bestDistance || (_distance == _bestDistance && _health < _bestHealth))
                {
                    _inDanger = _unit;
                    _bestDistance = _distance;
                    _bestHealth = _health;
                }
            }

            return _inDanger;
        }

        private int GetDistanceToNearestOpponent(Entity _unit)
        {
            Entity _opponent = FindNearestOpponent(_unit);

            if (_opponent == null)
                return int.MaxValue;

            return GridShapeUtility.ManhattanDistance(CardExecutor.GetEffectiveCell(_unit).Coordinate, CardExecutor.GetEffectiveCell(_opponent).Coordinate);
        }

        private static float GetHealthWithBlock(Entity _unit)
        {
            _unit.TryGetModule(out EntityHealthModule _health);
            return _health.CurrentHealth + _health.Block;
        }

        private static bool AreOpponents(Entity _first, Entity _second)
        {
            _first.TryGetModule(out EntityTeamModule _firstTeam);
            _second.TryGetModule(out EntityTeamModule _secondTeam);
            return _firstTeam.Team != _secondTeam.Team;
        }

        private IEnumerable<Entity> EnumerateLivingUnits()
        {
            foreach (GridCell _cell in Grid.Cells)
            {
                Entity _occupant = _cell.Occupant;

                if (_occupant != null && _occupant.TryGetModule(out EntityHealthModule _health) && !_health.IsDead)
                    yield return _occupant;
            }
        }

        private TacticalBoard BuildBoard(Entity _movedUnitOrNull, GridCell _movedToOrNull)
        {
            TacticalBoard _board = new TacticalBoard();
            m_entitiesById.Clear();

            foreach (GridCell _cell in Grid.Cells)
                _board.AddCell(_cell.Coordinate, _cell.IsObstacle);

            foreach (GridCell _cell in Grid.Cells)
            {
                Entity _occupant = _cell.Occupant;

                if (_occupant == null || !_occupant.TryGetModule(out EntityHealthModule _health) || _health.IsDead)
                    continue;

                if (_occupant == _movedUnitOrNull)
                    continue;

                AddUnit(_board, _occupant, _cell.Coordinate);
            }

            if (_movedUnitOrNull != null)
                AddUnit(_board, _movedUnitOrNull, _movedToOrNull.Coordinate);

            return _board;
        }

        private void AddUnit(TacticalBoard _board, Entity _unit, Vector2Int _coordinate)
        {
            _unit.TryGetModule(out EntityTeamModule _team);
            int _id = GetId(_unit);
            _board.AddUnit(_id, (int)_team.Team, _coordinate);
            m_entitiesById[_id] = _unit;
        }

        private EnemyPlanRequest BuildRequest(TacticalBoard _board, Entity _enemy, EnemyIntent _intent, int _movementPoints)
        {
            EnemyAbility _ability = _intent.Ability;
            EnemyPlanRequest _request = new EnemyPlanRequest
            {
                ActorId = GetId(_enemy),
                MovementPoints = _movementPoints,
                Geometry = _intent.Geometry,
                Movement = _ability.Movement,
                RetreatsAfterActing = _ability.RetreatsAfterActing,
                AvoidedCells = m_avoidedCells,
                TargetMode = EnemyTargetMode.Unit,
                TargetUnitId = _intent.TargetOrNull != null ? GetId(_intent.TargetOrNull) : NoUnit
            };

            if (_ability.Target == EnemyAbilityTarget.Self)
            {
                _request.TargetMode = EnemyTargetMode.Self;
            }
            else if (_ability.Target == EnemyAbilityTarget.ExitCell)
            {
                HashSet<Vector2Int> _closedCells = new HashSet<Vector2Int>(m_combatManager.Traps.Centers);
                _closedCells.UnionWith(m_plannedTrapCells);
                bool _hasExit = EnemyPlanner.TryChooseExitCell(_board, _request.TargetUnitId, MaxTrapDistance, _closedCells, out Vector2Int _exitCell);
                _request.TargetMode = _hasExit ? EnemyTargetMode.LockedCell : EnemyTargetMode.ApproachUnitOnly;
                _request.LockedCell = _exitCell;
            }
            else if (_ability.Target == EnemyAbilityTarget.MarkedCells || _ability.Target == EnemyAbilityTarget.ArenaOutskirts)
            {
                if (_intent.LockedCellOrNull != null)
                {
                    _request.TargetMode = EnemyTargetMode.LockedCell;
                    _request.LockedCell = _intent.LockedCellOrNull.Coordinate;
                }
                else
                {
                    _request.TargetMode = EnemyTargetMode.ApproachUnitOnly;
                }
            }

            return _request;
        }

        private static int GetMaxMovementPoints(Entity _enemy)
        {
            _enemy.TryGetModule(out EntityCombatMoverModule _mover);
            _enemy.TryGetModule(out EntityActionResourceModule _resources);
            return _mover.IsRooted ? 0 : _resources.GetMax(_mover.MovementResource);
        }

        private List<GridCell> ToCells(List<Vector2Int> _coordinates)
        {
            List<GridCell> _cells = new List<GridCell>(_coordinates.Count);

            foreach (Vector2Int _coordinate in _coordinates)
                _cells.Add(Grid.GetCell(_coordinate));

            return _cells;
        }

        private static int GetId(Entity _unit)
        {
            return _unit.GetInstanceID();
        }
    }
}
