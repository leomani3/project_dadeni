using System.Collections.Generic;
using Deckbuilder.Effects;
using Deckbuilder.Enemies;
using Deckbuilder.Text;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.UI
{
    [RequireComponent(typeof(Entity))]
    public class EntityStatusTooltip : TooltipSource
    {
        private const int BOUNDS_CORNER_COUNT = 8;

        [SerializeField, Required] private Entity m_entity;
        [SerializeField, Min(0f), Tooltip("World units kept free on each side, so tooltips hide neither the model nor its HUD.")] private float m_sideMargin = 1f;
        [SerializeField, Tooltip("On: the tooltips go to the docked corner of the screen instead of beside the unit, so they never cover the board.")] private bool m_isDocked = true;

        public override bool IsDocked => m_isDocked;

        private readonly List<TooltipContent> m_wordTooltips = new List<TooltipContent>();

        private void Reset()
        {
            m_entity = GetComponent<Entity>();
        }

        public override void CollectTooltips(List<TooltipContent> _tooltips)
        {
            m_entity.TryGetModule(out EntityHealthModule _health);

            if (_health.IsDead)
                return;

            m_entity.TryGetModule(out EffectModule _effects);
            _effects.CollectTooltips(_tooltips);

            if (m_entity.TryGetModule(out EnemyIntentModule _intent))
                _intent.CollectTooltips(_tooltips);

            CollectMentionedWords(_tooltips);
        }

        private void CollectMentionedWords(List<TooltipContent> _tooltips)
        {
            m_wordTooltips.Clear();

            foreach (TooltipContent _tooltip in _tooltips)
                AccentWordLibrary.Instance.CollectTooltips(_tooltip.body, m_wordTooltips);

            foreach (TooltipContent _word in m_wordTooltips)
            {
                if (!_tooltips.Exists(_tooltip => _tooltip.title == _word.title))
                    _tooltips.Add(_word);
            }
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

            Vector3 _marginPoint = _camera.WorldToScreenPoint(_bounds.center + _camera.transform.right * m_sideMargin);
            float _margin = _marginPoint.x - _camera.WorldToScreenPoint(_bounds.center).x;
            return Rect.MinMaxRect(_min.x - _margin, _min.y, _max.x + _margin, _max.y);
        }
    }
}
