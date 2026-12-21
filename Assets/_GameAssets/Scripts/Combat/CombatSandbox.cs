using System;
using System.Collections.Generic;
using Deckbuilder.Cards;
using Deckbuilder.Enemies;
using Sirenix.OdinInspector;
using UnityEngine;

[CreateAssetMenu(menuName = "Config/CombatSandbox")]
public class CombatSandbox : ScriptableObject
{
    private static CombatSandbox _instance;
    public static CombatSandbox Instance => _instance ?? Load();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticInstance()
    {
        _instance = null;
    }

    private static CombatSandbox Load()
    {
        _instance = Resources.Load<CombatSandbox>(nameof(CombatSandbox));

        if (_instance == null)
            throw new InvalidOperationException($"No {nameof(CombatSandbox)} asset was found in a Resources folder.");

        return _instance;
    }

    [Serializable]
    public struct EnemyEntry
    {
        public Entity prefab;
        [Min(1)] public int count;
    }

    [SerializeField] private bool _bootStraightIntoCombat = true;
    [SerializeField, Required] private CharacterConfig _character;
    [SerializeField] private string _seed = string.Empty;
    [SerializeField, Required] private List<EnemyFamily> _enemyFamilies = new List<EnemyFamily>();
    [SerializeField, Min(0)] private int _maxEnemiesPerCombat = 1;
    [SerializeField] private List<EnemyEntry> _forcedEnemies = new List<EnemyEntry>();
    [SerializeField] private List<CharacterConfig.StartingDeckEntry> _testDeck = new List<CharacterConfig.StartingDeckEntry>();

    public bool BootStraightIntoCombat => _bootStraightIntoCombat;
    public CharacterConfig Character => _character;
    public string Seed => _seed;

    private IReadOnlyList<CharacterConfig.StartingDeckEntry> DeckEntries => _testDeck.Count > 0 ? _testDeck : _character.StartingDeck;

    public List<CardInstance> BuildDeck()
    {
        List<CardInstance> _cards = new List<CardInstance>();

        foreach (CharacterConfig.StartingDeckEntry _entry in DeckEntries)
        {
            for (int _copy = 0; _copy < _entry.copies; _copy++)
                _cards.Add(new CardInstance(_entry.card, _entry.upgraded));
        }

        return _cards;
    }

    public List<Entity> BuildEnemyPrefabs()
    {
        if (_forcedEnemies.Count == 0)
            return PickFamilyEnemies();

        List<Entity> _prefabs = new List<Entity>();

        foreach (EnemyEntry _entry in _forcedEnemies)
        {
            for (int _copy = 0; _copy < _entry.count; _copy++)
                _prefabs.Add(_entry.prefab);
        }

        return _prefabs;
    }

    private List<Entity> PickFamilyEnemies()
    {
        List<Entity> _prefabs = new List<Entity>(EnemyFamily.PickRandom(_enemyFamilies).EnemyPrefabs);

        if (_maxEnemiesPerCombat == 0 || _prefabs.Count <= _maxEnemiesPerCombat)
            return _prefabs;

        RunRandom.GetStream(RandomChannel.Encounter).Shuffle(_prefabs);
        return _prefabs.GetRange(0, _maxEnemiesPerCombat);
    }

    public string ToDebugString()
    {
        List<string> _deckParts = new List<string>();

        foreach (CharacterConfig.StartingDeckEntry _entry in DeckEntries)
            _deckParts.Add($"{_entry.card.Title}{(_entry.upgraded ? "+" : string.Empty)} x{_entry.copies}");

        List<string> _enemyParts = new List<string>();

        foreach (EnemyEntry _entry in _forcedEnemies)
            _enemyParts.Add($"{_entry.prefab.name} x{_entry.count}");

        List<string> _familyNames = _enemyFamilies.ConvertAll(_family => _family.name);

        return $"character={_character.Id} seed={_seed} deck=[{string.Join(", ", _deckParts)}] families=[{string.Join(", ", _familyNames)}] maxEnemies={_maxEnemiesPerCombat} forcedEnemies=[{string.Join(", ", _enemyParts)}]";
    }

    [Button]
    private void ForceSinglePrefab(Entity _prefab, int _count)
    {
        _forcedEnemies.Clear();
        _forcedEnemies.Add(new EnemyEntry { prefab = _prefab, count = Mathf.Max(1, _count) });

        MarkDirty();
    }

    private void MarkDirty()
    {
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(this);
#endif
    }
}
