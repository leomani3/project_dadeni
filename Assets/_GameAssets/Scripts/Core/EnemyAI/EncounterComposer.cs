using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Utils;

namespace Deckbuilder.EnemyAI
{
    public enum MonsterRank
    {
        Easy = 0,
        Medium = 1,
        Hard = 2,
        Elite = 3
    }

    public enum FightType
    {
        Easy = 0,
        Normal = 1,
        Elite = 2
    }

    [Serializable]
    public class EncounterSettings
    {
        [Min(1)] public int easyCost = 1;
        [Min(1)] public int mediumCost = 2;
        [Min(1)] public int hardCost = 4;
        [Min(1)] public int easyFightBudget = 3;
        [Min(1)] public int normalFightBudget = 4;
        [Min(0)] public int eliteCompanionBudget = 2;
        [Min(0)] public int guaranteedEasyFights = 2;
        public float[] levelWeights = { 70f, 22f, 8f };
        [Min(0f)] public float statBonusPerLevel = 0.25f;

        public int GetCost(MonsterRank _rank)
        {
            switch (_rank)
            {
                case MonsterRank.Easy:
                    return easyCost;

                case MonsterRank.Medium:
                    return mediumCost;

                case MonsterRank.Hard:
                    return hardCost;

                default:
                    throw new ArgumentOutOfRangeException(nameof(_rank), _rank, "This rank is never bought with a budget.");
            }
        }

        public int GetBudget(FightType _fightType)
        {
            switch (_fightType)
            {
                case FightType.Easy:
                    return easyFightBudget;

                case FightType.Normal:
                    return normalFightBudget;

                case FightType.Elite:
                    return eliteCompanionBudget;

                default:
                    throw new ArgumentOutOfRangeException(nameof(_fightType), _fightType, "This fight type has no budget.");
            }
        }

        public float GetStatMultiplier(int _level)
        {
            return 1f + statBonusPerLevel * (_level - 1);
        }
    }

    public static class EncounterComposer
    {
        public static List<int> Compose(IReadOnlyList<MonsterRank> _ranks, FightType _fightType, EncounterSettings _settings, RandomStream _random)
        {
            List<int> _members = new List<int>();

            if (_fightType == FightType.Elite)
                _members.Add(_random.Pick(GetIndices(_ranks, _rank => _rank == MonsterRank.Elite)));

            List<int> _candidates = GetIndices(_ranks, _rank => CanBuy(_rank, _fightType));
            int _budget = _settings.GetBudget(_fightType);

            while (true)
            {
                _candidates.RemoveAll(_index => _settings.GetCost(_ranks[_index]) > _budget);

                if (_candidates.Count == 0)
                    return _members;

                int _member = _random.Pick(_candidates);
                _budget -= _settings.GetCost(_ranks[_member]);
                _members.Add(_member);
            }
        }

        public static int RollLevel(EncounterSettings _settings, RandomStream _random)
        {
            return IntentScoring.PickWeighted(_settings.levelWeights, _random) + 1;
        }

        private static bool CanBuy(MonsterRank _rank, FightType _fightType)
        {
            return _rank == MonsterRank.Easy || _rank == MonsterRank.Medium || (_rank == MonsterRank.Hard && _fightType == FightType.Normal);
        }

        private static List<int> GetIndices(IReadOnlyList<MonsterRank> _ranks, Func<MonsterRank, bool> _matches)
        {
            return Enumerable.Range(0, _ranks.Count).Where(_index => _matches(_ranks[_index])).ToList();
        }
    }
}
