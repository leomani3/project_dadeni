using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deckbuilder.Grid
{
    public class CellHighlightSource
    {
        private const float BaseHeight = 0.012f;
        private const float HeightPerOrder = 0.0008f;

        private static readonly int FillColorId = Shader.PropertyToID("_FillColor");
        private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        private static readonly int InkColorId = Shader.PropertyToID("_InkColor");
        private static readonly int GlowId = Shader.PropertyToID("_Glow");
        private static readonly int PulseId = Shader.PropertyToID("_Pulse");
        private static readonly int InkWidthId = Shader.PropertyToID("_InkWidth");
        private static readonly int InsetId = Shader.PropertyToID("_Inset");
        private static readonly int CornerRadiusId = Shader.PropertyToID("_CornerRadius");
        private static readonly int EdgeWidthId = Shader.PropertyToID("_EdgeWidth");
        private static readonly int CenterFillId = Shader.PropertyToID("_CenterFill");
        private static readonly int FillFalloffId = Shader.PropertyToID("_FillFalloff");
        private static readonly int HatchStrengthId = Shader.PropertyToID("_HatchStrength");
        private static readonly int CornerBracketId = Shader.PropertyToID("_CornerBracket");
        private static readonly int CrossSizeId = Shader.PropertyToID("_CrossSize");
        private static readonly int WallColorId = Shader.PropertyToID("_WallColor");
        private static readonly int WallHeightId = Shader.PropertyToID("_WallHeight");
        private static readonly int PathWidthId = Shader.PropertyToID("_PathWidth");
        private static readonly int ArrowWidthId = Shader.PropertyToID("_ArrowWidth");
        private static readonly int ArrowLengthId = Shader.PropertyToID("_ArrowLength");

        private static readonly GridCell[] s_noCells = { };

        private readonly ArenaGrid m_grid;
        private readonly GameObject m_gameObject;
        private readonly Transform m_transform;
        private readonly MeshRenderer m_meshRenderer;
        private readonly Material m_material;
        private readonly Mesh m_mesh;

        private readonly List<GridCell> m_cells = new();
        private readonly List<GridCell> m_pendingCells = new();
        private readonly HashSet<GridCell> m_pendingCellSet = new();
        private readonly HashSet<GridCell> m_outlineOnlyCells = new();

        private CellHighlightStyle m_style;
        private bool m_isVisible = true;

        public CellHighlightStyle Style => m_style;
        public IReadOnlyList<GridCell> Cells => m_cells;
        public bool IsVisible => m_isVisible;
        public bool IsReleased { get; private set; }

        internal bool IsDirty { get; private set; }

        internal CellHighlightSource(ArenaGrid _grid, Material _material, CellHighlightStyle _style)
        {
            m_grid = _grid;
            m_style = _style;

            m_gameObject = new GameObject($"CellHighlight_{_style.name}");
            m_transform = m_gameObject.transform;
            m_transform.SetParent(_grid.CellsRoot, false);

            m_mesh = new Mesh { name = m_gameObject.name };
            m_mesh.MarkDynamic();

            MeshFilter _meshFilter = m_gameObject.AddComponent<MeshFilter>();
            _meshFilter.sharedMesh = m_mesh;

            m_material = new Material(_material) { name = m_gameObject.name };

            m_meshRenderer = m_gameObject.AddComponent<MeshRenderer>();
            m_meshRenderer.sharedMaterial = m_material;
            m_meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            m_meshRenderer.receiveShadows = false;
            m_meshRenderer.enabled = false;

            IsDirty = true;
        }

        public void Set(IEnumerable<GridCell> _cells)
        {
            Set(_cells, s_noCells);
        }

        public void Set(IEnumerable<GridCell> _cells, IEnumerable<GridCell> _outlineOnlyCells)
        {
            m_pendingCells.Clear();
            m_pendingCellSet.Clear();

            foreach (GridCell _cell in _cells)
            {
                if (_cell != null && !_cell.IsObstacle && m_pendingCellSet.Add(_cell))
                    m_pendingCells.Add(_cell);
            }

            if (IsSameAsCurrent(m_pendingCells) && m_outlineOnlyCells.SetEquals(_outlineOnlyCells))
                return;

            m_cells.Clear();
            m_cells.AddRange(m_pendingCells);

            m_outlineOnlyCells.Clear();
            m_outlineOnlyCells.UnionWith(_outlineOnlyCells);

            IsDirty = true;
        }

        private bool IsSameAsCurrent(List<GridCell> _cells)
        {
            if (_cells.Count != m_cells.Count)
                return false;

            for (int _i = 0; _i < _cells.Count; _i++)
            {
                if (_cells[_i] != m_cells[_i])
                    return false;
            }

            return true;
        }

        public void Clear()
        {
            if (m_cells.Count == 0)
                return;

            m_cells.Clear();

            IsDirty = true;
        }

        public void SetStyle(CellHighlightStyle _style)
        {
            if (m_style == _style)
                return;

            m_style = _style;
            IsDirty = true;
        }

        public void SetVisible(bool _isVisible)
        {
            if (m_isVisible == _isVisible)
                return;

            m_isVisible = _isVisible;
            IsDirty = true;
        }

        public void Release()
        {
            if (IsReleased)
                return;

            IsReleased = true;

            Object.Destroy(m_gameObject);
            Object.Destroy(m_mesh);
            Object.Destroy(m_material);
        }

        internal void Rebuild(CellHighlightMeshBuilder _meshBuilder)
        {
            IsDirty = false;

            bool _isDrawn = m_isVisible && m_cells.Count > 0;
            m_meshRenderer.enabled = _isDrawn;

            if (!_isDrawn)
            {
                m_mesh.Clear();
                return;
            }

            m_transform.localPosition = new Vector3(0f, BaseHeight + m_style.Order * HeightPerOrder, 0f);
            m_meshRenderer.sortingOrder = m_style.Order;

            m_material.SetColor(FillColorId, m_style.FillColor);
            m_material.SetColor(EdgeColorId, m_style.EdgeColor);
            m_material.SetColor(InkColorId, m_style.InkColor);
            m_material.SetFloat(GlowId, m_style.Glow);
            m_material.SetFloat(PulseId, m_style.Pulse);
            m_material.SetFloat(InkWidthId, m_style.InkWidth);
            m_material.SetFloat(InsetId, m_style.Inset);
            m_material.SetFloat(CornerRadiusId, m_style.CornerRadius);
            m_material.SetFloat(EdgeWidthId, m_style.EdgeWidth);
            m_material.SetFloat(CenterFillId, m_style.CenterFill);
            m_material.SetFloat(FillFalloffId, m_style.FillFalloff);
            m_material.SetFloat(HatchStrengthId, m_style.HatchStrength);
            m_material.SetFloat(CornerBracketId, m_style.CornerBracket);
            m_material.SetFloat(CrossSizeId, m_style.CrossSize);
            m_material.SetColor(WallColorId, m_style.WallColor);
            m_material.SetFloat(WallHeightId, m_style.WallHeight);
            m_material.SetFloat(PathWidthId, m_style.PathWidth);
            m_material.SetFloat(ArrowWidthId, m_style.ArrowWidth);
            m_material.SetFloat(ArrowLengthId, m_style.ArrowLength);

            _meshBuilder.Build(m_cells, m_outlineOnlyCells, m_grid.CellSize, m_style, m_mesh);
        }
    }
}
