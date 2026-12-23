namespace Stats
{
    public class EntityStatModule : EntityModule
    {
        private const string LevelModifierId = "Level";

        public int Level { get; private set; } = 1;
        public float DamageMultiplier { get; private set; } = 1f;

        protected override void OnInitialize()
        {
            base.OnInitialize();

            StatManager.Instance.RegisterInstance(gameObject, Owner.EntityType);
        }

        public override void Cleanup()
        {
            base.Cleanup();

            StatManager.Instance.UnregisterInstance(gameObject);
        }

        private void OnDestroy()
        {
            if (StatManager.Instance != null)
                StatManager.Instance.UnregisterInstance(gameObject);
        }

        public void SetLevel(int _level, float _statMultiplier)
        {
            Level = _level;
            DamageMultiplier = _statMultiplier;

            float _maxHealth = GetValue(StatType.MaxHealth);
            AddModifier(new StatModifier(Owner.EntityType, StatType.MaxHealth, UnityEngine.Mathf.Round(_maxHealth * _statMultiplier) - _maxHealth, ModifierType.Flat, LevelModifierId));
        }

        public float GetValue(StatType type)         => StatManager.Instance.GetInstanceValue(gameObject, type);
        public void AddModifier(StatModifier mod)    => StatManager.Instance.AddInstanceModifier(gameObject, mod);
        public void RemoveModifier(StatModifier mod) => StatManager.Instance.RemoveInstanceModifier(gameObject, mod);
    }
}
