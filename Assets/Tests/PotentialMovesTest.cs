using NUnit.Framework;
using UnityEngine;
using PocketMatch.Game.Rules;

namespace PocketMatch.Tests
{
    public class PotentialMovesTest
    {
        [Test]
        public void Exists_WithPowerTile_ReturnsTrue()
        {
            // Arrange
            int width = 5;
            int height = 5;
            TileData[,] grid = CreateEmptyGrid(width, height);

            // Add a power tile
            grid[2, 2] = new TileData(TileType.Red, new Vector2Int(2, 2), TilePower.Bomb, TileState.Normal);

            // Act
            bool result = PotentialMoves.Exists(grid);

            // Assert
            Assert.IsTrue(result, "Board with power tile should have potential moves");
        }

        [Test]
        public void Exists_WithNoMoves_ReturnsFalse()
        {
            // Arrange - Create a locked board pattern (checkerboard-like with 2 colors)
            int width = 4;
            int height = 4;
            TileData[,] grid = CreateLockedGrid(width, height);

            // Act
            bool result = PotentialMoves.Exists(grid);

            // Assert
            Assert.IsFalse(result, "Locked board should have no potential moves");
        }

        [Test]
        public void Exists_WithHorizontalPattern_ReturnsTrue()
        {
            // Arrange - Create pattern: [A][A][?] where A can be moved into ?
            // Pattern: Red, Red, Blue, Blue
            //          Blue, Blue, Red, Red
            int width = 4;
            int height = 4;
            TileData[,] grid = CreateGridWithHorizontalPattern(width, height);

            // Act
            bool result = PotentialMoves.Exists(grid);

            // Assert
            Assert.IsTrue(result, "Board with horizontal match pattern should have potential moves");
        }

        [Test]
        public void Exists_WithVerticalPattern_ReturnsTrue()
        {
            // Arrange - Create pattern: [A][A][?] vertically where A can be moved into ?
            int width = 4;
            int height = 4;
            TileData[,] grid = CreateGridWithVerticalPattern(width, height);

            // Act
            bool result = PotentialMoves.Exists(grid);

            // Assert
            Assert.IsTrue(result, "Board with vertical match pattern should have potential moves");
        }

        [TestCase(TileState.Normal, true)]
        [TestCase(TileState.Blocked, false)]
        [TestCase(TileState.Empty, false)]
        public void Exists_HorizontalGap_RequiresSwappableGapCell(TileState gapState, bool expected)
        {
            // Row: Red, Red, <gap>, Red. A move exists only if the Red at x=3 can swap into the gap.
            var grid = new TileData[4, 1];
            grid[0, 0] = new TileData(TileType.Red, new Vector2Int(0, 0), TilePower.None, TileState.Normal);
            grid[1, 0] = new TileData(TileType.Red, new Vector2Int(1, 0), TilePower.None, TileState.Normal);
            grid[2, 0] = new TileData(TileType.Blue, new Vector2Int(2, 0), TilePower.None, gapState);
            grid[3, 0] = new TileData(TileType.Red, new Vector2Int(3, 0), TilePower.None, TileState.Normal);

            Assert.AreEqual(expected, PotentialMoves.Exists(grid));
        }

        [TestCase(TileState.Normal, true)]
        [TestCase(TileState.Blocked, false)]
        public void Exists_VerticalGap_RequiresSwappableGapCell(TileState gapState, bool expected)
        {
            // Column: Red, Red, <gap>, Red.
            var grid = new TileData[1, 4];
            grid[0, 0] = new TileData(TileType.Red, new Vector2Int(0, 0), TilePower.None, TileState.Normal);
            grid[0, 1] = new TileData(TileType.Red, new Vector2Int(0, 1), TilePower.None, TileState.Normal);
            grid[0, 2] = new TileData(TileType.Blue, new Vector2Int(0, 2), TilePower.None, gapState);
            grid[0, 3] = new TileData(TileType.Red, new Vector2Int(0, 3), TilePower.None, TileState.Normal);

            Assert.AreEqual(expected, PotentialMoves.Exists(grid));
        }

        [Test]
        public void Count_CountsEachSwapAndEachPowerTileOnce()
        {
            // Row: R R B R. Only swapping the Blue with the last Red lines up three.
            var grid = new TileData[4, 1];
            for (int x = 0; x < 4; x++)
                grid[x, 0] = new TileData(x == 2 ? TileType.Blue : TileType.Red, new Vector2Int(x, 0));

            Assert.AreEqual(1, PotentialMoves.Count(grid));

            grid[0, 0].Power = TilePower.Bomb;
            Assert.AreEqual(2, PotentialMoves.Count(grid));
        }

        [Test]
        public void Exists_MatchesAFullRescanOnRandomBoards()
        {
            var random = new System.Random(7);
            int withMoves = 0;
            int withoutMoves = 0;

            for (int i = 0; i < 2000; i++)
            {
                var grid = CreateRandomBoardWithoutMatches(random, out var finder);
                bool expected = FullRescanFindsMove(grid, finder);

                Assert.AreEqual(expected, PotentialMoves.Exists(grid), $"Board {i}");

                if (expected)
                    withMoves++;
                else
                    withoutMoves++;
            }

            Assert.Greater(withMoves, 0);
            Assert.Greater(withoutMoves, 0);
        }

        // Swaps every adjacent pair on a copy of the board and searches the whole copy for a match.
        private static bool FullRescanFindsMove(TileData[,] grid, MatchFinder finder)
        {
            int width = grid.GetLength(0);
            int height = grid.GetLength(1);

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    foreach (var step in new[] { Vector2Int.right, Vector2Int.up })
                    {
                        int tx = x + step.x;
                        int ty = y + step.y;
                        if (tx >= width || ty >= height || grid[x, y].State != TileState.Normal || grid[tx, ty].State != TileState.Normal)
                            continue;

                        var swapped = (TileData[,])grid.Clone();
                        (swapped[x, y], swapped[tx, ty]) = (swapped[tx, ty], swapped[x, y]);

                        if (finder.GetMatchGroups(swapped).Count > 0)
                            return true;
                    }
                }
            }

            return false;
        }

        private static TileData[,] CreateRandomBoardWithoutMatches(System.Random random, out MatchFinder finder)
        {
            int width = random.Next(3, 6);
            int height = random.Next(3, 6);
            finder = new MatchFinder(width, height);
            var grid = new TileData[width, height];

            do
            {
                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        var state = random.Next(8) == 0 ? TileState.Blocked : TileState.Normal;
                        grid[x, y] = new TileData((TileType)random.Next(5), new Vector2Int(x, y), TilePower.None, state);
                    }
                }
            } while (finder.GetMatchGroups(grid).Count > 0);

            return grid;
        }

        private TileData[,] CreateEmptyGrid(int width, int height)
        {
            TileData[,] grid = new TileData[width, height];
            return grid;
        }

        private TileData[,] CreateLockedGrid(int width, int height)
        {
            // Shifted 4-color latin layout: no three-in-a-row and no AA-gap patterns.
            // A Red/Blue checkerboard still has moves.
            TileType[] types =
            {
                TileType.Red,
                TileType.Blue,
                TileType.Green,
                TileType.Yellow
            };

            TileData[,] grid = new TileData[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    TileType type = types[(x + y) % types.Length];
                    grid[x, y] = new TileData(type, new Vector2Int(x, y), TilePower.None, TileState.Normal);
                }
            }

            return grid;
        }

        private TileData[,] CreateGridWithHorizontalPattern(int width, int height)
        {
            // Create: [Red][Red][Blue][Blue] pattern where swapping Blue above/below Red-Red creates match
            TileData[,] grid = new TileData[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    TileType type;
                    if (x < 2)
                        type = TileType.Red;
                    else
                        type = TileType.Blue;

                    grid[x, y] = new TileData(type, new Vector2Int(x, y), TilePower.None, TileState.Normal);
                }
            }

            // Add a Red above position (2,0) so swapping creates [Red][Red][Red]
            grid[2, 1] = new TileData(TileType.Red, new Vector2Int(2, 1), TilePower.None, TileState.Normal);

            return grid;
        }

        private TileData[,] CreateGridWithVerticalPattern(int width, int height)
        {
            // Create vertical pattern where swapping creates a match
            TileData[,] grid = new TileData[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    TileType type;
                    if (y < 2)
                        type = TileType.Red;
                    else
                        type = TileType.Blue;

                    grid[x, y] = new TileData(type, new Vector2Int(x, y), TilePower.None, TileState.Normal);
                }
            }

            // Add a Red to the right of position (0,2) so swapping creates vertical match
            grid[1, 2] = new TileData(TileType.Red, new Vector2Int(1, 2), TilePower.None, TileState.Normal);

            return grid;
        }

        private TileData[,] CreateTestGridWithPotentialMove(int width, int height)
        {
            // Create a simple grid with a clear potential move
            TileData[,] grid = new TileData[width, height];

            // Fill with alternating colors
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    TileType type = ((x + y) % 3 == 0) ? TileType.Red : TileType.Blue;
                    grid[x, y] = new TileData(type, new Vector2Int(x, y), TilePower.None, TileState.Normal);
                }
            }

            // Create a pattern: [Red][Red][Blue] horizontally
            grid[0, 0] = new TileData(TileType.Red, new Vector2Int(0, 0), TilePower.None, TileState.Normal);
            grid[1, 0] = new TileData(TileType.Red, new Vector2Int(1, 0), TilePower.None, TileState.Normal);
            grid[2, 0] = new TileData(TileType.Blue, new Vector2Int(2, 0), TilePower.None, TileState.Normal);
            // Add Red above (2,0) so swapping creates match
            grid[2, 1] = new TileData(TileType.Red, new Vector2Int(2, 1), TilePower.None, TileState.Normal);

            return grid;
        }
    }
}
