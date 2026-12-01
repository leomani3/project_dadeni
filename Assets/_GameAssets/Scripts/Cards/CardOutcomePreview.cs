using System.Collections.Generic;
using System.Linq;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Effects;
using Deckbuilder.StatusEffects;
using UnityEngine;

namespace Deckbuilder.Cards
{
    public class CardOutcomePreview
    {
        private readonly List<UnitOutcomePreview> m_units = new();

        public UnitOutcomePreview Caster { get; }
        public IReadOnlyList<UnitOutcomePreview> Units => m_units;
        public CardTargets Targets { get; }

        public CardOutcomePreview(CardInstance _card, CardTargets _targets)
        {
            Targets = _targets;
            Caster = new UnitOutcomePreview(_targets.Caster, _card.Type == CardType.Attack);
            Caster.PayCost(_card.CostResource, _card.Cost);
            m_units.Add(Caster);

            foreach (Entity _entity in _targets.Units)
            {
                bool _isConcerned = _targets.IsInEffectZone(_entity) || _card.Actions.Any(_action => _action.Affects(_entity, _targets));

                if (_entity != _targets.Caster && _isConcerned)
                    m_units.Add(new UnitOutcomePreview(_entity, false));
            }

            if (_card.IsPower)
                return;

            foreach (CardAction _action in _card.Actions)
                _action.Preview(this);
        }
    }

    public class UnitOutcomePreview
    {
        private readonly Dictionary<StatusEffectType, StatusEffect> m_statusEffects;
        private readonly List<KeyValuePair<ActionResourceConfig, int>> m_resourceGains = new();
        private readonly EntityActionResourceModule m_resources;
        private readonly float m_maxHealth;
        private readonly bool m_isAttacking;
        private float m_health;
        private int m_block;
        private ActionResourceConfig m_costResource;
        private int m_cost;

        public Entity Entity { get; }
        public bool TakesDamage { get; private set; }
        public float HealthLost { get; private set; }
        public float HealthGained { get; private set; }
        public int BlockLost { get; private set; }
        public int BlockGained { get; private set; }
        public bool IsKilled { get; private set; }
        public float Health => m_health;
        public int Block => m_block;
        public IReadOnlyDictionary<StatusEffectType, StatusEffect> StatusEffects => m_statusEffects;
        public IReadOnlyList<KeyValuePair<ActionResourceConfig, int>> ResourceGains => m_resourceGains;

        public UnitOutcomePreview(Entity _entity, bool _isAttacking)
        {
            m_isAttacking = _isAttacking;
            Entity = _entity;
            _entity.TryGetModule(out EntityHealthModule _healthModule);
            _entity.TryGetModule(out StatusEffectModule _statusEffectModule);
            _entity.TryGetModule(out m_resources);

            m_health = _healthModule.CurrentHealth;
            m_maxHealth = _healthModule.MaxHealth;
            m_block = _healthModule.Block;
            m_statusEffects = _statusEffectModule.CopyStatusEffects();
        }

        public void PayCost(ActionResourceConfig _resource, int _cost)
        {
            m_costResource = _resource;
            m_cost = _cost;
        }

        public float ModifyDamageDealt(float _damage)
        {
            return StatusEffectModule.ModifyDamageDealt(m_statusEffects, _damage, m_isAttacking);
        }

        public void TakeDamage(float _amount)
        {
            if (IsKilled)
                return;

            TakesDamage = true;

            if (_amount <= 0f)
                return;

            int _damage = Mathf.FloorToInt(StatusEffectModule.ModifyDamageTaken(m_statusEffects, _amount));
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
            if (IsKilled || _amount <= 0f)
                return;

            int _gainedBlock = Mathf.Max(0, Mathf.FloorToInt(StatusEffectModule.ModifyBlockGained(m_statusEffects, _amount)));
            m_block += _gainedBlock;
            BlockGained += _gainedBlock;
        }

        public void Heal(float _amount)
        {
            if (IsKilled || _amount <= 0f)
                return;

            float _healthGained = Mathf.Min(_amount, m_maxHealth - m_health);
            m_health += _healthGained;
            HealthGained += _healthGained;
        }

        public void ApplyStatusEffect(EffectConfig _config, int _stacks)
        {
            if (IsKilled)
                return;

            if (_config.IsDebuff && _stacks > 0 && m_statusEffects.TryGetValue(StatusEffectType.Artifact, out StatusEffect _artifact))
            {
                AddStacks(_artifact.Config, -1);
                return;
            }

            AddStacks(_config, _stacks);
        }

        public void GainResource(ActionResourceConfig _resource, int _amount)
        {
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

        private void AddStacks(EffectConfig _config, int _stacks)
        {
            if (!m_statusEffects.TryGetValue(_config.Type, out StatusEffect _statusEffect))
            {
                _statusEffect = new StatusEffect(_config);
                m_statusEffects.Add(_config.Type, _statusEffect);
            }

            _statusEffect.Stacks += _stacks;

            if (_statusEffect.IsExpired)
                m_statusEffects.Remove(_config.Type);
        }
    }
}
