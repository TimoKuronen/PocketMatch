using System.Linq;
using NUnit.Framework;
using UnityEngine;
using PocketMatch.Game.Rules;

namespace PocketMatch.Tests
{
    /// <summary>Runs the real gravity and destroy commands and the match cycle on a small board.</summary>
    public class BoardCycleTest
    {
        private BoardHarness board;

        [TearDown]
        public void TearDown()
        {
            board?.Dispose();
            board = null;
        }

        [Test]
        public void Gravity_DropsTilesAndRefillsFromTheTop()
        {
            board = new BoardHarness(
                "...",
                "...",
                ".B.");

            BoardHarness.Run(board.Resolver.CreateGravityCommand().ExecuteAsync(board.Token));

            Assert.AreEqual(TileType.Blue, board.Data[1, 0].Type);
            Assert.AreEqual(new Vector2Int(1, 0), board.Data[1, 0].GridPosition);
            AssertFull();
        }

        [Test]
        public void Gravity_SlidesTilesUnderABlockedCell()
        {
            board = new BoardHarness(
                "...",
                ".#.",
                "...");

            BoardHarness.Run(board.Resolver.CreateGravityCommand().ExecuteAsync(board.Token));

            Assert.AreEqual(TileState.Blocked, board.Data[1, 1].State);
            AssertFull();
        }

        [Test]
        public void ThreeInARow_IsDestroyedAndRefilled()
        {
            board = new BoardHarness(
                "RRR",
                "BGB",
                "GBG");

            board.Resolve();

            Assert.AreEqual(3, board.Destroyed.Count);
            Assert.IsTrue(board.Destroyed.All(t => t.Type == TileType.Red));
            AssertFull();
        }

        [Test]
        public void FourInARow_LeavesAColumnClearerOnTheMovedTile()
        {
            board = new BoardHarness(
                "RRRR",
                "BGBG",
                "BGBG");

            board.Resolve(new Vector2Int(1, 0));

            Assert.AreEqual(TilePower.ColumnClearer, board.CreatedPowerTiles.Single().Power);
            Assert.AreEqual(new Vector2Int(1, 0), board.CreatedPowerTiles.Single().GridPosition);
            Assert.AreEqual(3, board.Destroyed.Count);
            AssertFull();
        }

        [Test]
        public void ParallelTriples_AreTwoMatchesAndCreateNoPowerTile()
        {
            board = new BoardHarness(
                "RRR",
                "RRR",
                "BGB");

            board.Resolve();

            Assert.IsEmpty(board.CreatedPowerTiles);
            Assert.AreEqual(6, board.Destroyed.Count);
            AssertFull();
        }

        [Test]
        public void CrossingRuns_CreateABomb()
        {
            board = new BoardHarness(
                "RRR",
                "RBG",
                "RGB");

            board.Resolve();

            Assert.AreEqual(TilePower.Bomb, board.CreatedPowerTiles.Single().Power);
            Assert.AreEqual(4, board.Destroyed.Count);
            AssertFull();
        }

        [Test]
        public void MatchNextToADestroyable_DestroysItAndKeepsBlockedCells()
        {
            board = new BoardHarness(
                "RRR",
                "1#B",
                "GBG");

            board.Resolve();

            Assert.AreEqual(4, board.Destroyed.Count);
            Assert.AreEqual(1, board.Destroyed.Count(t => t.State == TileState.Destroyable));
            Assert.AreEqual(TileState.Blocked, board.Data[1, 1].State);
            AssertFull();
        }

        [Test]
        public void MatchedRowClearer_ClearsItsRow()
        {
            board = new BoardHarness(
                "RBGB",
                "RGBG",
                "RBGB");
            board.Data[0, 1].Power = TilePower.RowClearer;

            board.Resolve();

            // Three matched tiles plus the rest of the middle row.
            Assert.AreEqual(6, board.Destroyed.Count);
            AssertFull();
        }

        [Test]
        public void CancelledBoard_DestroysNothingAndDropsTheQueue()
        {
            board = new BoardHarness(
                "RRR",
                "BGB",
                "GBG");
            board.Cancel();

            board.Context.DamageTiles(new[] { new Vector2Int(0, 0) }, 1);
            board.Invoker.ExecuteAll();

            Assert.IsTrue(board.Invoker.IsEmpty());
            Assert.IsEmpty(board.Destroyed);
        }

        private void AssertFull()
        {
            for (int x = 0; x < board.Width; x++)
            {
                for (int y = 0; y < board.Height; y++)
                {
                    Assert.AreNotEqual(TileState.Empty, board.Data[x, y].State, $"Cell ({x}, {y}) is empty");
                    Assert.IsNotNull(board.Views[x, y], $"Cell ({x}, {y}) has no view");
                }
            }
        }
    }
}
