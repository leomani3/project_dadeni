using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Actions;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Combat;
using Deckbuilder.Grid;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deckbuilder.Player
{
    public class PlayerActionController : EntityModule
    {
        [SerializeField] private LayerMask m_cellLayerMask = ~0;
        [SerializeField] private bool m_requireClickToEnterMoveMode;
        [SerializeField, Required] private CellHighlightStyle m_movementRangeStyle;
        [SerializeField, Required] private CellHighlightStyle m_movementPathStyle;
        [SerializeField, Required] private CellHighlightStyle m_targetZoneStyle;
        [SerializeField, Required] private CellHighlightStyle m_targetZoneBlockedStyle;
        [SerializeField, Required] private CellHighlightStyle m_effectZoneStyle;

        private GridCell m_hoveredCell;
        private bool m_isMoveModeActive;
        private CombatManager m_combatManager;
        private ArenaGrid m_grid;

        private CellHighlightSource m_movementRangeHighlight;
        private CellHighlightSource m_movementPathHighlight;
        private CellHighlightSource m_targetZoneHighlight;
        private CellHighlightSource m_targetZoneBlockedHighlight;
        private CellHighlightSource m_effectZoneHighlight;

        private readonly GridPathSteering m_pathSteering = new();
        private readonly List<GridCell> m_reachableCells = new();
        private readonly List<GridCell> m_pathCells = new();
        private readonly List<GridCell> m_zoneCells = new();
        private readonly List<GridCell> m_targetCells = new();
        private readonly List<GridCell> m_blockedTargetCells = new();
        private readonly List<Entity> m_targetedEntities = new();
        private readonly List<RaycastResult> m_uiRaycastResults = new();

        protected override void OnInitialize()
        {
            base.OnInitialize();

            enabled = false;
        }

        public override void OnTurnStart()
        {
            base.OnTurnStart();

            enabled = true;

            ResolveCombatManager();
            CreateHighlightSources();
        }

        public override void OnTurnEnd()
        {
            base.OnTurnEnd();

            enabled = false;
            SetMoveModeActive(false);

            ClearMoveHighlights();
            ClearCardHighlights();
        }

        public override void OnCombatExit()
        {
            base.OnCombatExit();

            enabled = false;
            SetMoveModeActive(false);

            ReleaseHighlightSources();
        }

        private bool ResolveCombatManager()
        {
            m_combatManager = Owner.TryGetModule(out EntityCombatMoverModule _combatMover) ? _combatMover.CombatManager : null;
            m_grid = m_combatManager != null ? m_combatManager.Grid : null;

            return m_combatManager != null && m_grid != null;
        }

        private void CreateHighlightSources()
        {
            if (m_movementRangeHighlight != null)
                return;

            m_movementRangeHighlight = m_grid.CreateHighlightSource(m_movementRangeStyle);
            m_movementPathHighlight = m_grid.CreateHighlightSource(m_movementPathStyle);
            m_targetZoneHighlight = m_grid.CreateHighlightSource(m_targetZoneStyle);
            m_targetZoneBlockedHighlight = m_grid.CreateHighlightSource(m_targetZoneBlockedStyle);
            m_effectZoneHighlight = m_grid.CreateHighlightSource(m_effectZoneStyle);
        }

        private void ReleaseHighlightSources()
        {
            if (m_movementRangeHighlight == null)
                return;

            m_movementRangeHighlight.Release();
            m_movementPathHighlight.Release();
            m_targetZoneHighlight.Release();
            m_targetZoneBlockedHighlight.Release();
            m_effectZoneHighlight.Release();

            m_movementRangeHighlight = null;
            m_movementPathHighlight = null;
            m_targetZoneHighlight = null;
            m_targetZoneBlockedHighlight = null;
            m_effectZoneHighlight = null;
        }

        private void Update()
        {
            if (!ResolveCombatManager())
            {
                m_hoveredCell = null;
                return;
            }

            if (!m_combatManager.IsCombatRunning)
            {
                m_hoveredCell = null;
                SetMoveModeActive(false);
                ClearMoveHighlights();
                ClearCardHighlights();
                return;
            }

            m_hoveredCell = m_grid.GetCellUnderCursor(m_cellLayerMask);

            CombatDeckView _deckView = m_combatManager.DeckView;
            GridCell _entityCell = CardExecutor.GetEffectiveCell(Owner);

            if (_entityCell == null || !m_combatManager.IsPlayerTurn || m_combatManager.IsEndTurnQueued || m_combatManager.IsChoosingCards || m_combatManager.IsViewingPile)
            {
                SetMoveModeActive(false);
                ClearMoveHighlights();
                ClearCardHighlights();
                return;
            }

            if (_deckView.SelectedCard != null)
            {
                SetMoveModeActive(false);
                UpdateCardTargeting(_deckView, _deckView.SelectedCard, _entityCell);
            }
            else if (_deckView.FocusedCard != null)
            {
                SetMoveModeActive(false);
                UpdateCardPreview(_deckView.FocusedCard, _entityCell);
            }
            else
            {
                UpdateMoveMode(_entityCell);
            }
        }

        private void UpdateMoveMode(GridCell _entityCell)
        {
            ClearCardHighlights();

            bool _leftPressed = CameraManager.Instance.WasLeftClickedThisFrame;

            if (!m_requireClickToEnterMoveMode)
            {
                UpdateMovement(_entityCell, _leftPressed, true);
                return;
            }

            bool _isHoveringCharacter = m_combatManager.IsHovered(Owner);

            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
                SetMoveModeActive(false);

            if (_isHoveringCharacter && _leftPressed)
                SetMoveModeActive(!m_isMoveModeActive);

            if (!m_isMoveModeActive && !_isHoveringCharacter)
            {
                ClearMoveHighlights();
                return;
            }

            UpdateMovement(_entityCell, _leftPressed, m_isMoveModeActive);
        }

        private void UpdateMovement(GridCell _entityCell, bool _leftPressed, bool _canConfirmMove)
        {
            int _movementPoints = GetRemainingMovementPoints();
            m_grid.GetReachableCells(_entityCell, _movementPoints, m_reachableCells);
            ShowMovementRange(_entityCell);

            bool _canMoveToHoveredCell = _canConfirmMove
                && m_hoveredCell != null
                && m_reachableCells.Contains(m_hoveredCell)
                && m_pathSteering.TrySteerTo(m_grid, _entityCell.Coordinate, m_hoveredCell.Coordinate, _movementPoints);

            if (_canMoveToHoveredCell)
            {
                m_combatManager.SetMovePreviewCell(m_hoveredCell);
                CollectSteeredPathCells();
                m_movementPathHighlight.Set(m_pathCells);
            }
            else
            {
                m_movementPathHighlight.Clear();
            }

            if (_canMoveToHoveredCell && _leftPressed)
            {
                EnqueueMove();
                SetMoveModeActive(false);
            }
        }

        private void ShowMovementRange(GridCell _entityCell)
        {
            if (m_reachableCells.Count == 0 || m_combatManager.IsInspectingEnemy)
            {
                m_movementRangeHighlight.Clear();
                return;
            }

            m_zoneCells.Clear();
            m_zoneCells.Add(_entityCell);
            m_zoneCells.AddRange(m_reachableCells);
            m_movementRangeHighlight.Set(m_zoneCells);
        }

        private void SetMoveModeActive(bool _isActive)
        {
            m_isMoveModeActive = _isActive;
            m_pathSteering.Clear();
        }

        private void CollectSteeredPathCells()
        {
            m_pathCells.Clear();

            foreach (Vector2Int _coordinate in m_pathSteering.Path)
                m_pathCells.Add(m_grid.GetCell(_coordinate));
        }

        private void UpdateCardPreview(CardInstance _card, GridCell _entityCell)
        {
            ClearMoveHighlights();
            ShowLaunchZone(_card, _entityCell);
            m_effectZoneHighlight.Clear();
        }

        private void UpdateCardTargeting(CombatDeckView _deckView, CardInstance _card, GridCell _entityCell)
        {
            ClearMoveHighlights();
            ShowLaunchZone(_card, _entityCell);

            bool _isLockedOnSelf = IsLockedOnSelf(_entityCell);
            GridCell _targetCell = _isLockedOnSelf ? _entityCell : m_hoveredCell;

            bool _canTargetCell = _targetCell != null
                && CanAfford(_card)
                && CardExecutor.CanTarget(m_combatManager, _card, Owner, _targetCell);

            if (_canTargetCell)
            {
                ZoneDefinition _effectZone = _card.EffectZone;
                m_grid.GetCellsInZone(_targetCell.Coordinate, _effectZone.Shape, _effectZone.MaxRange, _effectZone.MinRange, m_zoneCells);
                m_effectZoneHighlight.Set(m_zoneCells);

                CollectTargetedEntities(_entityCell);
                CardTargets _targets = CardExecutor.CreateTargets(m_combatManager, Owner, m_targetedEntities);
                _deckView.SetSelectedCardTargetsThisFrame(_targets);
                ShowOutcomePreviews(_card, _targets, _targetCell);

                FaceAimedCell(_targetCell);
                m_combatManager.ShowTargetingArrowThisFrame(Owner, _targetCell, GetArrowType(_card, _targets, _targetCell == _entityCell));
            }
            else
            {
                m_effectZoneHighlight.Clear();
            }

            if (Mouse.current == null)
                return;

            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                _deckView.CancelSelection();
                return;
            }

            bool _confirmPressed = Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.leftButton.wasReleasedThisFrame;
            if (_isLockedOnSelf && IsPointerOverUI())
                return;

            if (_confirmPressed && _canTargetCell)
            {
                CameraManager.Instance.ClaimPointerPress();
                PlayCard(_card, _targetCell);
            }
            else if (Mouse.current.leftButton.wasPressedThisFrame && !_isLockedOnSelf)
            {
                CameraManager.Instance.ClaimPointerPress();
                _deckView.CancelSelection();
            }
        }

        private TargetingArrowType GetArrowType(CardInstance _card, CardTargets _targets, bool _targetsOwnCell)
        {
            if (_targetsOwnCell)
                return TargetingArrowType.PlayerTargetsSelf;

            bool _hitsEnemy = m_targetedEntities.Exists(_entity => EntityCardAction.AreOpponents(Owner, _entity) && _card.Actions.Any(_action => _action.Affects(_entity, _targets)));
            return _hitsEnemy ? TargetingArrowType.PlayerHitsEnemy : TargetingArrowType.PlayerMissesEnemies;
        }

        private void ShowOutcomePreviews(CardInstance _card, CardTargets _targets, GridCell _targetCell)
        {
            CardOutcomePreview _preview = new CardOutcomePreview(_card, _targets, _targetCell, m_combatManager.Deck);

            foreach (UnitOutcomePreview _unit in _preview.Units)
            {
                if (!_unit.IsAffected)
                    continue;

                _unit.Entity.TryGetModule(out EntityHUDModule _hud);
                _hud.ShowOutcomePreviewThisFrame(_unit);
            }
        }

        private void CollectTargetedEntities(GridCell _ownerEffectiveCell)
        {
            m_targetedEntities.Clear();

            foreach (GridCell _cell in m_zoneCells)
            {
                Entity _entity = _cell == _ownerEffectiveCell ? Owner : _cell.Occupant;
                bool _isLeftByOwner = _entity == Owner && _cell != _ownerEffectiveCell;

                if (_entity == null || _isLeftByOwner)
                    continue;

                if (_entity.TryGetModule(out EntityHealthModule _health) && !_health.IsDead)
                    m_targetedEntities.Add(_entity);
            }
        }

        private bool IsLockedOnSelf(GridCell _entityCell)
        {
            return m_targetCells.Count == 1 && m_blockedTargetCells.Count == 0 && m_targetCells[0] == _entityCell;
        }

        private bool IsPointerOverUI()
        {
            if (EventSystem.current == null)
                return false;

            PointerEventData _pointerData = new PointerEventData(EventSystem.current) { position = Mouse.current.position.ReadValue() };
            m_uiRaycastResults.Clear();
            EventSystem.current.RaycastAll(_pointerData, m_uiRaycastResults);

            foreach (RaycastResult _result in m_uiRaycastResults)
            {
                if (_result.module is GraphicRaycaster)
                    return true;
            }

            return false;
        }

        private void FaceAimedCell(GridCell _targetCell)
        {
            Owner.TryGetModule(out EntityActionQueueModule _queue);

            if (_queue.IsProcessing)
                return;

            Owner.TryGetModule(out EntityCombatMoverModule _combatMover);
            _combatMover.FaceTowards(_targetCell.transform.position);
        }

        private void ShowLaunchZone(CardInstance _card, GridCell _entityCell)
        {
            m_targetCells.Clear();
            m_blockedTargetCells.Clear();

            ZoneDefinition _targetZone = _card.TargetZone;
            m_grid.GetCellsInZone(_entityCell.Coordinate, _targetZone.Shape, _targetZone.MaxRange, _targetZone.MinRange, m_zoneCells);

            foreach (GridCell _cell in m_zoneCells)
            {
                if (!CardExecutor.AcceptsTargetCell(m_combatManager, _card, Owner, _cell))
                    continue;

                bool _hasLineOfSight = !_card.RequiresLineOfSight
                    || m_grid.HasLineOfSight(_entityCell, _cell, out GridCell _blockingCell, Owner);

                if (_hasLineOfSight)
                    m_targetCells.Add(_cell);
                else
                    m_blockedTargetCells.Add(_cell);
            }

            m_targetZoneHighlight.Set(m_targetCells);
            m_targetZoneBlockedHighlight.Set(m_blockedTargetCells);
        }

        private void EnqueueMove()
        {
            Owner.TryGetModule(out EntityActionQueueModule _queue);
            _queue.Enqueue(new MoveAction(Owner, m_pathCells));
        }

        private void PlayCard(CardInstance _card, GridCell _targetCell)
        {
            Owner.TryGetModule(out EntityActionResourceModule _resources);

            if (!_resources.TrySpend(_card.CostResource, _card.Cost))
                return;

            Owner.TryGetModule(out EntityActionQueueModule _queue);

            m_combatManager.Deck.Play(_card);
            _queue.Enqueue(new PlayCardAction(m_combatManager, _card, Owner, _targetCell));
        }

        private bool CanAfford(CardInstance _card)
        {
            Owner.TryGetModule(out EntityActionResourceModule _resources);
            return !_card.IsUnplayable && _resources.CanAfford(_card.CostResource, _card.Cost);
        }

        private int GetRemainingMovementPoints()
        {
            Owner.TryGetModule(out EntityCombatMoverModule _combatMover);
            return _combatMover.RemainingMovementPoints;
        }

        private void ClearMoveHighlights()
        {
            m_movementRangeHighlight.Clear();
            m_movementPathHighlight.Clear();
        }

        private void ClearCardHighlights()
        {
            m_targetZoneHighlight.Clear();
            m_targetZoneBlockedHighlight.Clear();
            m_effectZoneHighlight.Clear();
        }
    }
}
