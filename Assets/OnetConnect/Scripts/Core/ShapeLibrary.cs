using System;

namespace Onet.Core
{
    public enum ShapePreset { Rect, Diamond, Frame, Hourglass, Cross, Ring, Checker, Pillars, RandomSymmetric }

    /// <summary>
    /// Procedural board shapes used by the Level Editor presets and the batch
    /// generator. All results are left/right mirror-symmetric (looks designed)
    /// and parity-fixed so the slot count is always even.
    /// </summary>
    public static class ShapeLibrary
    {
        public static LayoutCell[] Create(ShapePreset preset, int width, int height, Random rng = null)
        {
            rng = rng ?? new Random(1);
            var layoutCells = new LayoutCell[width * height];
            float cx = (width - 1) / 2f, cy = (height - 1) / 2f;

            for (int row = 0; row < height; row++)
            {
                for (int column = 0; column < width; column++)
                {
                    float dx = Math.Abs(column - cx) / Math.Max(1f, cx), dy = Math.Abs(row - cy) / Math.Max(1f, cy);
                    bool slot;
                    switch (preset)
                    {
                        case ShapePreset.Diamond:
                            slot = dx + dy <= 1.05f;
                            break;
                        case ShapePreset.Frame:
                            slot = column < 2 || row < 2 || column >= width - 2 || row >= height - 2;
                            break;
                        case ShapePreset.Hourglass:
                            slot = dx <= dy + 0.2f;
                            break;
                        case ShapePreset.Cross:
                            slot = dx <= 0.4f || dy <= 0.4f;
                            break;
                        case ShapePreset.Ring:
                            slot = !(dx < 0.4f && dy < 0.4f);
                            break;
                        case ShapePreset.Checker:
                            slot = !((column % 3 == 1) && (row % 3 == 1));
                            break;
                        case ShapePreset.Pillars:
                            slot = true;
                            break;
                        default:
                            slot = true;
                            break;
                    }
                    layoutCells[row * width + column] = slot ? LayoutCell.Slot : LayoutCell.Hole;
                }
            }

            if (preset == ShapePreset.Pillars)
            {
                for (int row = 1; row < height - 1; row += 3)
                {
                    for (int column = 1; column < width - 1; column += 3)
                    {
                        layoutCells[row * width + column] = LayoutCell.Blocked;
                    }
                }
            }

            if (preset == ShapePreset.RandomSymmetric)
            {
                // Carve symmetric holes (≈15%) keeping the outer ring solid
                for (int row = 1; row < height - 1; row++)
                {
                    for (int column = 1; column <= (width - 1) / 2; column++)
                    {
                        if (rng.NextDouble() < 0.15)
                        {
                            layoutCells[row * width + column] = LayoutCell.Hole;
                            layoutCells[row * width + (width - 1 - column)] = LayoutCell.Hole;
                        }
                    }
                }
            }

            FixParity(layoutCells, width, height);
            return layoutCells;
        }

        /// <summary>Scatter blocked stones symmetrically over existing slots.</summary>
        public static void AddStones(LayoutCell[] layoutCells, int width, int height, float density, Random rng)
        {
            for (int row = 0; row < height; row++)
            {
                for (int column = 0; column <= (width - 1) / 2; column++)
                {
                    int index = row * width + column, mirrorIndex = row * width + (width - 1 - column);
                    if (layoutCells[index] == LayoutCell.Slot && layoutCells[mirrorIndex] == LayoutCell.Slot && rng.NextDouble() < density)
                    {
                        layoutCells[index] = LayoutCell.Blocked;
                        layoutCells[mirrorIndex] = LayoutCell.Blocked;
                    }
                }
            }

            FixParity(layoutCells, width, height);
        }

        /// <summary>If the slot count is odd, turn the slot closest to the centre into a hole.</summary>
        public static void FixParity(LayoutCell[] layoutCells, int width, int height)
        {
            int count = 0;
            foreach (var layoutCell in layoutCells)
            {
                if (layoutCell == LayoutCell.Slot)
                {
                    count++;
                }
            }

            if (count % 2 == 0)
            {
                return;
            }

            float cx = (width - 1) / 2f, cy = (height - 1) / 2f;
            int best = -1;
            float bestD = float.MaxValue;
            for (int index = 0; index < layoutCells.Length; index++)
            {
                if (layoutCells[index] != LayoutCell.Slot)
                {
                    continue;
                }

                float distanceFromCenter = Math.Abs(index % width - cx) + Math.Abs(index / width - cy);
                if (distanceFromCenter < bestD)
                {
                    bestD = distanceFromCenter;
                    best = index;
                }
            }
            if (best >= 0)
            {
                layoutCells[best] = LayoutCell.Hole;
            }
        }
    }
}
