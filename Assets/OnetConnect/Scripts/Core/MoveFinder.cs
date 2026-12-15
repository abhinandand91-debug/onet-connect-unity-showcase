using System.Collections.Generic;

namespace Onet.Core
{
    public struct Move
    {
        public Cell First;
        public Cell Second;
        public Move(Cell first, Cell second)
        {
            First = first;
            Second = second;
        }
        public override string ToString() => $"{First}<->{Second}";
    }

    /// <summary>
    /// Enumerates legal matches. Used by Hint booster, deadlock detection
    /// (auto-shuffle), the solver and the editor difficulty analyzer.
    /// </summary>
    public sealed class MoveFinder
    {
        readonly PathFinder _path = new PathFinder();
        readonly Dictionary<int, List<Cell>> _byType = new Dictionary<int, List<Cell>>();
        readonly Stack<List<Cell>> _pool = new Stack<List<Cell>>();

        public int MaxTurns { get; set; } = 2;
        public PathFinder PathFinder => _path;

        void Group(BoardModel board)
        {
            foreach (var typeList in _byType.Values)
            {
                typeList.Clear();
                _pool.Push(typeList);
            }
            _byType.Clear();
            foreach (var cell in board.AllTiles())
            {
                int tileType = board.Get(cell);
                if (!_byType.TryGetValue(tileType, out var list))
                {
                    list = _pool.Count > 0 ? _pool.Pop() : new List<Cell>(8);
                    _byType[tileType] = list;
                }
                list.Add(cell);
            }
        }

        /// <summary>Returns the first legal move found, or null if the board is deadlocked.</summary>
        public Move? FindAny(BoardModel board)
        {
            Group(board);
            foreach (var list in _byType.Values)
            {
                for (int listIndex = 0; listIndex < list.Count; listIndex++)
                {
                    for (int pairIndex = listIndex + 1; pairIndex < list.Count; pairIndex++)
                    {
                        if (_path.CanConnect(board, list[listIndex], list[pairIndex], MaxTurns))
                        {
                            return new Move(list[listIndex], list[pairIndex]);
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>All legal moves (used by solver and difficulty metrics).</summary>
        public List<Move> FindAll(BoardModel board, List<Move> result = null)
        {
            if (result == null)
            {
                result = new List<Move>();
            }

            result.Clear();
            Group(board);
            foreach (var list in _byType.Values)
            {
                for (int listIndex = 0; listIndex < list.Count; listIndex++)
                {
                    for (int pairIndex = listIndex + 1; pairIndex < list.Count; pairIndex++)
                    {
                        if (_path.CanConnect(board, list[listIndex], list[pairIndex], MaxTurns))
                        {
                            result.Add(new Move(list[listIndex], list[pairIndex]));
                        }
                    }
                }
            }

            return result;
        }

        public bool HasAnyMove(BoardModel board) => FindAny(board).HasValue;
    }
}
