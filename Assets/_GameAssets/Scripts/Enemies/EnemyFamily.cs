using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.Enemies
{
    [CreateAssetMenu(fileName = "NewEnemyFamily", menuName = "Deckbuilder/Enemy Family")]
    public class EnemyFamily : ScriptableObject
    {
        [SerializeField, Required] private List<Entity> m_enemyPrefabs = new();

        public IReadOnlyList<Entity> EnemyPrefabs => m_enemyPrefabs;

        public static EnemyFamily PickRandom(IReadOnlyList<EnemyFamily> _families)
        {
            return RunRandom.GetStream(RandomChannel.Encounter).Pick(_families);
        }
    }
}
