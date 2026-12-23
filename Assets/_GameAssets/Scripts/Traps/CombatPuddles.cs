using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Combat;
using Deckbuilder.Effects;
using Deckbuilder.Grid;
using Deckbuilder.UI;
using UnityEngine;

namespace Deckbuilder.Traps
{
    public class Puddle : TooltipSource
    {
        public CardInstance Card { get; private set; }
        public Team OwnerTeam { get; private set; }
        public EffectConfig Effect { get; private set; }
        public int Amount { get; private set; }
        public int TurnsLeft { get; set; }
        public override bool IsDocked => true;

        public void Fill(CardActionContext _context, EffectConfig _effect, int _amount, int _turnCount)
        {
            _context.Caster.TryGetModule(out EntityTeamModule _team);
            Card = _context.Card;
            OwnerTeam = _team.Team;
            Effect = _effect;
            Amount = _amount;
            TurnsLeft = _turnCount;
        }

        public bool Soaks(Entity _unit)
        {
            _unit.TryGetModule(out EntityTeamModule _team);
            return _team.Team != OwnerTeam;
        }

        public override void CollectTooltips(List<TooltipContent> _tooltips)
        {
            string _victim = OwnerTeam == Team.Enemy ? "You gain" : "Enemies gain";
            _tooltips.Add(new TooltipContent($"{Effect.DisplayName} puddle", TooltipContent.FormatBody($"{_victim} {{0}} {Effect.DisplayName} when entering it or ending a turn on it.\nTurns left: {{1}}", Amount, TurnsLeft)));
            AddMentionedWords(_tooltips);
        }

        public override Rect GetScreenRect()
        {
            return new Rect(CameraManager.Instance.MainCam.WorldToScreenPoint(transform.position), Vector2.zero);
        }
    }

    public class CombatPuddles
    {
        private readonly CombatManager m_combatManager;
        private readonly CellHighlightSource m_highlight;
        private readonly Dictionary<Vector2Int, Puddle> m_puddlesByCell = new Dictionary<Vector2Int, Puddle>();
        private Puddle m_hoveredPuddle;

        public CombatPuddles(CombatManager _combatManager, CellHighlightStyle _style)
        {
            m_combatManager = _combatManager;
            m_highlight = _combatManager.Grid.CreateHighlightSource(_style);
        }

        public void Place(CardActionContext _context, EffectConfig _effect, int _amount, int _turnCount)
        {
            ZoneDefinition _zone = _context.EffectZone;

            foreach (GridCell _cell in m_combatManager.Grid.GetCellsInZone(_context.TargetCell.Coordinate, _zone.Shape, _zone.MaxRange, _zone.MinRange))
            {
                if (_cell.IsObstacle)
                    continue;

                if (!m_puddlesByCell.TryGetValue(_cell.Coordinate, out Puddle _puddle))
                {
                    _puddle = new GameObject($"Puddle {_cell.Coordinate}").AddComponent<Puddle>();
                    _puddle.transform.position = _cell.transform.position;
                    m_puddlesByCell.Add(_cell.Coordinate, _puddle);
                }

                _puddle.Fill(_context, _effect, _amount, _turnCount);
            }

            RefreshHighlight();
        }

        public bool TryGetSoaking(Entity _unit, Vector2Int _coordinate, out Puddle _puddle)
        {
            return m_puddlesByCell.TryGetValue(_coordinate, out _puddle) && _puddle.Soaks(_unit);
        }

        public void Soak(Entity _unit, GridCell _cell)
        {
            if (TryGetSoaking(_unit, _cell.Coordinate, out Puddle _puddle))
                m_combatManager.TriggeredEffects.QueuePuddle(_puddle, _unit);
        }

        public void PassTurn()
        {
            foreach (KeyValuePair<Vector2Int, Puddle> _entry in m_puddlesByCell.ToList())
            {
                if (--_entry.Value.TurnsLeft <= 0)
                    Remove(_entry.Key);
            }

            RefreshHighlight();
        }

        public void ShowTooltipOf(GridCell _cellOrNull)
        {
            Puddle _puddle = null;

            if (_cellOrNull != null)
                m_puddlesByCell.TryGetValue(_cellOrNull.Coordinate, out _puddle);

            if (_puddle == m_hoveredPuddle)
                return;

            if (m_hoveredPuddle != null)
                m_hoveredPuddle.HideTooltips();

            m_hoveredPuddle = _puddle;

            if (m_hoveredPuddle != null)
                m_hoveredPuddle.ShowTooltips();
        }

        public void Clear()
        {
            foreach (Vector2Int _coordinate in m_puddlesByCell.Keys.ToList())
                Remove(_coordinate);

            m_highlight.Release();
        }

        private void Remove(Vector2Int _coordinate)
        {
            Object.Destroy(m_puddlesByCell[_coordinate].gameObject);
            m_puddlesByCell.Remove(_coordinate);
        }

        private void RefreshHighlight()
        {
            m_highlight.Set(m_puddlesByCell.Keys.Select(_coordinate => m_combatManager.Grid.GetCell(_coordinate)).ToList());
        }
    }
}
