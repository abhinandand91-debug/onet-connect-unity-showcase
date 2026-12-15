using System.Collections.Generic;

namespace Onet.Core
{
    /// <summary>
    /// Onet connection rule: two identical tiles connect if a path of at most
    /// (maxTurns + 1) straight segments joins them through empty cells.
    ///   maxTurns = 0 → straight line
    ///   maxTurns = 1 → L-shape
    ///   maxTurns = 2 → Z / U / C shapes (the classic rule: "max 3 lines")
    /// The outer lane ring (x = -1 / W, y = -1 / H) is always walkable.
    ///
    /// Algorithm: layered ray casting ("BFS by number of segments").
    ///   Layer 0: cast rays from A in 4 directions; every empty cell hit is
    ///            reachable with 1 segment.
    ///   Layer k: from every cell first reached in layer k-1, cast rays again;
    ///            newly reached cells need k+1 segments.
    /// Rays pass through already-visited cells (so straight continuation is
    /// never lost) but only unvisited cells are recorded. This gives the
    /// minimum-turn path in O(maxTurns · cells · (W+H)) with zero allocations
    /// after warm-up — fast enough to test every pair on a 12x20 board per frame.
    /// </summary>
    public sealed class PathFinder
    {
        int _w, _h;             // padded size
        int[] _parent;          // parent index (ray origin) per padded cell, -1 = unvisited
        int[] _stamp;           // visit stamp to avoid clearing arrays each query
        int _currentStamp;
        readonly List<int> _frontier = new List<int>(256);
        readonly List<int> _next = new List<int>(256);

        void Ensure(BoardModel board)
        {
            int width = board.Width + 2, height = board.Height + 2;
            if (_parent == null || width != _w || height != _h)
            {
                _w = width;
                _h = height;
                _parent = new int[width * height];
                _stamp = new int[width * height];
                _currentStamp = 0;
            }
            _currentStamp++;
            if (_currentStamp == int.MaxValue)
            {
                System.Array.Clear(_stamp, 0, _stamp.Length);
                _currentStamp = 1;
            }
        }

        int Idx(int column, int row) => (row + 1) * _w + (column + 1);
        Cell FromIdx(int index) => new Cell(index % _w - 1, index / _w - 1);

        /// <summary>Quick check without building the path.</summary>
        public bool CanConnect(BoardModel board, Cell firstCell, Cell secondCell, int maxTurns = 2)
            => FindPath(board, firstCell, secondCell, null, maxTurns);

        /// <summary>
        /// Finds a connecting path. If <paramref name="corners"/> is non-null it is
        /// filled with [A, corner1, (corner2), B] — ready for a LineRenderer.
        /// Tiles must be the same non-empty type and distinct cells.
        /// </summary>
        public bool FindPath(BoardModel board, Cell firstCell, Cell secondCell, List<Cell> corners, int maxTurns = 2)
        {
            corners?.Clear();
            if (firstCell == secondCell)
            {
                return false;
            }

            int type = board.Get(firstCell);
            if (type <= 0 || type != board.Get(secondCell))
            {
                return false;
            }

            Ensure(board);
            int start = Idx(firstCell.Column, firstCell.Row), goal = Idx(secondCell.Column, secondCell.Row);
            Visit(start, -1);
            _frontier.Clear();
            _frontier.Add(start);

            for (int layer = 0; layer <= maxTurns && _frontier.Count > 0; layer++)
            {
                _next.Clear();
                foreach (int origin in _frontier)
                {
                    Cell cell = FromIdx(origin);
                    for (int index = 0; index < 4; index++)
                    {
                        Cell dir = Cell.Directions[index];
                        int column = cell.Column + dir.Column, row = cell.Row + dir.Row;
                        while (board.InPaddedBounds(column, row))
                        {
                            int cellIndex = Idx(column, row);
                            if (cellIndex == goal)
                            {
                                if (!Visited(cellIndex))
                                {
                                    Visit(cellIndex, origin);
                                }

                                if (corners != null)
                                {
                                    Build(goal, corners);
                                }

                                return true;
                            }
                            if (!board.IsWalkable(column, row))
                            {
                                break;
                            }

                            if (!Visited(cellIndex))
                            {
                                Visit(cellIndex, origin);
                                _next.Add(cellIndex);
                            }
                            column += dir.Column;
                            row += dir.Row;
                        }
                    }
                }
                _frontier.Clear();
                _frontier.AddRange(_next);
            }
            return false;
        }

        bool Visited(int index) => _stamp[index] == _currentStamp;
        void Visit(int index, int parent)
        {
            _stamp[index] = _currentStamp;
            _parent[index] = parent;
        }

        void Build(int goal, List<Cell> corners)
        {
            for (int index = goal; index != -1; index = _parent[index])
            {
                corners.Add(FromIdx(index));
            }

            corners.Reverse();
        }
    }
}
