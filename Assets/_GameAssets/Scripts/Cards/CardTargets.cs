using System;
using System.Collections.Generic;
using System.Linq;

namespace Deckbuilder.Cards
{
    public class CardTargets
    {
        private readonly List<Entity> m_entitiesInEffectZone;
        private readonly List<Entity> m_units;

        public Entity Caster { get; }
        public IReadOnlyList<Entity> EntitiesInEffectZone => m_entitiesInEffectZone;
        public IReadOnlyList<Entity> Units => m_units;

        public CardTargets(Entity _caster, IEnumerable<Entity> _entitiesInEffectZone, IEnumerable<Entity> _allUnits)
        {
            Caster = _caster;
            m_entitiesInEffectZone = _entitiesInEffectZone.ToList();
            m_units = m_entitiesInEffectZone.Union(_allUnits).ToList();
        }

        public static CardTargets None(Entity _caster)
        {
            return new CardTargets(_caster, Array.Empty<Entity>(), Array.Empty<Entity>());
        }

        public bool IsInEffectZone(Entity _entity)
        {
            return m_entitiesInEffectZone.Contains(_entity);
        }
    }
}
