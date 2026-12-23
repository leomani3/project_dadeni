using System.Collections.Generic;
using Deckbuilder.Enemies;

public class CombatRoom : Room
{
    public void Init(IReadOnlyList<EnemySpawn> _enemies)
    {
        RunManager.Instance.StartCombat(_enemies);
    }
}