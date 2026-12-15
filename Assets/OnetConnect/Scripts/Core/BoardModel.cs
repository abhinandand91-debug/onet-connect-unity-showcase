using System;
using System.Collections.Generic;

namespace Onet.Core
{
    /// <summary>
    /// Pure data model of an Onet board.
    /// Internally stored with a 1-cell padding ring so that paths can route
    /// around the outside of the board (classic Onet rule).
    ///
    /// Cell values:
    ///   Empty   (0)  – walkable, no tile
    ///   Blocked (-1) – wall / stone obstacle: never walkable, never holds a tile
    ///   1..N         – tile type id
    ///
    /// Slots: cells that are part of the level shape. Gravity only moves tiles
    /// between slots. Non-slot cells are permanent holes (walkable, empty).
    /// </summary>
    public sealed class BoardModel
    {
        public const int Empty = 0;
        public const int Blocked = -1;

        public int Width { get; }
        public int Height { get; }

        readonly int[] _cells;   // (W+2)*(H+2)
        readonly bool[] _slots;  // (W+2)*(H+2)
        int _tileCount;

        public int TileCount => _tileCount;
        public bool IsCleared => _tileCount == 0;

        /// <summary>Raised whenever a tile value changes (index-safe, playable coords).</summary>
        public event Action<Cell, int> CellChanged;

        public BoardModel(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException("Board size must be positive");
            }

            Width = width;
            Height = height;
            _cells = new int[(width + 2) * (height + 2)];
            _slots = new bool[(width + 2) * (height + 2)];
        }

        int Index(int column, int row) => (row + 1) * (Width + 2) + (column + 1);

        /// <summary>True for playable cells plus the outer lane ring.</summary>
        public bool InPaddedBounds(int column, int row) => column >= -1 && row >= -1 && column <= Width && row <= Height;
        public bool InBounds(int column, int row) => column >= 0 && row >= 0 && column < Width && row < Height;
        public bool InBounds(Cell cell) => InBounds(cell.Column, cell.Row);

        public int Get(int column, int row) => InPaddedBounds(column, row) ? _cells[Index(column, row)] : Blocked;
        public int Get(Cell cell) => Get(cell.Column, cell.Row);

        public bool IsSlot(int column, int row) => InBounds(column, row) && _slots[Index(column, row)];
        public bool IsSlot(Cell cell) => IsSlot(cell.Column, cell.Row);

        public bool IsTile(Cell cell) => Get(cell) > 0;
        public bool IsWalkable(int column, int row) => InPaddedBounds(column, row) && _cells[Index(column, row)] == Empty;

        public void SetSlot(int column, int row, bool isSlot)
        {
            if (!InBounds(column, row))
            {
                throw new ArgumentOutOfRangeException();
            }

            _slots[Index(column, row)] = isSlot;
        }

        public void Set(Cell cell, int value) => Set(cell.Column, cell.Row, value);

        public void Set(int column, int row, int value)
        {
            if (!InBounds(column, row))
            {
                throw new ArgumentOutOfRangeException($"({column},{row}) outside playable area");
            }

            int index = Index(column, row);
            int old = _cells[index];
            if (old == value)
            {
                return;
            }

            if (old > 0)
            {
                _tileCount--;
            }

            if (value > 0)
            {
                _tileCount++;
            }

            _cells[index] = value;
            CellChanged?.Invoke(new Cell(column, row), value);
        }

        /// <summary>Removes a matched pair. Returns false if they aren't the same tile type.</summary>
        public bool RemovePair(Cell firstCell, Cell secondCell)
        {
            int ta = Get(firstCell);
            if (ta <= 0 || ta != Get(secondCell) || firstCell == secondCell)
            {
                return false;
            }

            Set(firstCell, Empty);
            Set(secondCell, Empty);
            return true;
        }

        public IEnumerable<Cell> AllTiles()
        {
            for (int row = 0; row < Height; row++)
            {
                for (int column = 0; column < Width; column++)
                {
                    if (_cells[Index(column, row)] > 0)
                    {
                        yield return new Cell(column, row);
                    }
                }
            }
        }

        public IEnumerable<Cell> AllSlots()
        {
            for (int row = 0; row < Height; row++)
            {
                for (int column = 0; column < Width; column++)
                {
                    if (_slots[Index(column, row)])
                    {
                        yield return new Cell(column, row);
                    }
                }
            }
        }

        public BoardModel Clone()
        {
            var boardModel = new BoardModel(Width, Height);
            Array.Copy(_cells, boardModel._cells, _cells.Length);
            Array.Copy(_slots, boardModel._slots, _slots.Length);
            boardModel._tileCount = _tileCount;
            return boardModel;
        }

        /// <summary>Fast state hash for solver memoisation.</summary>
        public ulong StateHash()
        {
            ulong height = 14695981039346656037UL;
            for (int cellIndex = 0; cellIndex < _cells.Length; cellIndex++)
            {
                height ^= (ulong)(_cells[cellIndex] + 2);
                height *= 1099511628211UL;
            }
            return height;
        }

        public override string ToString()
        {
            var sb = new System.Text.StringBuilder();
            for (int row = 0; row < Height; row++)
            {
                for (int column = 0; column < Width; column++)
                {
                    int tile = Get(column, row);
                    sb.Append(tile == Blocked ? " ##" : tile == Empty ? (IsSlot(column, row) ? "  ." : "   ") : tile.ToString().PadLeft(3));
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }
}
