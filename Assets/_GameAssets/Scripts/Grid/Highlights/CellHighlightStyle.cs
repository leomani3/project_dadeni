using UnityEngine;

namespace Deckbuilder.Grid
{
    public enum CellHighlightMode
    {
        Zone,
        Path
    }

    [CreateAssetMenu(fileName = "NewCellHighlightStyle", menuName = "Deckbuilder/Cell Highlight Style")]
    public class CellHighlightStyle : ScriptableObject
    {
        [SerializeField] private CellHighlightMode m_mode = CellHighlightMode.Zone;
        [SerializeField] private int m_order;
        [SerializeField] private Color m_fillColor = new(0.35f, 0.77f, 0.43f, 0.42f);
        [SerializeField] private Color m_edgeColor = new(0.35f, 0.77f, 0.43f, 1f);
        [SerializeField] private Color m_inkColor = new(0.02f, 0.02f, 0.03f, 0.8f);
        [SerializeField, Min(0f)] private float m_glow = 1f;
        [SerializeField, Range(0f, 1f)] private float m_pulse;
        [SerializeField, Range(0f, 0.2f)] private float m_inkWidth = 0.03f;

        [Header("Zone")]
        [SerializeField, Range(0f, 0.5f)] private float m_inset = 0.05f;
        [SerializeField, Range(0f, 0.5f)] private float m_cornerRadius = 0.14f;
        [SerializeField, Range(0f, 0.3f)] private float m_edgeWidth = 0.06f;
        [SerializeField, Range(0f, 1f)] private float m_centerFill = 0.6f;
        [SerializeField, Range(0.02f, 1f)] private float m_fillFalloff = 0.35f;
        [SerializeField, Range(0f, 1f)] private float m_hatchStrength;
        [SerializeField, Range(0f, 0.5f)] private float m_cornerBracket;
        [SerializeField, Range(0f, 0.5f)] private float m_crossSize;

        [Header("Wall")]
        [SerializeField] private Color m_wallColor = new(1f, 0.3f, 0.1f, 1f);
        [SerializeField, Min(0f)] private float m_wallHeight;

        [Header("Path")]
        [SerializeField, Min(0f)] private float m_pathWidth = 0.1f;
        [SerializeField, Min(0f)] private float m_arrowWidth = 0.36f;
        [SerializeField, Min(0.01f)] private float m_arrowLength = 0.55f;

        public CellHighlightMode Mode => m_mode;
        public int Order => m_order;
        public Color FillColor => m_fillColor;
        public Color EdgeColor => m_edgeColor;
        public Color InkColor => m_inkColor;
        public float Glow => m_glow;
        public float Pulse => m_pulse;
        public float InkWidth => m_inkWidth;
        public float Inset => m_inset;
        public float CornerRadius => m_cornerRadius;
        public float EdgeWidth => m_edgeWidth;
        public float CenterFill => m_centerFill;
        public float FillFalloff => m_fillFalloff;
        public float HatchStrength => m_hatchStrength;
        public float CornerBracket => m_cornerBracket;
        public float CrossSize => m_crossSize;
        public Color WallColor => m_wallColor;
        public float WallHeight => m_wallHeight;
        public float PathWidth => m_pathWidth;
        public float ArrowWidth => m_arrowWidth;
        public float ArrowLength => m_arrowLength;
    }
}
