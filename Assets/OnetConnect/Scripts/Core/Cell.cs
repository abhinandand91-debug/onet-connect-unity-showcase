using System;

namespace Onet.Core
{
    /// <summary>
    /// Integer grid coordinate. X = column (left→right), Y = row (top→bottom).
    /// Pure C# so the whole Core assembly can be unit-tested outside Unity.
    /// Playable cells are 0..W-1 / 0..H-1; the ring at -1 and W / H is the
    /// always-empty "outside lane" that connection paths may travel through.
    /// </summary>
    [Serializable]
    public struct Cell : IEquatable<Cell>
    {
        public int Column;
        public int Row;

        public Cell(int column, int row)
        {
            Column = column;
            Row = row;
        }

        public static readonly Cell Up    = new Cell(0, -1);
        public static readonly Cell Down  = new Cell(0, 1);
        public static readonly Cell Left  = new Cell(-1, 0);
        public static readonly Cell Right = new Cell(1, 0);
        public static readonly Cell[] Directions = { Up, Right, Down, Left };

        public static Cell operator +(Cell firstCell, Cell secondCell) => new Cell(firstCell.Column + secondCell.Column, firstCell.Row + secondCell.Row);
        public static Cell operator -(Cell firstCell, Cell secondCell) => new Cell(firstCell.Column - secondCell.Column, firstCell.Row - secondCell.Row);
        public static bool operator ==(Cell firstCell, Cell secondCell) => firstCell.Column == secondCell.Column && firstCell.Row == secondCell.Row;
        public static bool operator !=(Cell firstCell, Cell secondCell) => !(firstCell == secondCell);

        public bool Equals(Cell other) => this == other;
        public override bool Equals(object obj) => obj is Cell cell && cell == this;
        public override int GetHashCode() => (Column * 73856093) ^ (Row * 19349663);
        public override string ToString() => $"({Column},{Row})";
    }
}
