using System.Collections.Generic;
using Deckbuilder.Cards;
using Deckbuilder.Effects;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;

[RequireComponent(typeof(EntityHealthModule))]
[RequireComponent(typeof(EffectModule))]
[DefaultExecutionOrder(1000)]
public class EntityHUDModule : EntityModule
{
    [SerializeField] private EntityHUD _hudPrefab;
    [SerializeField] private string _displayName;
    [SerializeField] private Transform _hudAnchor;
    [SerializeField, Min(0f)] private float _floatingTextSpacing = 40f;
    [SerializeField, Min(0f)] private float _floatingTextInterval = 0.05f;
    [SerializeField, Required] private Material _displacementGhostMaterial;

    private struct PendingFloatingText
    {
        public string Message;
        public FloatingTextType Type;
        public Color? Color;
        public bool ShowIcons;
    }

    private EntityHealthModule _healthModule;
    private EffectModule _effectModule;
    private EntityAnimationModule _animationModule;
    private EntityHUD _hud;
    private RunCanvas _runCanvas;
    private int _lastBlock;
    private bool _isOutcomePreviewShownThisFrame;
    private bool _isGhostShownThisFrame;
    private GameObject _displacementGhost;
    private bool _isHovered;
    private float _nextFloatingTextTime;
    private readonly Queue<PendingFloatingText> _pendingFloatingTexts = new Queue<PendingFloatingText>();
    private readonly List<float> _floatingTextSlotReleaseTimes = new List<float>();

    public bool IsHidden { get; set; }

    public override void OnAllModuleInitialized()
    {
        base.OnAllModuleInitialized();

        if (!GameFlow.Instance.IsInGameplay)
            return;

        Owner.TryGetModule(out _healthModule);
        _healthModule.OnHealthChanged += HandleHealthChanged;
        _healthModule.OnBlockChanged += HandleBlockChanged;
        _healthModule.OnDeathStart += HandleDeathStart;

        Owner.TryGetModule(out _effectModule);
        Owner.TryGetModule(out _animationModule);
        _effectModule.OnEffectsChanged += HandleEffectsChanged;
        _effectModule.OnEffectApplied += HandleEffectApplied;

        SpawnHUD();
    }

    public override void Cleanup()
    {
        base.Cleanup();

        _pendingFloatingTexts.Clear();
        _floatingTextSlotReleaseTimes.Clear();
        DestroyDisplacementGhost();
        _isHovered = false;
        IsHidden = false;

        if (_healthModule == null)
            return;

        UnsubscribeFromModules();
        DespawnHUD();
    }

    private void Update()
    {
        if (_pendingFloatingTexts.Count == 0 || Time.time < _nextFloatingTextTime)
            return;

        SpawnFloatingText(_pendingFloatingTexts.Dequeue());
        _nextFloatingTextTime = Time.time + _floatingTextInterval;
    }

    private void LateUpdate()
    {
        if (_hud != null)
        {
            if (!_isOutcomePreviewShownThisFrame)
                _hud.HideOutcomePreview();

            _hud.SetVisible(!IsHidden, false);
            _hud.SetDetailed(IsDetailed());
        }

        if (!_isGhostShownThisFrame)
            DestroyDisplacementGhost();

        _isOutcomePreviewShownThisFrame = false;
        _isGhostShownThisFrame = false;
    }

    private bool IsDetailed()
    {
        return _isHovered
            || _isOutcomePreviewShownThisFrame
            || (Keyboard.current != null && Keyboard.current.altKey.isPressed);
    }

    public void ShowOutcomePreviewThisFrame(UnitOutcomePreview unit)
    {
        _isOutcomePreviewShownThisFrame = true;
        _hud.ShowOutcomePreview(unit);

        if (unit.IsDisplaced)
            ShowDisplacementGhostThisFrame(unit.Coordinate);
    }

    private void ShowDisplacementGhostThisFrame(Vector2Int destination)
    {
        _isGhostShownThisFrame = true;

        if (_displacementGhost == null)
            BuildDisplacementGhost();

        Owner.TryGetModule(out EntityCombatMoverModule combatMover);
        _displacementGhost.transform.SetPositionAndRotation(combatMover.Grid.GetCell(destination).transform.position, Owner.transform.rotation);
    }

    private void BuildDisplacementGhost()
    {
        Transform ownerTransform = Owner.transform;
        Transform model = _animationModule.Animator.transform;

        _displacementGhost = new GameObject($"{Owner.name} Displacement Ghost");
        _displacementGhost.SetActive(false);
        _displacementGhost.transform.SetPositionAndRotation(ownerTransform.position, ownerTransform.rotation);

        GameObject clone = Instantiate(model.gameObject, model.position, model.rotation, _displacementGhost.transform);
        clone.transform.localScale = Vector3.one;
        clone.transform.localScale = DivideScale(model.lossyScale, clone.transform.lossyScale);

        StripToRenderers(clone);

        foreach (Renderer ghostRenderer in clone.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = new Material[ghostRenderer.sharedMaterials.Length];

            for (int index = 0; index < materials.Length; index++)
                materials[index] = _displacementGhostMaterial;

            ghostRenderer.sharedMaterials = materials;
            ghostRenderer.shadowCastingMode = ShadowCastingMode.Off;
            ghostRenderer.receiveShadows = false;
        }

        _displacementGhost.SetActive(true);
    }

    private static Vector3 DivideScale(Vector3 wanted, Vector3 current)
    {
        return new Vector3(wanted.x / current.x, wanted.y / current.y, wanted.z / current.z);
    }

    private static void StripToRenderers(GameObject clone)
    {
        foreach (ParticleSystemRenderer particles in clone.GetComponentsInChildren<ParticleSystemRenderer>(true))
            DestroyImmediate(particles);

        foreach (MonoBehaviour behaviour in clone.GetComponentsInChildren<MonoBehaviour>(true))
            DestroyImmediate(behaviour);

        foreach (Component component in clone.GetComponentsInChildren<Component>(true))
        {
            bool isKept = component is Transform || component is SkinnedMeshRenderer || component is MeshRenderer || component is MeshFilter;

            if (!isKept)
                DestroyImmediate(component);
        }
    }

    private void DestroyDisplacementGhost()
    {
        if (_displacementGhost != null)
            Destroy(_displacementGhost);

        _displacementGhost = null;
    }

    public void ShowIntent(Sprite icon, string value)
    {
        _hud.ShowIntent(icon, value);
    }

    public void SetHovered(bool isHovered)
    {
        _isHovered = isHovered;

        if (_hud != null)
            _hud.IsHovered = isHovered;
    }

    public void HideIntent()
    {
        if (_hud != null)
            _hud.HideIntent();
    }

    private void OnDisable()
    {
        if (_hud != null)
            _hud.SetVisible(false, true);
    }

    private void OnDestroy()
    {
        DestroyDisplacementGhost();
        DespawnHUD();
    }

    private void SpawnHUD()
    {
        _runCanvas = UIManager.Instance.GetCanvas<RunCanvas>();
        _hud = _runCanvas.SpawnEntityHUD(_hudPrefab);
        _hud.Setup(_hudAnchor, _animationModule.HitPoint, _displayName, _healthModule.MaxHealth, _healthModule.MaxHealth, _healthModule.Block);
        _lastBlock = _healthModule.Block;
    }

    public void ShowLevel(int level)
    {
        if (level > 1)
            _hud.SetDisplayName($"{_displayName}  Lv. {level}");
    }

    private void DespawnHUD()
    {
        if (_hud == null) return;

        _runCanvas.DespawnEntityHUD(_hud);
        _hud = null;
    }

    private void UnsubscribeFromModules()
    {
        _healthModule.OnHealthChanged -= HandleHealthChanged;
        _healthModule.OnBlockChanged -= HandleBlockChanged;
        _healthModule.OnDeathStart -= HandleDeathStart;
        _effectModule.OnEffectsChanged -= HandleEffectsChanged;
        _effectModule.OnEffectApplied -= HandleEffectApplied;
    }

    private void HandleHealthChanged(float currentHealth, float maxHealth, float delta, bool isCrit, bool suppressFeedback)
    {
        _hud.SetHealth(currentHealth, maxHealth, !suppressFeedback);

        if (!suppressFeedback)
            SpawnHealthChangeText(delta, isCrit);
    }

    private void HandleBlockChanged(int block)
    {
        _hud.SetBlock(block);

        if (block > _lastBlock)
            QueueFloatingText($"+{block - _lastBlock}", FloatingTextType.Block, GameConfig.Instance.uiSettings.shieldColor);

        _lastBlock = block;
    }

    private void HandleEffectsChanged()
    {
        _hud.SetEffects(_effectModule.GetShownEffects());
    }

    private void HandleEffectApplied(EffectConfig effect, int amount)
    {
        if (amount > 0)
            QueueFloatingText(effect.DisplayName, FloatingTextType.StatusEffect, null);
    }

    private void HandleDeathStart()
    {
        UnsubscribeFromModules();
        DespawnHUD();
    }

    private void SpawnHealthChangeText(float delta, bool isCrit)
    {
        if (delta < 0f)
            QueueFloatingText(Mathf.Abs(delta).ToString("N0"), isCrit ? FloatingTextType.CriticalDamage : FloatingTextType.Damage, null);
        else if (delta > 0f)
            QueueFloatingText($"+{delta:N0}", FloatingTextType.Heal, null);
    }

    private void QueueFloatingText(string message, FloatingTextType type, Color? color, bool showIcons = true)
    {
        _pendingFloatingTexts.Enqueue(new PendingFloatingText { Message = message, Type = type, Color = color, ShowIcons = showIcons });
    }

    private void SpawnFloatingText(PendingFloatingText text)
    {
        int slot = _floatingTextSlotReleaseTimes.FindIndex(releaseTime => releaseTime <= Time.time);

        if (slot < 0)
        {
            slot = _floatingTextSlotReleaseTimes.Count;
            _floatingTextSlotReleaseTimes.Add(0f);
        }

        float lifetime = FloatingTextManager.Instance.SpawnWorldText(_hudAnchor.position, text.Message, text.Type, text.Color, slot * _floatingTextSpacing, text.ShowIcons);
        _floatingTextSlotReleaseTimes[slot] = Time.time + lifetime;
    }
}
