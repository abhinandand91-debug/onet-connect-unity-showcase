using System.Collections.Generic;
using NUnit.Framework;
using Onet.Core;

namespace Onet.Tests
{
    /// <summary>Unity Test Runner (EditMode) versions of the core rule checks.</summary>
    public class CoreRulesTests
    {
        static BoardModel FromRows(params string[] rows)
        {
            var boardModel = new BoardModel(rows[0].Length, rows.Length);
            for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
            {
                for (int columnIndex = 0; columnIndex < rows[rowIndex].Length; columnIndex++)
                {
                    char ch = rows[rowIndex][columnIndex];
                    if (ch == '#')
                    {
                        boardModel.Set(columnIndex, rowIndex, BoardModel.Blocked);
                        continue;
                    }
                    if (ch == ' ')
                    {
                        continue;
                    }

                    boardModel.SetSlot(columnIndex, rowIndex, true);
                    if (ch != '.')
                    {
                        boardModel.Set(columnIndex, rowIndex, ch - 'A' + 1);
                    }
                }
            }

            return boardModel;
        }

        readonly PathFinder _pf = new PathFinder();

        [Test]
        public void Straight_Line_Connects()
        {
            var boardModel = FromRows("A..A", "BBBB");
            var path = new List<Cell>();
            Assert.IsTrue(_pf.FindPath(boardModel, new Cell(0, 0), new Cell(3, 0), path, 0));
            Assert.AreEqual(2, path.Count);
        }

        [Test]
        public void L_Shape_Needs_One_Turn()
        {
            var boardModel = FromRows("A.", "BA");
            Assert.IsFalse(_pf.CanConnect(boardModel, new Cell(0, 0), new Cell(1, 1), 0));
            Assert.IsTrue(_pf.CanConnect(boardModel, new Cell(0, 0), new Cell(1, 1), 1));
        }

        [Test]
        public void Z_Shape_Needs_Two_Turns()
        {
            var boardModel = FromRows("A#C", "...", "C#A");
            Assert.IsFalse(_pf.CanConnect(boardModel, new Cell(0, 0), new Cell(2, 2), 1));
            Assert.IsTrue(_pf.CanConnect(boardModel, new Cell(0, 0), new Cell(2, 2), 2));
        }

        [Test]
        public void U_Shape_Uses_Outer_Lane()
        {
            var boardModel = FromRows("ABA", "BBB");
            var path = new List<Cell>();
            Assert.IsTrue(_pf.FindPath(boardModel, new Cell(0, 0), new Cell(2, 0), path, 2));
            Assert.AreEqual(-1, path[1].Row);
        }

        [Test]
        public void Three_Turns_Is_Illegal()
        {
            var boardModel = FromRows("A..B", "BBB.", "....", ".BBB", "B..A");
            Assert.IsFalse(_pf.CanConnect(boardModel, new Cell(0, 0), new Cell(3, 4), 2));
        }

        [Test]
        public void Gravity_Down_Respects_Stones()
        {
            var boardModel = FromRows("A", ".", "#", "B", ".");
            Gravity.Apply(boardModel, GravityMode.Down);
            Assert.AreEqual(1, boardModel.Get(0, 1));
            Assert.AreEqual(2, boardModel.Get(0, 4));
        }

        [Test]
        public void Generator_Is_Deterministic_And_Solvable()
        {
            var spec = LevelSpec.Rect(8, 10, 14, GravityMode.None, 42);
            var generationResult = BoardGenerator.Generate(spec);
            var generated = BoardGenerator.Generate(spec);
            Assert.IsTrue(generationResult.Verified);
            Assert.AreEqual(generationResult.Board.ToString(), generated.Board.ToString());
        }

        [Test]
        public void Shuffle_Guarantees_A_Move()
        {
            var board = BoardGenerator.Generate(LevelSpec.Rect(6, 6, 18, GravityMode.None, 5)).Board;
            var finder = new MoveFinder();
            Assert.IsTrue(Shuffler.Shuffle(board, new System.Random(1), finder));
            Assert.IsTrue(finder.HasAnyMove(board));
        }
    }
}
