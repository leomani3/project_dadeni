using System;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards;
using Deckbuilder.Enemies;
using Deckbuilder.EnemyAI;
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

    [SerializeField] private bool _bootStraightIntoCombat = true;
    [SerializeField, Required] private CharacterConfig _character;
    [SerializeField] private string _seed = string.Empty;
    [SerializeField, Required] private List<EnemyFamily> _enemyFamilies = new List<EnemyFamily>();
    [SerializeField, Tooltip("Played once, one entry per fight won in a row.")] private List<FightType> _openingFights = CreateDefaultOpeningFights();
    [SerializeField, Required, Tooltip("Repeated forever after the opening fights.")] private List<FightType> _loopedFights = CreateDefaultLoopedFights();
    [SerializeField, Tooltip("When not empty, every fight is exactly this group.")] private List<EnemySpawn> _forcedEnemies = new List<EnemySpawn>();
    [SerializeField] private List<CharacterConfig.StartingDeckEntry> _testDeck = new List<CharacterConfig.StartingDeckEntry>();

    [NonSerialized] private int _nextFightIndex;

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

    private static List<FightType> CreateDefaultOpeningFights()
    {
        return new List<FightType> { FightType.Easy, FightType.Easy };
    }

    private static List<FightType> CreateDefaultLoopedFights()
    {
        return new List<FightType> { FightType.Normal, FightType.Normal, FightType.Elite };
    }

    private FightType GetFightType(int _fightIndex)
    {
        if (_fightIndex < _openingFights.Count)
            return _openingFights[_fightIndex];

        return _loopedFights[(_fightIndex - _openingFights.Count) % _loopedFights.Count];
    }

    public void RestartFightSequence()
    {
        _nextFightIndex = 0;
    }

    public List<EnemySpawn> TakeNextFight()
    {
        FightType _fightType = GetFightType(_nextFightIndex);
        _nextFightIndex++;

        return _forcedEnemies.Count > 0 ? new List<EnemySpawn>(_forcedEnemies) : EnemyFamily.ComposeFight(_enemyFamilies, _fightType);
    }

    public string ToDebugString()
    {
        List<string> _deckParts = new List<string>();

        foreach (CharacterConfig.StartingDeckEntry _entry in DeckEntries)
            _deckParts.Add($"{_entry.card.Title}{(_entry.upgraded ? "+" : string.Empty)} x{_entry.copies}");

        List<string> _familyNames = _enemyFamilies.ConvertAll(_family => _family.name);

        return $"character={_character.Id} seed={_seed} deck=[{string.Join(", ", _deckParts)}] families=[{string.Join(", ", _familyNames)}] openingFights=[{string.Join(", ", _openingFights)}] loopedFights=[{string.Join(", ", _loopedFights)}] forcedEnemies=[{string.Join(", ", _forcedEnemies)}]";
    }

    [Button]
    private void TestFamily(EnemyFamily _family, FightType _fightType)
    {
        _forcedEnemies.Clear();
        _enemyFamilies = new List<EnemyFamily> { _family };
        _openingFights.Clear();
        _loopedFights = new List<FightType> { _fightType };

        MarkDirty();
    }

    [Button]
    private void TestMonster(Entity _prefab, int _count = 1, int _level = 1)
    {
        _forcedEnemies.Clear();

        for (int _copy = 0; _copy < Mathf.Max(1, _count); _copy++)
            _forcedEnemies.Add(new EnemySpawn(_prefab, Mathf.Clamp(_level, 1, 3)));

        MarkDirty();
    }

    [Button]
    private void BackToRandomFights()
    {
        _forcedEnemies.Clear();
        _openingFights = CreateDefaultOpeningFights();
        _loopedFights = CreateDefaultLoopedFights();
#if UNITY_EDITOR
        _enemyFamilies = UnityEditor.AssetDatabase.FindAssets($"t:{nameof(EnemyFamily)}")
            .Select(_guid => UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyFamily>(UnityEditor.AssetDatabase.GUIDToAssetPath(_guid)))
            .ToList();
#endif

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
