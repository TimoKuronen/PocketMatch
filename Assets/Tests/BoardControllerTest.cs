using NUnit.Framework;
using UnityEngine;
using PocketMatch.Game.Rules;
using PocketMatch.Game;

namespace PocketMatch.Tests
{
    /// <summary>The board's player actions and match cycle, run on a real small board.</summary>
    public class BoardControllerTest
    {
        private BoardHarness board;
        private BoardEvents events;
        private BoardController controller;

        [TearDown]
        public void TearDown()
        {
            board?.Dispose();
            board = null;
        }

        [Test]
        public void DoubleTapOnAPlainTile_ReportsAnErrorAndSpendsNoMove()
        {
            Create("RBG", "BGR", "GRB");
            int errors = 0;
            int actions = 0;
            events.TileSwapFailed += () => errors++;
            events.ActionTaken += () => actions++;

            controller.AttemptPowerTrigger(board.Views[0, 0]);

            Assert.AreEqual(1, errors);
            Assert.AreEqual(0, actions);
            Assert.IsFalse(controller.IsProcessingTiles);
        }

        [Test]
        public void DoubleTapOnAPowerTile_ClearsItAndSettlesTheBoard()
        {
            Create("RBGB", "RGBG", "RBGB");
            board.Data[0, 1].Power = TilePower.RowClearer;
            int actions = 0;
            int updates = 0;
            events.ActionTaken += () => actions++;
            events.BoardUpdated += _ => updates++;

            controller.AttemptPowerTrigger(board.Views[0, 1]);

            Assert.AreEqual(1, actions);
            Assert.GreaterOrEqual(updates, 1);
            Assert.IsTrue(PotentialMoves.Exists(board.Data), "The board settles with a move left");
            Assert.IsFalse(controller.IsProcessingTiles);
        }

        [Test]
        public void MatchCycle_ReleasesInputBeforeAnnouncingTheBoard()
        {
            Create("RRR", "BGB", "GBG");
            bool? processingAtUpdate = null;
            events.BoardUpdated += _ => processingAtUpdate ??= controller.IsProcessingTiles;

            BoardHarness.Run(controller.MatchCycleAsync());

            Assert.AreEqual(false, processingAtUpdate);
        }

        private void Create(params string[] rows)
        {
            board = new BoardHarness(rows);
            events = new BoardEvents();
            controller = new BoardController(events);
            controller.Initialize(board.Context, board.NextRefillType, board.Token);
        }
    }
}
