using System.Collections.Generic;
using Deckbuilder.StatusEffects;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.UI
{
    [RequireComponent(typeof(Entity))]
    public class EntityStatusTooltip : TooltipSource
    {
        private const int BOUNDS_CORNER_COUNT = 8;

        [SerializeField, Required] private Entity m_entity;

        private void Reset()
        {
            m_entity = GetComponent<Entity>();
        }

        public override void CollectTooltips(List<TooltipContent> _tooltips)
        {
            m_entity.TryGetModule(out EntityHealthModule _health);

            if (_health.IsDead)
                return;

            m_entity.TryGetModule(out StatusEffectModule _statusEffectModule);

            foreach (StatusEffect _statusEffect in _statusEffectModule.StatusEffects)
                _tooltips.Add(new TooltipContent(_statusEffect.Config.DisplayName, _statusEffect.Config.BuildDescription(_statusEffect.Stacks)));
        }

        public override Rect GetScreenRect()
        {
            Camera _camera = CameraManager.Instance.MainCam;
            Bounds _bounds = m_entity.Collider.bounds;
            Vector2 _min = Vector2.positiveInfinity;
            Vector2 _max = Vector2.negativeInfinity;

            for (int _corner = 0; _corner < BOUNDS_CORNER_COUNT; _corner++)
            {
                Vector3 _direction = new Vector3(
                    (_corner & 1) == 0 ? -1f : 1f,
                    (_corner & 2) == 0 ? -1f : 1f,
                    (_corner & 4) == 0 ? -1f : 1f);

                Vector2 _screenPoint = _camera.WorldToScreenPoint(_bounds.center + Vector3.Scale(_bounds.extents, _direction));
                _min = Vector2.Min(_min, _screenPoint);
                _max = Vector2.Max(_max, _screenPoint);
            }

            return Rect.MinMaxRect(_min.x, _min.y, _max.x, _max.y);
        }
    }
}
