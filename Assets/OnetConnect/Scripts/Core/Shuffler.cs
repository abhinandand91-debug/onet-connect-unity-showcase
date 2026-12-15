using System;
using System.Collections.Generic;

namespace Onet.Core
{
    /// <summary>
    /// Re-deals the remaining tiles into the cells they currently occupy.
    /// Guarantees at least one legal move afterwards (when possible).
    /// Used by the Shuffle booster and by automatic deadlock recovery.
    /// </summary>
    public static class Shuffler
    {
        public static bool Shuffle(BoardModel board, Random rng, MoveFinder finder, int maxAttempts = 50)
        {
            var cells = new List<Cell>(board.AllTiles());
            if (cells.Count < 2)
            {
                return false;
            }

            var values = new int[cells.Count];
            for (int cellIndex = 0; cellIndex < cells.Count; cellIndex++)
            {
                values[cellIndex] = board.Get(cells[cellIndex]);
            }

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                for (int index = values.Length - 1; index > 0; index--)
                {
                    int swapIndex = rng.Next(index + 1);
                    int tmp = values[index];
                    values[index] = values[swapIndex];
                    values[swapIndex] = tmp;
                }
                for (int cellIndex = 0; cellIndex < cells.Count; cellIndex++)
                {
                    board.Set(cells[cellIndex], values[cellIndex]);
                }

                if (finder.HasAnyMove(board))
                {
                    return true;
                }
            }

            // Fallback: force a guaranteed move by placing a pair on two cells
            // that are mutually reachable (e.g. both touching the outer lane).
            return ForcePair(board, cells, finder);
        }

        static bool ForcePair(BoardModel board, List<Cell> cells, MoveFinder finder)
        {
            // Pick any pair of tile cells which would connect if they held the same type.
            for (int cellIndex = 0; cellIndex < cells.Count; cellIndex++)
            {
                for (int pairIndex = cellIndex + 1; pairIndex < cells.Count; pairIndex++)
                {
                    int vi = board.Get(cells[cellIndex]), vj = board.Get(cells[pairIndex]);
                    // find a cell k (≠ i,j) holding vi to swap with cell j
                    for (int candidateIndex = 0; candidateIndex < cells.Count; candidateIndex++)
                    {
                        if (candidateIndex == cellIndex || candidateIndex == pairIndex || board.Get(cells[candidateIndex]) != vi)
                        {
                            continue;
                        }

                        board.Set(cells[pairIndex], vi);
                        board.Set(cells[candidateIndex], vj);
                        if (finder.PathFinder.CanConnect(board, cells[cellIndex], cells[pairIndex], finder.MaxTurns))
                        {
                            return true;
                        }

                        board.Set(cells[pairIndex], vj);
                        board.Set(cells[candidateIndex], vi);
                        break;
                    }
                }
            }

            return false;
        }
    }
}
