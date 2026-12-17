using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PocketMatch.Game.Commands;
using PocketMatch.Game.Rules;
using PocketMatch.Game.TilePowers;

namespace PocketMatch.Tests
{
    /// <summary>
    /// Edit Mode coverage for swap validity, match detection, and power-shape rules.
    /// </summary>
    public class BoardRulesTest
    {
        [Test]
        public void Swap_ThatDoesNotCreateMatch_LeavesNoMatchGroups()
        {
            int width = 4;
            int height = 4;
            var grid = CreateFilledGrid(width, height, TileType.Red, TileType.Blue);
            // No three-in-a-row possible from swapping (0,0) Red with (1,0) Blue on this layout.
            grid[0, 0] = new TileData(TileType.Red, new Vector2Int(0, 0), TilePower.None, TileState.Normal);
            grid[1, 0] = new TileData(TileType.Blue, new Vector2Int(1, 0), TilePower.None, TileState.Normal);
            grid[2, 0] = new TileData(TileType.Green, new Vector2Int(2, 0), TilePower.None, TileState.Normal);
            grid[3, 0] = new TileData(TileType.Yellow, new Vector2Int(3, 0), TilePower.None, TileState.Normal);

            var matchFinder = new MatchFinder(width, height);

            Assert.AreEqual(0, matchFinder.GetMatchGroups(grid).Count, "Setup must start without matches");

            (grid[0, 0], grid[1, 0]) = (grid[1, 0], grid[0, 0]);

            Assert.AreEqual(0, matchFinder.GetMatchGroups(grid).Count, "Invalid swap should not create a match");
        }

        [Test]
        public void Swap_ThatCreatesHorizontalMatch_IsDetected()
        {
            int width = 5;
            int height = 3;
            var grid = CreateFilledGrid(width, height, TileType.Blue, TileType.Green);

            // Row y=0: Blue, Blue, Red, Blue, Green - swap Red with right Blue makes three Blues.
            grid[0, 0] = new TileData(TileType.Blue, new Vector2Int(0, 0), TilePower.None, TileState.Normal);
            grid[1, 0] = new TileData(TileType.Blue, new Vector2Int(1, 0), TilePower.None, TileState.Normal);
            grid[2, 0] = new TileData(TileType.Red, new Vector2Int(2, 0), TilePower.None, TileState.Normal);
            grid[3, 0] = new TileData(TileType.Blue, new Vector2Int(3, 0), TilePower.None, TileState.Normal);
            grid[4, 0] = new TileData(TileType.Green, new Vector2Int(4, 0), TilePower.None, TileState.Normal);

            var matchFinder = new MatchFinder(width, height);

            Assert.AreEqual(0, matchFinder.GetMatchGroups(grid).Count, "Setup must start without matches");

            (grid[2, 0], grid[3, 0]) = (grid[3, 0], grid[2, 0]);

            var matches = matchFinder.GetMatchGroups(grid);
            Assert.GreaterOrEqual(matches.Count, 1, "Valid swap should create at least one match group");
            Assert.GreaterOrEqual(matches[0].Count, 3);
        }

        [Test]
        public void DetermineMatchShape_FourInAColumn_CreatesARowClearer()
        {
            var positions = new List<Vector2Int>
            {
                new Vector2Int(2, 0),
                new Vector2Int(2, 1),
                new Vector2Int(2, 2),
                new Vector2Int(2, 3)
            };

            int width = 5;
            int height = 5;
            var grid = CreateFilledGrid(width, height, TileType.Red, TileType.Blue);
            foreach (var pos in positions)
                grid[pos.x, pos.y] = new TileData(TileType.Yellow, pos, TilePower.None, TileState.Normal);

            var matchFinder = new MatchFinder(width, height);
            MatchShape shape = matchFinder.DetermineMatchShape(positions, grid);

            Assert.AreEqual(MatchShape.FourVertical, shape);
            Assert.AreEqual(TilePower.RowClearer, CreatePowerTileCommand.PowerForShape(shape));
        }

        [Test]
        public void DetermineMatchShape_ThreeLine_HasNoPowerTile()
        {
            var positions = new List<Vector2Int>
            {
                new Vector2Int(0, 1),
                new Vector2Int(1, 1),
                new Vector2Int(2, 1)
            };

            var matchFinder = new MatchFinder(5, 5);
            MatchShape shape = matchFinder.DetermineMatchShape(positions, null);

            Assert.AreEqual(MatchShape.ThreeLine, shape);
            Assert.AreEqual(TilePower.None, CreatePowerTileCommand.PowerForShape(shape));
        }

        [Test]
        public void IsCleared_OnlyNormalAndDestroyedDestroyableTiles()
        {
            var pos = new Vector2Int(0, 0);
            var aliveDestroyable = new DestroyableTileData(pos, 2);
            var deadDestroyable = new DestroyableTileData(pos, 1);
            deadDestroyable.TakeDamage(1);

            Assert.IsTrue(GridHelperMethods.IsCleared(new TileData(TileType.Blue, pos, TilePower.None, TileState.Normal)));
            Assert.IsTrue(GridHelperMethods.IsCleared(deadDestroyable));
            Assert.IsFalse(GridHelperMethods.IsCleared(aliveDestroyable), "A damaged but alive destroyable stays on the board");
            Assert.IsFalse(GridHelperMethods.IsCleared(new TileData(TileType.Red, pos, TilePower.None, TileState.Blocked)));
            Assert.IsFalse(GridHelperMethods.IsCleared(GridHelperMethods.CreateEmptyTile(pos)));
            Assert.IsFalse(GridHelperMethods.IsCleared(null));
        }

        [Test]
        public void RainbowMostCommonType_IgnoresEmptyAndBlockedCells()
        {
            // Empty and blocked cells are typed Red; only normal tiles may decide the target colour.
            int width = 3;
            int height = 3;
            var grid = new TileData[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                    grid[x, y] = GridHelperMethods.CreateEmptyTile(new Vector2Int(x, y));
            }

            grid[0, 0] = new TileData(TileType.Red, new Vector2Int(0, 0), TilePower.None, TileState.Blocked);
            grid[1, 0] = new TileData(TileType.Blue, new Vector2Int(1, 0), TilePower.None, TileState.Normal);

            Assert.AreEqual(TileType.Blue, RainbowTile.GetMostCommonType(grid, width, height));
        }

        private static TileData[,] CreateFilledGrid(int width, int height, TileType a, TileType b)
        {
            var grid = new TileData[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    TileType type = ((x + y) % 2 == 0) ? a : b;
                    grid[x, y] = new TileData(type, new Vector2Int(x, y), TilePower.None, TileState.Normal);
                }
            }

            return grid;
        }
    }
}
