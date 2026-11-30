using System;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class SummonCardAction : CardAction
    {
        [SerializeField] private Entity m_entityPrefab;

        public Entity EntityPrefab => m_entityPrefab;

        public override string DescriptionFormat => "Summon {0}";
        public override object[] DescriptionValues => new object[] { m_entityPrefab.name };

        public override void Preview(CardOutcomePreview _preview)
        {
        }

        public override void ApplyToTargetCell(CardActionContext _context)
        {
            if (_context.TargetCell.IsOccupied)
            {
                Debug.LogWarning("Cannot summon, target cell is already occupied.");
                return;
            }

            _context.CombatManager.SpawnEntity(m_entityPrefab, _context.TargetCell);
        }
    }
}
