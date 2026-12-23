using System;
using System.Collections.Generic;
using UnityEngine;
using Utils;

namespace Deckbuilder.EnemyAI
{
    [Serializable]
    public class AbilityScoring
    {
        public float weightNear = 1f;
        public float weightFar = 1f;
        public int nearDistance = 1;
        public int farDistance = 6;
        [Range(0f, 1f)] public float diminishingReturns;
        [Range(0f, 1f)] public float repeatPenalty;
        public int firstTurn = 1;
        public int cooldown = 1;
        public int dueAfter;
    }

    public struct IntentSituation
    {
        public int DistanceToTarget;
        public int Turn;
        public int? LastUsedTurn;
        public int AlliesWithSameIntent;
        public float Factor;
    }

    public static class IntentScoring
    {
        private const float StrongestDrop = 0.95f;

        public static float Score(AbilityScoring _scoring, IntentSituation _situation)
        {
            if (!IsReady(_scoring, _situation))
                return 0f;

            float _score = GetDistanceWeight(_scoring, _situation.DistanceToTarget) * _situation.Factor;
            _score *= Mathf.Pow(1f - StrongestDrop * _scoring.diminishingReturns, _situation.AlliesWithSameIntent);

            if (_situation.LastUsedTurn == _situation.Turn - 1)
                _score *= 1f - _scoring.repeatPenalty;

            return Mathf.Max(0f, _score);
        }

        public static bool IsReady(AbilityScoring _scoring, IntentSituation _situation)
        {
            if (_situation.Turn < _scoring.firstTurn)
                return false;

            return !_situation.LastUsedTurn.HasValue || _situation.Turn - _situation.LastUsedTurn.Value >= _scoring.cooldown;
        }

        public static bool IsDue(AbilityScoring _scoring, IntentSituation _situation)
        {
            if (_scoring.dueAfter <= 0 || !IsReady(_scoring, _situation))
                return false;

            return !_situation.LastUsedTurn.HasValue || _situation.Turn - _situation.LastUsedTurn.Value >= _scoring.dueAfter;
        }

        public static int Choose(IReadOnlyList<AbilityScoring> _scorings, IReadOnlyList<IntentSituation> _situations, RandomStream _random)
        {
            List<float> _scores = new List<float>();
            bool _isAnyDue = false;

            for (int _i = 0; _i < _scorings.Count; _i++)
                _isAnyDue |= IsDue(_scorings[_i], _situations[_i]) && Score(_scorings[_i], _situations[_i]) > 0f;

            for (int _i = 0; _i < _scorings.Count; _i++)
                _scores.Add(_isAnyDue && !IsDue(_scorings[_i], _situations[_i]) ? 0f : Score(_scorings[_i], _situations[_i]));

            return PickWeighted(_scores, _random);
        }

        public static int PickWeighted(IReadOnlyList<float> _weights, RandomStream _random)
        {
            float _total = 0f;

            foreach (float _weight in _weights)
                _total += _weight;

            if (_total <= 0f)
                return 0;

            float _roll = _random.Value() * _total;
            int _lastPositive = 0;

            for (int _i = 0; _i < _weights.Count; _i++)
            {
                if (_weights[_i] <= 0f)
                    continue;

                _lastPositive = _i;
                _roll -= _weights[_i];

                if (_roll < 0f)
                    return _i;
            }

            return _lastPositive;
        }

        private static float GetDistanceWeight(AbilityScoring _scoring, int _distance)
        {
            return Mathf.Lerp(_scoring.weightNear, _scoring.weightFar, Mathf.InverseLerp(_scoring.nearDistance, _scoring.farDistance, _distance));
        }
    }
}
