using System;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.EnemyAI;
using Sirenix.OdinInspector;
using UnityEngine;
using Utils;

namespace Deckbuilder.Enemies
{
    [Serializable]
    public struct EnemySpawn
    {
        public Entity prefab;
        [Range(1, 3)] public int level;

        public EnemySpawn(Entity _prefab, int _level)
        {
            prefab = _prefab;
            level = _level;
        }

        public override string ToString()
        {
            return $"{prefab.name} Lv.{level}";
        }
    }

    [CreateAssetMenu(fileName = "NewEnemyFamily", menuName = "Deckbuilder/Enemy Family")]
    public class EnemyFamily : ScriptableObject
    {
        [Serializable]
        public struct Member
        {
            public Entity prefab;
            public MonsterRank rank;
        }

        [SerializeField, Required] private List<Member> m_members = new();

        public IReadOnlyList<Member> Members => m_members;

        public static List<EnemySpawn> ComposeFight(IReadOnlyList<EnemyFamily> _families, FightType _fightType)
        {
            return RunRandom.GetStream(RandomChannel.Encounter).Pick(_families).ComposeFight(_fightType);
        }

        public List<EnemySpawn> ComposeFight(FightType _fightType)
        {
            RandomStream _random = RunRandom.GetStream(RandomChannel.Encounter);
            EncounterSettings _settings = GameConfig.Instance.gameSettings.encounters;
            List<int> _picks = EncounterComposer.Compose(m_members.ConvertAll(_member => _member.rank), _fightType, _settings, _random);

            return _picks.Select(_index => new EnemySpawn(m_members[_index].prefab, EncounterComposer.RollLevel(_settings, _random))).ToList();
        }
    }
}
