using System;
using System.Collections.Generic;

namespace Onet.Core
{
    public sealed class GenerationResult
    {
        public BoardModel Board;
        public int SeedUsed;
        public int Attempts;
        public bool Verified;       // proven clearable without shuffles
        public string Error;
    }

    /// <summary>
    /// Deals tiles into a level shape.
    ///
    /// Strategy – Deal &amp; verify:
    ///   1. Build the shape (slots / stones / pinned tiles).
    ///   2. Build a balanced pair pool (pairs spread evenly over TileTypes).
    ///   3. Random deal with a seeded RNG.
    ///   4. The DFS Solver proves the deal is clearable WITHOUT shuffles
    ///      (respecting the level's gravity); otherwise retry with next seed.
    ///   Random Onet deals are solvable the vast majority of the time, so this
    ///   usually succeeds on attempt 1 (measured: &lt;20 ms for 8x12 boards).
    ///
    /// Same spec + same seed → same board, so levels are deterministic and
    /// reproducible for QA without storing the full board.
    /// </summary>
    public static class BoardGenerator
    {
        public static GenerationResult Generate(LevelSpec spec, int maxAttempts = 40, int solverBudget = 30000)
        {
            var res = new GenerationResult();
            string err = spec.Validate();
            if (err != null)
            {
                res.Error = err;
                return res;
            }

            var finder = new MoveFinder { MaxTurns = spec.MaxTurns };
            var solver = new Solver();

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                int seed = spec.Seed + attempt * 7919;
                var rng = new Random(seed);
                BoardModel board = CreateShape(spec);
                List<int> pool = BuildTilePool(spec, board, rng, out string poolErr);
                if (poolErr != null)
                {
                    res.Error = poolErr;
                    return res;
                }

                RandomDeal(board, pool, rng);
                bool ok = finder.HasAnyMove(board);
                res.Verified = false;
                if (ok && spec.RequireSolvable)
                {
                    var solveResult = solver.Solve(board, spec.Gravity, spec.MaxTurns, solverBudget);
                    ok = solveResult.Solved;
                    res.Verified = solveResult.Solved;
                }

                res.Attempts = attempt + 1;
                if (ok || !spec.RequireSolvable)
                {
                    res.Board = board;
                    res.SeedUsed = seed;
                    return res;
                }
            }
            res.Error = $"No solvable deal in {maxAttempts} attempts – reduce size, add types, or change gravity.";
            return res;
        }

        static BoardModel CreateShape(LevelSpec spec)
        {
            var boardModel = new BoardModel(spec.Width, spec.Height);
            for (int row = 0; row < spec.Height; row++)
            {
                for (int column = 0; column < spec.Width; column++)
                {
                    var layoutCell = spec.At(column, row);
                    if (layoutCell == LayoutCell.Blocked)
                    {
                        boardModel.Set(column, row, BoardModel.Blocked);
                    }

                    boardModel.SetSlot(column, row, layoutCell == LayoutCell.Slot);
                    int fixedType = spec.FixedAt(column, row);
                    if (layoutCell == LayoutCell.Slot && fixedType > 0)
                    {
                        boardModel.Set(column, row, fixedType);
                    }
                }
            }

            return boardModel;
        }

        /// <summary>Builds the list of tile types for the empty slots (pairs), balancing pinned tiles.</summary>
        static List<int> BuildTilePool(LevelSpec spec, BoardModel board, Random rng, out string error)
        {
            error = null;
            var pool = new List<int>();
            var fixedCount = new Dictionary<int, int>();
            int freeSlots = 0;
            foreach (var cell in board.AllSlots())
            {
                int tileType = board.Get(cell);
                if (tileType > 0)
                {
                    fixedCount[tileType] = fixedCount.TryGetValue(tileType, out int existingCount) ? existingCount + 1 : 1;
                }
                else
                {
                    freeSlots++;
                }
            }
            // Partner for odd pinned counts
            foreach (var kv in fixedCount)
            {
                if (kv.Value % 2 == 1)
                {
                    pool.Add(kv.Key);
                }
            }

            if (pool.Count > freeSlots || (freeSlots - pool.Count) % 2 != 0)
            {
                error = "Pinned tiles cannot be paired with remaining free slots";
                return null;
            }

            int pairs = (freeSlots - pool.Count) / 2;
            // Distribute pairs across types as evenly as possible, random type order
            var types = new List<int>();
            for (int index = 1; index <= spec.TileTypes; index++)
            {
                types.Add(index);
            }

            ShuffleList(types, rng);
            for (int pairIndex = 0; pairIndex < pairs; pairIndex++)
            {
                int pairType = types[pairIndex % types.Count];
                pool.Add(pairType);
                pool.Add(pairType);
            }
            return pool;
        }

        static void RandomDeal(BoardModel board, List<int> pool, Random rng)
        {
            var free = new List<Cell>();
            foreach (var cell in board.AllSlots())
            {
                if (board.Get(cell) == BoardModel.Empty)
                {
                    free.Add(cell);
                }
            }

            ShuffleList(pool, rng);
            for (int index = 0; index < free.Count && index < pool.Count; index++)
            {
                board.Set(free[index], pool[index]);
            }
        }

        static void ShuffleList<T>(List<T> list, Random rng)
        {
            for (int index = list.Count - 1; index > 0; index--)
            {
                int swapIndex = rng.Next(index + 1);
                T tmp = list[index];
                list[index] = list[swapIndex];
                list[swapIndex] = tmp;
            }
        }
    }
}
