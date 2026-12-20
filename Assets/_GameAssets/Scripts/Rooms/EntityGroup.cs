using System;
using System.Collections.Generic;
using Deckbuilder.Enemies;
using Sirenix.OdinInspector;
using UnityEngine;
using Utils;

public class EntityGroup : MonoBehaviour
{
    private const int MaxPlacementAttempts = 30;
    private const float GoldenAngleDegrees = 137.5f;

    [SerializeField, Required] private List<EnemyFamily> _enemyFamilies = new List<EnemyFamily>();
    [SerializeField] private float _spawnRadius = 3f;
    [SerializeField] private float _minDistanceBetweenEntities = 1.5f;

    private readonly List<Entity> _entities = new List<Entity>();
    private readonly List<Entity> _spawnedEntityPrefabs = new List<Entity>();
    private readonly Dictionary<Entity, Action> _deathHandlers = new Dictionary<Entity, Action>();

    private void Awake()
    {
        Init(EnemyFamily.PickRandom(_enemyFamilies).EnemyPrefabs);
    }

    public void Init(IReadOnlyList<Entity> _entitiesToSpawn)
    {
        foreach (Entity _entityPrefab in _entitiesToSpawn)
            Spawn(_entityPrefab);
    }

    public void ClearEntities()
    {
        for (int i = _entities.Count - 1; i >= 0; i--)
        {
            Entity _entity = _entities[i];
            Forget(_entity);
            _entity.Despawn();
        }
    }

    private Entity Spawn(Entity _entityPrefab)
    {
        Entity _entity = Instantiate(_entityPrefab, GetFreeSpawnPosition(), CusRandom.Rotation(RotationAxis.Y), transform);
        _entity.onFightQuery += OnEntityFightQuery;

        Action _deathHandler = () => Forget(_entity);
        _deathHandlers.Add(_entity, _deathHandler);
        _entity.TryGetModule(out EntityHealthModule _healthModule);
        _healthModule.OnDeathStart += _deathHandler;

        _entities.Add(_entity);
        _spawnedEntityPrefabs.Add(_entityPrefab);

        return _entity;
    }

    private void Forget(Entity _entity)
    {
        _entity.onFightQuery -= OnEntityFightQuery;

        _entity.TryGetModule(out EntityHealthModule _healthModule);
        _healthModule.OnDeathStart -= _deathHandlers[_entity];
        _deathHandlers.Remove(_entity);

        int _index = _entities.IndexOf(_entity);
        _entities.RemoveAt(_index);
        _spawnedEntityPrefabs.RemoveAt(_index);
    }

    private Vector3 GetFreeSpawnPosition()
    {
        for (int _attempt = 0; _attempt < MaxPlacementAttempts; _attempt++)
        {
            Vector3 _candidatePosition = transform.position + CusRandom.Disk(_spawnRadius);

            if (IsFarEnoughFromSpawnedEntities(_candidatePosition))
                return _candidatePosition;
        }

        return transform.position + GetSpiralOffset(_entities.Count);
    }

    private bool IsFarEnoughFromSpawnedEntities(Vector3 _candidatePosition)
    {
        float _squaredMinDistance = _minDistanceBetweenEntities * _minDistanceBetweenEntities;

        foreach (Entity _entity in _entities)
        {
            Vector3 _toEntity = _entity.transform.position - _candidatePosition;
            _toEntity.y = 0f;

            if (_toEntity.sqrMagnitude < _squaredMinDistance)
                return false;
        }

        return true;
    }

    private Vector3 GetSpiralOffset(int _index)
    {
        float _angle = _index * GoldenAngleDegrees * Mathf.Deg2Rad;
        float _radius = _minDistanceBetweenEntities * Mathf.Sqrt(_index);

        return new Vector3(Mathf.Cos(_angle) * _radius, 0f, Mathf.Sin(_angle) * _radius);
    }

    private void OnEntityFightQuery(Entity _entity)
    {
        _entity.onFightQuery -= OnEntityFightQuery;
        RunManager.Instance.StartCombat(_spawnedEntityPrefabs);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Color _gizmoColor = new Color(0.3f, 0.8f, 1f);

        UnityEditor.Handles.color = new Color(_gizmoColor.r, _gizmoColor.g, _gizmoColor.b, 0.1f);
        UnityEditor.Handles.DrawSolidDisc(transform.position, Vector3.up, _spawnRadius);

        UnityEditor.Handles.color = _gizmoColor;
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, _spawnRadius);
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, _minDistanceBetweenEntities * 0.5f);
    }
#endif
}
