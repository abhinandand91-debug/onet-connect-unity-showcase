using System;
using Onet.Core;
using UnityEngine;

namespace Onet.Data
{
    /// <summary>Metrics written by the editor validator (read-only at runtime).</summary>
    [Serializable]
    public struct LevelMetrics
    {
        public bool verified;
        public int initialMoves;
        public float averageBranching;
        public int forcedSteps;
        public int solverNodes;
        public float difficultyScore;   // 0 (trivial) .. 10 (brutal)
        public string validatedAt;
    }

    /// <summary>
    /// Authoring asset for a single level. Painted with the Level Editor window.
    /// Holds the shape, rules and (optionally) a baked deal so runtime loading
    /// is instant and every player sees the same board.
    /// </summary>
    [CreateAssetMenu(menuName = "Onet/Level", fileName = "Level_000")]
    public class LevelData : ScriptableObject
    {
        [Header("Identity")]
        public int levelNumber = 1;
        public TileTheme theme;

        [Header("Shape")]
        [Min(2)] public int width = 8;
        [Min(2)] public int height = 10;
        public LayoutCell[] layout = Array.Empty<LayoutCell>();
        [Tooltip("Row-major. 0 = random, >0 = pinned tile type")]
        public int[] fixedTypes = Array.Empty<int>();

        [Header("Rules")]
        [Min(1)] public int tileTypes = 12;
        public GravityMode gravity = GravityMode.None;
        [Range(0, 3)] public int maxTurns = 2;
        public bool requireSolvable = true;

        [Header("Timing & stars")]
        [Min(10)] public float timeLimit = 120f;
        [Range(0, 1)] public float twoStarFraction = 0.25f;
        [Range(0, 1)] public float threeStarFraction = 0.5f;

        [Header("Deal")]
        public int seed = 1;
        [Tooltip("Row-major tile types baked by the editor. Empty = generate at runtime.")]
        public int[] bakedTiles = Array.Empty<int>();
        [Tooltip("Retries deal a fresh random board instead of the baked one.")]
        public bool freshDealOnRetry = false;

        [Header("Rewards")]
        public int coinReward = 20;

        [Header("Validation (auto)")]
        public LevelMetrics metrics;

        public bool HasBakedDeal => bakedTiles != null && bakedTiles.Length == width * height;
        public int SlotCount
        {
            get
            {
                int count = 0;
                foreach (var layoutCell in layout)
                {
                    if (layoutCell == LayoutCell.Slot)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        //--------- Unity Methods ------
        void OnValidate()
        {
            if (threeStarFraction < twoStarFraction)
            {
                threeStarFraction = twoStarFraction;
            }

            if (theme != null && theme.IconCount > 0 && tileTypes > theme.IconCount)
            {
                Debug.LogWarning($"{name}: tileTypes ({tileTypes}) exceeds theme icons ({theme.IconCount})", this);
            }
        }

        //--------- Unity Methods ------
        public LevelSpec ToSpec(int? seedOverride = null) => new LevelSpec
        {
            Width = width,
            Height = height,
            Layout = (LayoutCell[])layout.Clone(),
            FixedTypes = fixedTypes != null && fixedTypes.Length == layout.Length ? (int[])fixedTypes.Clone() : null,
            TileTypes = tileTypes,
            Gravity = gravity,
            MaxTurns = maxTurns,
            Seed = seedOverride ?? seed,
            RequireSolvable = requireSolvable,
        };

        /// <summary>Creates the runtime board: baked deal if present, else generated.</summary>
        public BoardModel CreateBoard(bool forceFresh, out string error)
        {
            error = null;
            if (!forceFresh && HasBakedDeal)
            {
                var boardModel = new BoardModel(width, height);
                for (int row = 0; row < height; row++)
                {
                    for (int column = 0; column < width; column++)
                    {
                        int index = row * width + column;
                        if (layout[index] == LayoutCell.Blocked)
                        {
                            boardModel.Set(column, row, BoardModel.Blocked);
                        }

                        boardModel.SetSlot(column, row, layout[index] == LayoutCell.Slot);
                        if (layout[index] == LayoutCell.Slot)
                        {
                            boardModel.Set(column, row, bakedTiles[index]);
                        }
                    }
                }

                return boardModel;
            }
            var spec = ToSpec(forceFresh ? UnityEngine.Random.Range(1, int.MaxValue / 2) : seed);
            var res = BoardGenerator.Generate(spec);
            error = res.Error;
            return res.Board;
        }

        public void EnsureArrays()
        {
            int count = width * height;
            if (layout == null || layout.Length != count)
            {
                Resize(width, height);
            }

            if (fixedTypes == null || fixedTypes.Length != count)
            {
                fixedTypes = new int[count];
            }
        }

        /// <summary>Resizes the grid keeping the top-left content.</summary>
        public void Resize(int newW, int newH)
        {
            var newLayout = new LayoutCell[newW * newH];
            var newFixed = new int[newW * newH];
            for (int row = 0; row < newH; row++)
            {
                for (int column = 0; column < newW; column++)
                {
                    int ni = row * newW + column;
                    bool had = layout != null && column < width && row < height && row * width + column < layout.Length;
                    newLayout[ni] = had ? layout[row * width + column] : LayoutCell.Slot;
                    newFixed[ni] = had && fixedTypes != null && row * width + column < fixedTypes.Length ? fixedTypes[row * width + column] : 0;
                }
            }

            width = newW;
            height = newH;
            layout = newLayout;
            fixedTypes = newFixed;
            bakedTiles = Array.Empty<int>();
        }
    }
}
