using System.Collections.Generic;
using UnityEngine;

namespace Deckbuilder.Grid
{
    public class CellHighlightMeshBuilder
    {
        private const float ZoneSurface = 0f;
        private const float WallSurface = 1f;
        private const float PathSurface = 2f;
        private const float PathStartRatio = 0.3f;
        private const float PathTipRatio = 0.16f;
        private const float PathTurnRatio = 0.42f;
        private const int PathTurnSteps = 8;

        private static readonly Vector2Int[] s_sides = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        private readonly List<Vector3> m_vertices = new();
        private readonly List<Vector4> m_surfaces = new();
        private readonly List<Vector4> m_openSides = new();
        private readonly List<Vector4> m_openCorners = new();
        private readonly List<int> m_triangles = new();
        private readonly HashSet<Vector2Int> m_coordinates = new();
        private readonly List<Vector3> m_pathPoints = new();

        public void Build(IReadOnlyList<GridCell> _cells, ICollection<GridCell> _outlineOnlyCells, float _cellSize, CellHighlightStyle _style, Mesh _mesh)
        {
            m_vertices.Clear();
            m_surfaces.Clear();
            m_openSides.Clear();
            m_openCorners.Clear();
            m_triangles.Clear();

            if (_style.Mode == CellHighlightMode.Path)
                AppendPath(_cells, _cellSize, _style);
            else
                AppendZone(_cells, _outlineOnlyCells, _cellSize, _style);

            _mesh.Clear();
            _mesh.SetVertices(m_vertices);
            _mesh.SetUVs(0, m_surfaces);
            _mesh.SetUVs(1, m_openSides);
            _mesh.SetUVs(2, m_openCorners);
            _mesh.SetTriangles(m_triangles, 0);
            _mesh.RecalculateBounds();
        }

        private void AppendZone(IReadOnlyList<GridCell> _cells, ICollection<GridCell> _outlineOnlyCells, float _cellSize, CellHighlightStyle _style)
        {
            m_coordinates.Clear();

            foreach (GridCell _cell in _cells)
                m_coordinates.Add(_cell.Coordinate);

            foreach (GridCell _cell in _cells)
                AppendCell(_cell.Coordinate, _outlineOnlyCells.Contains(_cell) ? 0f : 1f, _cellSize);

            if (_style.WallHeight <= 0f)
                return;

            foreach (GridCell _cell in _cells)
            {
                foreach (Vector2Int _side in s_sides)
                {
                    if (!m_coordinates.Contains(_cell.Coordinate + _side))
                        AppendWall(_cell.Coordinate, _side, _cellSize, _style);
                }
            }
        }

        private void AppendCell(Vector2Int _coordinate, float _fill, float _cellSize)
        {
            Vector3 _center = CoordinateToLocalPosition(_coordinate, _cellSize);
            float _half = _cellSize * 0.5f;

            Vector4 _openSides = new Vector4(
                GetOpenness(_coordinate, 1, 0),
                GetOpenness(_coordinate, 0, 1),
                GetOpenness(_coordinate, -1, 0),
                GetOpenness(_coordinate, 0, -1));

            Vector4 _openCorners = new Vector4(
                GetOpenness(_coordinate, 1, 1),
                GetOpenness(_coordinate, -1, 1),
                GetOpenness(_coordinate, -1, -1),
                GetOpenness(_coordinate, 1, -1));

            AppendVertex(_center + new Vector3(-_half, 0f, -_half), new Vector4(0f, 0f, ZoneSurface, _fill), _openSides, _openCorners);
            AppendVertex(_center + new Vector3(_half, 0f, -_half), new Vector4(1f, 0f, ZoneSurface, _fill), _openSides, _openCorners);
            AppendVertex(_center + new Vector3(_half, 0f, _half), new Vector4(1f, 1f, ZoneSurface, _fill), _openSides, _openCorners);
            AppendVertex(_center + new Vector3(-_half, 0f, _half), new Vector4(0f, 1f, ZoneSurface, _fill), _openSides, _openCorners);
            AppendLastFourVerticesAsQuad();
        }

        private void AppendWall(Vector2Int _coordinate, Vector2Int _side, float _cellSize, CellHighlightStyle _style)
        {
            Vector2Int _along = new Vector2Int(Mathf.Abs(_side.y), Mathf.Abs(_side.x));
            Vector3 _outward = new Vector3(_side.x, 0f, _side.y);
            Vector3 _direction = new Vector3(_along.x, 0f, _along.y);
            float _inset = (_style.Inset + _style.EdgeWidth * 0.5f) * _cellSize;
            float _half = _cellSize * 0.5f;

            Vector3 _base = CoordinateToLocalPosition(_coordinate, _cellSize) + _outward * (_half - _inset);
            Vector3 _start = _base - _direction * (_half + GetWallExtension(_coordinate, _side, -_along, _inset));
            Vector3 _end = _base + _direction * (_half + GetWallExtension(_coordinate, _side, _along, _inset));
            Vector3 _height = Vector3.up * _style.WallHeight;

            AppendVertex(_start, new Vector4(_start.x + _start.z, 0f, WallSurface, 0f), Vector4.zero, Vector4.zero);
            AppendVertex(_end, new Vector4(_end.x + _end.z, 0f, WallSurface, 0f), Vector4.zero, Vector4.zero);
            AppendVertex(_end + _height, new Vector4(_end.x + _end.z, 1f, WallSurface, 0f), Vector4.zero, Vector4.zero);
            AppendVertex(_start + _height, new Vector4(_start.x + _start.z, 1f, WallSurface, 0f), Vector4.zero, Vector4.zero);
            AppendLastFourVerticesAsQuad();
        }

        private float GetWallExtension(Vector2Int _coordinate, Vector2Int _side, Vector2Int _along, float _inset)
        {
            if (!m_coordinates.Contains(_coordinate + _along))
                return -_inset;

            return m_coordinates.Contains(_coordinate + _along + _side) ? _inset : 0f;
        }

        private void AppendPath(IReadOnlyList<GridCell> _cells, float _cellSize, CellHighlightStyle _style)
        {
            if (_cells.Count < 2)
                return;

            CollectPathPoints(_cells, _cellSize);

            float _length = 0f;

            for (int _i = 1; _i < m_pathPoints.Count; _i++)
                _length += Vector3.Distance(m_pathPoints[_i - 1], m_pathPoints[_i]);

            float _halfWidth = Mathf.Max(_style.PathWidth, _style.ArrowWidth) + _style.InkWidth;
            float _remaining = _length;

            for (int _i = 0; _i < m_pathPoints.Count; _i++)
            {
                if (_i > 0)
                    _remaining -= Vector3.Distance(m_pathPoints[_i - 1], m_pathPoints[_i]);

                Vector3 _forward = (m_pathPoints[Mathf.Min(_i + 1, m_pathPoints.Count - 1)] - m_pathPoints[Mathf.Max(_i - 1, 0)]).normalized;
                Vector3 _right = new Vector3(_forward.z, 0f, -_forward.x);

                AppendVertex(m_pathPoints[_i] - _right * _halfWidth, new Vector4(-_halfWidth, _remaining, PathSurface, _length), Vector4.zero, Vector4.zero);
                AppendVertex(m_pathPoints[_i] + _right * _halfWidth, new Vector4(_halfWidth, _remaining, PathSurface, _length), Vector4.zero, Vector4.zero);

                if (_i == 0)
                    continue;

                int _next = m_vertices.Count - 2;
                AppendTriangle(_next - 2, _next, _next + 1);
                AppendTriangle(_next - 2, _next + 1, _next - 1);
            }
        }

        private void CollectPathPoints(IReadOnlyList<GridCell> _cells, float _cellSize)
        {
            m_pathPoints.Clear();

            Vector3 _first = CoordinateToLocalPosition(_cells[0].Coordinate, _cellSize);
            Vector3 _second = CoordinateToLocalPosition(_cells[1].Coordinate, _cellSize);
            Vector3 _last = CoordinateToLocalPosition(_cells[^1].Coordinate, _cellSize);
            Vector3 _beforeLast = CoordinateToLocalPosition(_cells[^2].Coordinate, _cellSize);

            m_pathPoints.Add(Vector3.Lerp(_first, _second, PathStartRatio));

            for (int _i = 1; _i < _cells.Count - 1; _i++)
            {
                Vector3 _corner = CoordinateToLocalPosition(_cells[_i].Coordinate, _cellSize);
                Vector3 _entry = Vector3.Lerp(_corner, CoordinateToLocalPosition(_cells[_i - 1].Coordinate, _cellSize), PathTurnRatio);
                Vector3 _exit = Vector3.Lerp(_corner, CoordinateToLocalPosition(_cells[_i + 1].Coordinate, _cellSize), PathTurnRatio);

                for (int _step = 0; _step <= PathTurnSteps; _step++)
                {
                    float _progress = (float)_step / PathTurnSteps;
                    m_pathPoints.Add(Vector3.Lerp(Vector3.Lerp(_entry, _corner, _progress), Vector3.Lerp(_corner, _exit, _progress), _progress));
                }
            }

            m_pathPoints.Add(_last + (_last - _beforeLast) * PathTipRatio);
        }

        private float GetOpenness(Vector2Int _coordinate, int _x, int _y)
        {
            return m_coordinates.Contains(_coordinate + new Vector2Int(_x, _y)) ? 0f : 1f;
        }

        private void AppendVertex(Vector3 _position, Vector4 _surface, Vector4 _openSides, Vector4 _openCorners)
        {
            m_vertices.Add(_position);
            m_surfaces.Add(_surface);
            m_openSides.Add(_openSides);
            m_openCorners.Add(_openCorners);
        }

        private void AppendLastFourVerticesAsQuad()
        {
            int _first = m_vertices.Count - 4;
            AppendTriangle(_first, _first + 3, _first + 2);
            AppendTriangle(_first, _first + 2, _first + 1);
        }

        private void AppendTriangle(int _a, int _b, int _c)
        {
            m_triangles.Add(_a);
            m_triangles.Add(_b);
            m_triangles.Add(_c);
        }

        private static Vector3 CoordinateToLocalPosition(Vector2Int _coordinate, float _cellSize)
        {
            return new Vector3(_coordinate.x * _cellSize, 0f, _coordinate.y * _cellSize);
        }
    }
}
