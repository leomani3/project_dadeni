using UnityEngine;
using UnityEngine.UI;

namespace Deckbuilder.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class CardOutline : MaskableGraphic
    {
        [SerializeField, Min(0f)] private float _reach = 45f;

        private Texture2D _subjectDistanceMap;
        private Vector2 _subjectOffsetFromTop;
        private Vector2 _subjectSize;
        private bool _isGlowing;

        public override Texture mainTexture => _subjectDistanceMap != null ? _subjectDistanceMap : s_WhiteTexture;

        public void SetSubject(Texture2D _distanceMap)
        {
            _subjectDistanceMap = _distanceMap;
            SetMaterialDirty();
            SetVerticesDirty();
        }

        public void PlaceSubject(Vector2 _offsetFromTop, Vector2 _size)
        {
            _subjectOffsetFromTop = _offsetFromTop;
            _subjectSize = _size;
            SetVerticesDirty();
        }

        public void SetGlowing(bool _shouldGlow)
        {
            _isGlowing = _shouldGlow;
            SetVerticesDirty();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EnableShaderChannel();
        }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            EnableShaderChannel();
        }

        protected override void OnPopulateMesh(VertexHelper _vertexHelper)
        {
            _vertexHelper.Clear();

            Rect _rect = rectTransform.rect;
            Vector2 _halfSize = _rect.size * 0.5f;
            Vector2 _drawnSubjectSize = _subjectDistanceMap != null ? _subjectSize : Vector2.zero;
            Vector2 _subjectCenter = _subjectOffsetFromTop + Vector2.up * _halfSize.y;

            Bounds _bounds = new Bounds(Vector3.zero, _rect.size);
            if (_subjectDistanceMap != null)
                _bounds.Encapsulate(new Bounds(_subjectCenter, _drawnSubjectSize));
            _bounds.Expand(_reach * 2f);

            Vector4 _subject = new Vector4(_subjectCenter.x, _subjectCenter.y, _drawnSubjectSize.x, _drawnSubjectSize.y);
            Color32 _vertexColor = new Color(_isGlowing ? 1f : 0f, 0f, 0f, color.a);

            AddVertex(_vertexHelper, new Vector2(_bounds.min.x, _bounds.min.y), _rect.center, _halfSize, _subject, _vertexColor);
            AddVertex(_vertexHelper, new Vector2(_bounds.min.x, _bounds.max.y), _rect.center, _halfSize, _subject, _vertexColor);
            AddVertex(_vertexHelper, new Vector2(_bounds.max.x, _bounds.max.y), _rect.center, _halfSize, _subject, _vertexColor);
            AddVertex(_vertexHelper, new Vector2(_bounds.max.x, _bounds.min.y), _rect.center, _halfSize, _subject, _vertexColor);
            _vertexHelper.AddTriangle(0, 1, 2);
            _vertexHelper.AddTriangle(2, 3, 0);
        }

        private static void AddVertex(VertexHelper _vertexHelper, Vector2 _fromCenter, Vector2 _center, Vector2 _halfSize, Vector4 _subject, Color32 _vertexColor)
        {
            UIVertex _vertex = UIVertex.simpleVert;
            _vertex.position = _center + _fromCenter;
            _vertex.color = _vertexColor;
            _vertex.uv0 = new Vector4(_fromCenter.x, _fromCenter.y, _halfSize.x, _halfSize.y);
            _vertex.uv1 = _subject;
            _vertexHelper.AddVert(_vertex);
        }

        private void EnableShaderChannel()
        {
            if (canvas != null)
                canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
        }
    }
}
