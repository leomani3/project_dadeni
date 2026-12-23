using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.ActionResources;
using Deckbuilder.Actions;
using Deckbuilder.Cards;
using Deckbuilder.Effects;
using Deckbuilder.Enemies;
using Deckbuilder.Grid;
using Deckbuilder.Traps;
using Sirenix.OdinInspector;
using Stats;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Utils;

namespace Deckbuilder.Combat
{
    [RequireComponent(typeof(ArenaGrid))]
    public class CombatManager : MonoBehaviour
    {
        public Action onCombatStarted;
        public Action onCombatEnded;
        public Action<CombatPhase> onPhaseChanged;
        public Action<Entity> onActiveEntityChanged;

        [SerializeField] private ArenaGrid m_grid;
        [SerializeField, Required] private Transform m_cameraFocusPoint;
        [SerializeField, Required] private TurnCursor m_turnCursorPrefab;
        [SerializeField] private LayerMask m_cellLayerMask = ~0;
        [SerializeField, Required] private CellHighlightStyle m_placementCellStyle;
        [SerializeField, Required] private CellHighlightStyle m_placementHoverStyle;
        [SerializeField, Required] private CellHighlightStyle m_hoveredCellStyle;
        [SerializeField, Required] private CellHighlightStyle m_enemyPathStyle;
        [SerializeField, Required] private CellHighlightStyle m_enemyThreatStyle;
        [SerializeField, Required] private CellHighlightStyle m_enemyTelegraphStyle;
        [SerializeField, Required] private CellHighlightStyle m_enemyMovementRangeStyle;
        [SerializeField, Required] private CellHighlightStyle m_enemyOutOfSightStyle;
        [SerializeField, Required] private Trap m_trapPrefab;
        [SerializeField, Required] private CellHighlightStyle m_trapZoneStyle;
        [SerializeField, Required] private CellHighlightStyle m_enemyTrapZoneStyle;
        [SerializeField, Required] private CellHighlightStyle m_puddleStyle;
        [SerializeField, Required, Tooltip("Played on the cell of a unit that hurts others by dying.")] private ParticleSystem m_deathReactionVFXPrefab;
        [SerializeField, Min(0f)] private float m_deathReactionVFXLifetime = 3f;
        [SerializeField, Min(0f)] private float m_deathReactionDelay = 0.35f;
        [SerializeField, Tooltip("Shows where each enemy will walk. Off by default, for a relic to turn on.")] private bool m_revealsEnemyMovement;
        [SerializeField, Min(0f)] private float m_combatStartDelay = 0.75f;
        [SerializeField, Min(0f)] private float m_turnTransitionDelay = 0.35f;
        [SerializeField, Min(0f)] private float m_delayBetweenEnemies = 0.25f;
        [SerializeField] private CombatDeck m_deck = new();

        public ArenaGrid Grid => m_grid;
        public CombatDeck Deck => m_deck;
        public TriggeredEffects TriggeredEffects { get; private set; }
        public CombatTraps Traps { get; private set; }
        public CombatPuddles Puddles { get; private set; }
        public float DeathReactionDelay => m_deathReactionDelay;
        public CombatDeckView DeckView => m_combatCanvas.DeckView;
        public IReadOnlyList<Entity> Enemies => m_enemies;
        public Entity Player => m_player;
        public bool IsCombatRunning { get; private set; }
        public CombatPhase Phase { get; private set; }
        public Entity ActiveEntity { get; private set; }
        public bool IsPlayerTurn => Phase == CombatPhase.PlayerTurn;
        public bool IsEndTurnQueued { get; private set; }
        public bool IsChoosingCards { get; private set; }
        public bool IsViewingPile => m_combatCanvas.IsViewingPile;

        private readonly List<Entity> m_enemies = new();
        private readonly List<Entity> m_enemiesTakingTurn = new();
        private readonly List<GridCell> m_placementCells = new();
        private readonly List<GridCell> m_hoveredCells = new();
        private readonly List<GridCell> m_hoveredPlacementCells = new();
        private TurnCursor m_turnCursor;
        private Entity m_player;
        private EntityHoverModule m_hoveredUnit;
        private bool m_hoveredUnitShowsDetails;
        private CombatCanvas m_combatCanvas;
        private CellHighlightSource m_placementCellsHighlight;
        private CellHighlightSource m_placementHoverHighlight;
        private CellHighlightSource m_hoveredCellHighlight;
        private EntityActionResourceModule m_playerResources;
        private EnemyDirector m_enemyDirector;
        private GridCell m_movePreviewCell;

        private void Reset()
        {
            m_grid = GetComponent<ArenaGrid>();
        }

        private void OnEnable()
        {
            CursorManager.Instance.SetLockedToNormal(true);
        }

        private void OnDisable()
        {
            if (CursorManager.Instance != null)
                CursorManager.Instance.SetLockedToNormal(false);
        }

        private void Start()
        {
            SceneManager.SetActiveScene(gameObject.scene);
            CameraManager.Instance.FocusOn(m_cameraFocusPoint);
            StartCombat(GameFlow.Instance.Player, GameFlow.Instance.CombatEnemies);
        }

        private void StartCombat(Entity _player, IReadOnlyList<EnemySpawn> _enemiesToSpawn)
        {
            IsCombatRunning = true;
            TriggeredEffects = new TriggeredEffects(this);

            EntityManager.Instance.onEntityUnregistered += Forget;

            m_grid.BuildIfNeeded();
            Traps = new CombatTraps(this, m_trapPrefab, m_trapZoneStyle, m_enemyTrapZoneStyle);
            Puddles = new CombatPuddles(this, m_puddleStyle);
            m_hoveredCellHighlight = m_grid.CreateHighlightSource(m_hoveredCellStyle);
            m_enemyDirector = new EnemyDirector(this, m_enemyPathStyle, m_enemyThreatStyle, m_enemyTelegraphStyle, m_enemyMovementRangeStyle, m_enemyOutOfSightStyle, m_revealsEnemyMovement);
            m_turnCursor = Instantiate(m_turnCursorPrefab);
            m_turnCursor.SetCellSize(m_grid.CellSize);

            SpawnEnemies(_enemiesToSpawn);

            m_combatCanvas = UIManager.Instance.GetCanvas<CombatCanvas>();
            m_combatCanvas.onEndTurnClicked += EndPlayerTurn;
            m_combatCanvas.onLockPlacementClicked += LockPlacement;
            m_combatCanvas.onPileClicked += ShowPile;
            m_combatCanvas.onWinCombatClicked += WinCombat;
            m_combatCanvas.Open();

            m_player = _player;

            BindPlayerResources();
            StartDeck();
            StartPlacement();
        }

        public void EndCombat()
        {
            FinishCombat(false);
        }

        public void WinCombat()
        {
            FinishCombat(true);
        }

        private void FinishCombat(bool _playerWon)
        {
            if (!IsCombatRunning)
                return;

            IsCombatRunning = false;
            IsEndTurnQueued = false;
            SetPhase(CombatPhase.None);
            SetActiveEntity(null);

            StopAllCoroutines();
            IsChoosingCards = false;

            CleanUpPlacement();
            m_hoveredCellHighlight.Release();
            m_enemyDirector.Release();
            SetHoveredUnit(null, false);
            UnbindPersistentListeners(false);

            m_deck.EndCombat();
            TriggeredEffects.Clear();
            Traps.Clear();
            Puddles.Clear();

            onCombatEnded?.Invoke();

            GameFlow.Instance.EndCombat(_playerWon);
        }

        private void OnDestroy()
        {
            IsCombatRunning = false;
            UnbindPersistentListeners(true);
        }

        private void UnbindPersistentListeners(bool _closesCanvas)
        {
            if (EntityManager.Instance != null)
                EntityManager.Instance.onEntityUnregistered -= Forget;

            UnbindPlayerResources();

            if (m_combatCanvas == null)
                return;

            m_combatCanvas.onEndTurnClicked -= EndPlayerTurn;
            m_combatCanvas.onLockPlacementClicked -= LockPlacement;
            m_combatCanvas.onPileClicked -= ShowPile;
            m_combatCanvas.onWinCombatClicked -= WinCombat;
            m_combatCanvas.HidePile();
            m_combatCanvas.HideCardChoice();
            m_combatCanvas.DeckView.Unbind();
            m_combatCanvas.ClearResources();
            m_combatCanvas.SetPlacementModeActive(false);

            if (_closesCanvas)
                m_combatCanvas.Close();

            m_combatCanvas = null;
        }

        public void EndPlayerTurn()
        {
            if (!IsPlayerTurn || IsEndTurnQueued || IsChoosingCards)
                return;

            IsEndTurnQueued = true;
            m_combatCanvas.DeckView.SetInteractable(false);
            m_combatCanvas.SetEndTurnButtonInteractable(false);

            m_player.TryGetModule(out EntityActionQueueModule _playerActionQueue);
            _playerActionQueue.Enqueue(new EndTurnAction(this));
        }

        public IEnumerator PassPlayerTurn()
        {
            while (TriggeredEffects.IsResolving || m_combatCanvas.DeckView.IsTransferring)
                yield return null;

            IsEndTurnQueued = false;
            m_enemyDirector.HideDetails();
            SetPhase(CombatPhase.EnemyTurn);
            StartCoroutine(PlayEnemyTurns());
        }

        private void ShowPile(CardPileType _pile)
        {
            if (IsCombatRunning && !IsChoosingCards)
                m_combatCanvas.ShowPile(m_deck, _pile, m_player);
        }

        public IEnumerator ChooseCards(CardChoice<CardInstance> _choice, CardPileType _pile, string _prompt)
        {
            IsChoosingCards = true;
            m_combatCanvas.HidePile();
            m_combatCanvas.DeckView.BeginCardChoice(_pile == CardPileType.Hand ? _choice : null);

            while (m_combatCanvas.DeckView.IsReceivingCards)
                yield return null;

            m_combatCanvas.ShowCardChoice(_choice, _pile, _prompt);

            while (!_choice.IsConfirmed)
                yield return null;

            m_combatCanvas.HideCardChoice();
            m_combatCanvas.DeckView.EndCardChoice();
            IsChoosingCards = false;
        }

        public Entity SpawnEntity(Entity _entityPrefab, GridCell _cell)
        {
            Entity _entity = Instantiate(_entityPrefab, _cell.transform.position, _cell.transform.rotation);
            PlaceOnCell(_entity, _cell);

            return _entity;
        }

        private void StartPlacement()
        {
            m_placementCells.Clear();
            m_placementCells.AddRange(m_grid.GetFreeSpawnCells(CellType.AllySpawn));

            if (m_placementCells.Count == 0)
            {
                this.LogError($"The grid has no free {CellType.AllySpawn} cell, the player cannot be placed.");
                return;
            }

            m_placementCellsHighlight = m_grid.CreateHighlightSource(m_placementCellStyle);
            m_placementHoverHighlight = m_grid.CreateHighlightSource(m_placementHoverStyle);
            m_placementCellsHighlight.Set(m_placementCells);
            SetPlayerHUDHidden(true);

            SetPhase(CombatPhase.Placement);
            m_combatCanvas.SetPlacementModeActive(true);
            m_combatCanvas.ShowTurnBanner(CombatPhase.Placement);

            PlaceOnCell(m_player, m_placementCells[0]);
            FaceEnemiesTowardsPlayer();
            FacePlayerTowardsClosestEnemy();
            SetActiveEntity(m_player);
        }

        private void Update()
        {
            if (!IsCombatRunning)
                return;

            TriggeredEffects.ResolvePendingActivations();

            if (IsVictoryReached())
            {
                FinishCombat(true);
                return;
            }

            GridCell _hoveredCell = m_grid.GetCellUnderCursor(m_cellLayerMask);

            ShowHoveredCell(_hoveredCell);
            SetHoveredUnit(IsViewingPile ? null : GetHoveredUnit(_hoveredCell), DeckView.FocusedCard == null);
            GridCell _describedCell = m_hoveredUnit == null && !IsViewingPile && DeckView.FocusedCard == null ? _hoveredCell : null;
            Traps.ShowTooltipOf(_describedCell);
            Puddles.ShowTooltipOf(_describedCell != null && Traps.GetAt(_describedCell.Coordinate).Count == 0 ? _describedCell : null);

            if (Phase == CombatPhase.Placement && !IsViewingPile)
                UpdatePlacement(_hoveredCell);
        }

        private bool IsVictoryReached()
        {
            if (Phase != CombatPhase.PlayerTurn && Phase != CombatPhase.EnemyTurn)
                return false;

            if (m_player == null || m_enemies.Count > 0 || TriggeredEffects.IsResolving || IsChoosingCards)
                return false;

            m_player.TryGetModule(out EntityActionQueueModule _playerActionQueue);
            return !_playerActionQueue.IsProcessing;
        }

        public void SetMovePreviewCell(GridCell _cell)
        {
            m_movePreviewCell = _cell;
        }

        public void ShowTargetingArrowThisFrame(Entity _attacker, GridCell _targetCell, TargetingArrowType _type)
        {
            if (_type == TargetingArrowType.EnemyAttack && CardExecutor.GetEffectiveCell(_attacker) == _targetCell)
                return;

            _attacker.TryGetModule(out EntityAnimationModule _animationModule);
            m_combatCanvas.ShowTargetingArrowThisFrame(new TargetingArrowRequest
            {
                attackerGround = _attacker.transform.position,
                attackerHitPoint = _animationModule.HitPoint.position,
                targetGround = _targetCell.transform.position,
                type = _type,
            });
        }

        private void LateUpdate()
        {
            GridCell _movePreviewCell = m_movePreviewCell;
            m_movePreviewCell = null;

            if (!IsCombatRunning || !IsPlayerTurn || IsEndTurnQueued || IsChoosingCards)
                return;

            m_enemyDirector.UpdateForecast(_movePreviewCell, m_hoveredUnit != null && m_hoveredUnitShowsDetails ? m_hoveredUnit.Owner : null);
        }

        private void ShowHoveredCell(GridCell _hoveredCell)
        {
            m_hoveredCells.Clear();

            if (_hoveredCell != null && DeckView.SelectedCard == null)
                m_hoveredCells.Add(_hoveredCell);

            m_hoveredCellHighlight.Set(m_hoveredCells);
        }

        public bool IsInspectingEnemy => m_hoveredUnit != null && m_hoveredUnitShowsDetails && m_hoveredUnit.Owner != m_player;

        public bool IsHovered(Entity _entity)
        {
            return m_hoveredUnit != null && m_hoveredUnit.Owner == _entity;
        }

        private EntityHoverModule GetHoveredUnit(GridCell _hoveredCell)
        {
            if (TryGetHoverableUnit(m_grid.GetEntityUnderCursor(), out EntityHoverModule _unit))
                return _unit;

            if (_hoveredCell != null && TryGetHoverableUnit(_hoveredCell.Occupant, out _unit))
                return _unit;

            return null;
        }

        private static bool TryGetHoverableUnit(Entity _entity, out EntityHoverModule _unit)
        {
            _unit = null;

            return _entity != null
                && _entity.TryGetModule(out _unit);
        }

        private void SetHoveredUnit(EntityHoverModule _unit, bool _showsDetails)
        {
            if (m_hoveredUnit == _unit && m_hoveredUnitShowsDetails == _showsDetails)
                return;

            if (m_hoveredUnit != null)
                m_hoveredUnit.SetHovered(false, false);

            m_hoveredUnit = _unit;
            m_hoveredUnitShowsDetails = _showsDetails;

            if (m_hoveredUnit != null)
                m_hoveredUnit.SetHovered(true, _showsDetails);
        }

        private void UpdatePlacement(GridCell _hoveredCell)
        {
            bool _canPlaceOnHoveredCell = _hoveredCell != null && !_hoveredCell.IsOccupied && m_placementCells.Contains(_hoveredCell);

            m_hoveredPlacementCells.Clear();

            if (_canPlaceOnHoveredCell)
                m_hoveredPlacementCells.Add(_hoveredCell);

            m_placementHoverHighlight.Set(m_hoveredPlacementCells);

            if (_canPlaceOnHoveredCell && CameraManager.Instance.WasLeftClickedThisFrame)
                MovePlacementTo(_hoveredCell);
        }

        private void MovePlacementTo(GridCell _cell)
        {
            ReleaseCell(m_player);

            m_player.transform.SetPositionAndRotation(_cell.transform.position, _cell.transform.rotation);

            if (!_cell.TrySetOccupant(m_player))
                this.LogWarning($"Cell {_cell.name} is already occupied by {_cell.Occupant.name}.");

            FaceEnemiesTowardsPlayer();
            FacePlayerTowardsClosestEnemy();
        }

        private void LockPlacement()
        {
            if (Phase != CombatPhase.Placement)
                return;

            CleanUpPlacement();

            m_combatCanvas.SetPlacementModeActive(false);

            onCombatStarted?.Invoke();

            StartCoroutine(StartFirstTurn());
        }

        private IEnumerator StartFirstTurn()
        {
            SetPhase(CombatPhase.None);

            yield return new WaitForSeconds(m_combatStartDelay);

            StartPlayerTurn();
        }

        private void StartPlayerTurn()
        {
            SetPhase(CombatPhase.PlayerTurn);
            SetActiveEntity(m_player);
            m_enemyDirector.AnnounceIntents();

            m_combatCanvas.ShowTurnBanner(CombatPhase.PlayerTurn);
            m_deck.DrawTurnHand();
            m_combatCanvas.DeckView.SetInteractable(true);
            m_player.OnTurnStart();
            TriggeredEffects.QueueTurnStart(m_player);
            TriggeredEffects.ResolvePendingActivations();
            m_combatCanvas.SetEndTurnButtonInteractable(true);
        }

        private IEnumerator PlayEnemyTurns()
        {
            Entity _player = m_player;
            yield return TriggerTurnEnd(_player);
            _player.OnTurnEnd();
            m_deck.EndTurn();
            Puddles.PassTurn();

            m_combatCanvas.ShowTurnBanner(CombatPhase.EnemyTurn);

            yield return new WaitForSeconds(m_turnTransitionDelay);

            m_enemiesTakingTurn.Clear();
            m_enemiesTakingTurn.AddRange(m_enemies);

            foreach (Entity _enemy in m_enemiesTakingTurn)
            {
                if (m_enemies.Contains(_enemy))
                    yield return PlayEnemyTurn(_enemy);
            }

            yield return new WaitForSeconds(m_turnTransitionDelay);

            StartPlayerTurn();
        }

        private IEnumerator PlayEnemyTurn(Entity _enemy)
        {
            SetActiveEntity(_enemy);
            FaceTowardsPlayer(_enemy);
            _enemy.OnTurnStart();
            yield return TriggerTurnStart(_enemy);

            if (m_enemies.Contains(_enemy))
            {
                yield return m_enemyDirector.PlayTurn(_enemy);
                yield return new WaitForSeconds(m_delayBetweenEnemies);
            }

            yield return TriggerTurnEnd(_enemy);
            _enemy.OnTurnEnd();
        }

        private IEnumerator TriggerTurnStart(Entity _owner)
        {
            TriggeredEffects.QueueTurnStart(_owner);
            yield return ResolveTriggeredEffects();
        }

        private IEnumerator TriggerTurnEnd(Entity _owner)
        {
            TriggeredEffects.QueueTurnEnd(_owner);

            if (_owner == m_player)
                TriggeredEffects.QueueCardsHeldAtTurnEnd(_owner, m_deck.Hand.Cards);

            if (_owner != null && CardExecutor.GetEffectiveCell(_owner) != null)
                Puddles.Soak(_owner, CardExecutor.GetEffectiveCell(_owner));

            yield return ResolveTriggeredEffects();
            TriggeredEffects.EndTurn(_owner);
        }

        private IEnumerator ResolveTriggeredEffects()
        {
            TriggeredEffects.ResolvePendingActivations();

            while (TriggeredEffects.IsResolving)
                yield return null;
        }

        private void SetPhase(CombatPhase _phase)
        {
            if (Phase == _phase)
                return;

            Phase = _phase;
            onPhaseChanged?.Invoke(_phase);
        }

        private void SetActiveEntity(Entity _entity)
        {
            if (ActiveEntity == _entity)
                return;

            ActiveEntity = _entity;
            m_turnCursor.SetTarget(_entity);
            onActiveEntityChanged?.Invoke(_entity);
        }

        private void CleanUpPlacement()
        {
            if (m_placementCellsHighlight == null)
                return;

            m_placementCellsHighlight.Release();
            m_placementHoverHighlight.Release();

            m_placementCellsHighlight = null;
            m_placementHoverHighlight = null;

            SetPlayerHUDHidden(false);
        }

        private void SetPlayerHUDHidden(bool _isHidden)
        {
            m_player.TryGetModule(out EntityHUDModule _hud);
            _hud.IsHidden = _isHidden;
        }

        private void BindPlayerResources()
        {
            m_player.TryGetModule(out m_playerResources);

            m_combatCanvas.ShowResources(m_playerResources.Resources);
            m_combatCanvas.DeckView.SetAffordabilityCheck(CanPlayerAfford);
            m_playerResources.OnResourceChanged += HandlePlayerResourceChanged;

            foreach (ActionResourceConfig _resource in m_playerResources.Resources)
                HandlePlayerResourceChanged(_resource, m_playerResources.GetRemaining(_resource), m_playerResources.GetMax(_resource));
        }

        private void UnbindPlayerResources()
        {
            if (m_playerResources != null)
                m_playerResources.OnResourceChanged -= HandlePlayerResourceChanged;

            m_playerResources = null;
        }

        private bool CanPlayerAfford(CardInstance _card)
        {
            return m_playerResources.CanAfford(_card.CostResource, _card.Cost);
        }

        private void HandlePlayerResourceChanged(ActionResourceConfig _resource, int _remaining, int _max)
        {
            m_combatCanvas.SetResource(_resource, _remaining, _max);
            m_combatCanvas.DeckView.RefreshPlayableHighlights();
        }

        private void StartDeck()
        {
            m_player.TryGetModule(out PlayerDeckModule _playerDeck);

            m_deck.StartCombat(_playerDeck.Cards, RunRandom.GetStream(RandomChannel.Combat));
            m_combatCanvas.DeckView.Bind(m_deck, m_player);
        }

        private void SpawnEnemies(IReadOnlyList<EnemySpawn> _enemiesToSpawn)
        {
            List<GridCell> _spawnCells = m_grid.GetFreeSpawnCells(CellType.EnemySpawn, true);

            for (int _i = 0; _i < _enemiesToSpawn.Count; _i++)
            {
                if (_i >= _spawnCells.Count)
                {
                    this.LogError($"The grid has {_spawnCells.Count} free {CellType.EnemySpawn} cells for {_enemiesToSpawn.Count} enemies, the remaining ones are not spawned.");
                    return;
                }

                Entity _enemy = SpawnEntity(_enemiesToSpawn[_i].prefab, _spawnCells[_i]);
                SetLevel(_enemy, _enemiesToSpawn[_i].level);
                m_enemies.Add(_enemy);
            }

            foreach (Entity _enemy in m_enemies)
            {
                _enemy.TryGetModule(out EnemyIntentModule _intentModule);
                _intentModule.ApplyPassives(this);
            }
        }

        private static void SetLevel(Entity _enemy, int _level)
        {
            _enemy.TryGetModule(out EntityStatModule _stats);
            _enemy.TryGetModule(out EntityHealthModule _health);
            _enemy.TryGetModule(out EntityHUDModule _hud);

            _stats.SetLevel(_level, GameConfig.Instance.gameSettings.encounters.GetStatMultiplier(_level));
            _health.RefillToMaxHealth();
            _hud.ShowLevel(_level);
        }

        public void PlayDeathReactionVFX(GridCell _cell)
        {
            Destroy(Instantiate(m_deathReactionVFXPrefab, _cell.transform.position + Vector3.up * 0.5f, m_deathReactionVFXPrefab.transform.rotation).gameObject, m_deathReactionVFXLifetime);
        }

        private void PlaceOnCell(Entity _entity, GridCell _cell)
        {
            _entity.OnCombatEnter();
            _entity.transform.SetPositionAndRotation(_cell.transform.position, _cell.transform.rotation);

            if (!_cell.TrySetOccupant(_entity))
                this.LogWarning($"Cell {_cell.name} is already occupied by {_cell.Occupant.name}.");

            if (_entity.TryGetModule(out EntityCombatMoverModule _combatMover))
                _combatMover.SetCombatManager(this);
        }

        private void FaceEnemiesTowardsPlayer()
        {
            foreach (Entity _enemy in m_enemies)
                FaceTowardsPlayer(_enemy);
        }

        private void FacePlayerTowardsClosestEnemy()
        {
            if (m_enemies.Count == 0)
                return;

            Vector3 _playerPosition = m_player.transform.position;
            Entity _closestEnemy = m_enemies.OrderBy(_enemy => (_enemy.transform.position - _playerPosition).sqrMagnitude).First();

            m_player.TryGetModule(out EntityCombatMoverModule _combatMover);
            _combatMover.FaceTowards(_closestEnemy.transform.position);
        }

        private void FaceTowardsPlayer(Entity _entity)
        {
            if (_entity.TryGetModule(out EntityCombatMoverModule _combatMover))
                _combatMover.FaceTowards(m_player.transform.position);
        }

        private void ReleaseCell(Entity _entity)
        {
            if (_entity.TryGetModule(out EntityCombatMoverModule _combatMover) && _combatMover.CurrentCell != null && _combatMover.CurrentCell.Occupant == _entity)
                _combatMover.CurrentCell.ClearOccupant();
        }

        private void Forget(Entity _entity)
        {
            bool _isDead = _entity.TryGetModule(out EntityHealthModule _health) && _health.IsDead;
            GridCell _deathCell = CardExecutor.GetEffectiveCell(_entity);
            List<EffectActivation> _deathActivations = _isDead ? TriggeredEffects.TakeDeathActivations(_entity) : new List<EffectActivation>();

            ReleaseCell(_entity);

            m_enemies.Remove(_entity);

            if (ActiveEntity == _entity)
                SetActiveEntity(null);

            if (m_player == _entity)
                m_player = null;

            TriggeredEffects.RemoveAllOwnedBy(_entity);
            Traps.RemoveAllOwnedBy(_entity);

            if (!_isDead)
                return;

            TriggeredEffects.QueueDeath(_deathActivations, _deathCell);
            TriggeredEffects.QueueUnitDeath();
        }
    }
}
