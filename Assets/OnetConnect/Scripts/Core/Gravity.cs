using System.Collections.Generic;

namespace Onet.Core
{
    /// <summary>
    /// Post-match board shift rules (the "Pikachu/Onet" level twists).
    /// Tiles only slide between slot cells; Blocked cells split a line into
    /// independent segments; non-slot holes are skipped.
    /// </summary>
    public enum GravityMode
    {
        None = 0,
        Down,
        Up,
        Left,
        Right,
        CollapseToCenterX,  // left half slides right, right half slides left
        CollapseToCenterY,  // top half slides down, bottom half slides up
        SplitFromCenterX,   // left half slides left, right half slides right
        SplitFromCenterY,   // top half slides up, bottom half slides down
    }

    public struct TileMove
    {
        public Cell From;
        public Cell To;
        public TileMove(Cell fromCell, Cell toCell)
        {
            From = fromCell;
            To = toCell;
        }
        public override string ToString() => $"{From}->{To}";
    }

    public static class Gravity
    {
        /// <summary>Applies gravity and returns the list of tile moves (for animation).</summary>
        public static List<TileMove> Apply(BoardModel board, GravityMode mode, List<TileMove> moves = null)
        {
            if (moves == null)
            {
                moves = new List<TileMove>();
            }

            moves.Clear();
            if (mode == GravityMode.None)
            {
                return moves;
            }

            int width = board.Width, height = board.Height;
            var line = new List<Cell>(System.Math.Max(width, height));

            switch (mode)
            {
                case GravityMode.Down:
                    for (int column = 0; column < width; column++)
                    {
                        line.Clear();
                        for (int row = height - 1; row >= 0; row--)
                        {
                            line.Add(new Cell(column, row));
                        }

                        Compact(board, line, moves);
                    }
                    break;
                case GravityMode.Up:
                    for (int column = 0; column < width; column++)
                    {
                        line.Clear();
                        for (int row = 0; row < height; row++)
                        {
                            line.Add(new Cell(column, row));
                        }

                        Compact(board, line, moves);
                    }
                    break;
                case GravityMode.Left:
                    for (int row = 0; row < height; row++)
                    {
                        line.Clear();
                        for (int column = 0; column < width; column++)
                        {
                            line.Add(new Cell(column, row));
                        }

                        Compact(board, line, moves);
                    }
                    break;
                case GravityMode.Right:
                    for (int row = 0; row < height; row++)
                    {
                        line.Clear();
                        for (int column = width - 1; column >= 0; column--)
                        {
                            line.Add(new Cell(column, row));
                        }

                        Compact(board, line, moves);
                    }
                    break;

                case GravityMode.CollapseToCenterX:
                case GravityMode.SplitFromCenterX:
                {
                    bool toCenter = mode == GravityMode.CollapseToCenterX;
                    int half = width / 2;
                    for (int row = 0; row < height; row++)
                    {
                        // left half
                        line.Clear();
                        if (toCenter)
                        {
                            for (int column = half - 1; column >= 0; column--)
                            {
                                line.Add(new Cell(column, row));
                            }
                        }
                        else
                        {
                            for (int column = 0; column < half; column++)
                            {
                                line.Add(new Cell(column, row));
                            }
                        }

                        Compact(board, line, moves);
                        // right half
                        line.Clear();
                        if (toCenter)
                        {
                            for (int column = half; column < width; column++)
                            {
                                line.Add(new Cell(column, row));
                            }
                        }
                        else
                        {
                            for (int column = width - 1; column >= half; column--)
                            {
                                line.Add(new Cell(column, row));
                            }
                        }

                        Compact(board, line, moves);
                    }
                    break;
                }
                case GravityMode.CollapseToCenterY:
                case GravityMode.SplitFromCenterY:
                {
                    bool toCenter = mode == GravityMode.CollapseToCenterY;
                    int half = height / 2;
                    for (int column = 0; column < width; column++)
                    {
                        line.Clear();
                        if (toCenter)
                        {
                            for (int row = half - 1; row >= 0; row--)
                            {
                                line.Add(new Cell(column, row));
                            }
                        }
                        else
                        {
                            for (int row = 0; row < half; row++)
                            {
                                line.Add(new Cell(column, row));
                            }
                        }

                        Compact(board, line, moves);
                        line.Clear();
                        if (toCenter)
                        {
                            for (int row = half; row < height; row++)
                            {
                                line.Add(new Cell(column, row));
                            }
                        }
                        else
                        {
                            for (int row = height - 1; row >= half; row--)
                            {
                                line.Add(new Cell(column, row));
                            }
                        }

                        Compact(board, line, moves);
                    }
                    break;
                }
            }
            return moves;
        }

        /// <summary>
        /// Compacts tiles toward line[0]. Blocked cells break the line into
        /// segments; non-slot cells are ignored entirely.
        /// </summary>
        static void Compact(BoardModel board, List<Cell> line, List<TileMove> moves)
        {
            int write = 0; // index into line of next free slot within current segment
            for (int read = 0; read < line.Count; read++)
            {
                Cell cell = line[read];
                int tileType = board.Get(cell);
                if (tileType == BoardModel.Blocked)
                {
                    write = read + 1;
                    continue;
                }
                if (!board.IsSlot(cell))
                {
                    continue;
                }

                if (tileType > 0)
                {
                    // find next slot position at/after write
                    while (write < read && !board.IsSlot(line[write]))
                    {
                        write++;
                    }

                    if (write < read)
                    {
                        Cell dst = line[write];
                        board.Set(dst, tileType);
                        board.Set(cell, BoardModel.Empty);
                        moves.Add(new TileMove(cell, dst));
                    }
                    write = (write < read ? write : read) + 1;
                }
            }
        }
    }
}
