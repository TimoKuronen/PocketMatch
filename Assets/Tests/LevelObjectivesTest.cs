using NUnit.Framework;
using UnityEngine;
using PocketMatch.Game.Rules;

namespace PocketMatch.Tests
{
    /// <summary>
    /// Edit Mode coverage for <see cref="LevelObjectives"/>: which cleared tiles count toward the goals, when a level
    /// is won, and that the level asset data stays as authored.
    /// </summary>
    public class LevelObjectivesTest
    {
        [Test]
        public void ClearedColorTile_CountsOnlyTowardItsOwnColorGoal()
        {
            var objectives = new LevelObjectives(Conditions(red: 5, blue: 4));

            objectives.RegisterTileDestroyed(Tile(TileType.Red));

            Assert.AreEqual(4, objectives.ColorGoals[0].TileCount);
            Assert.AreEqual(4, objectives.ColorGoals[1].TileCount);
            Assert.AreEqual(0, objectives.DestroyablesRemaining);
        }

        [Test]
        public void ColorGoal_NeverDropsBelowZero()
        {
            var objectives = new LevelObjectives(Conditions(red: 1, blue: 0));

            objectives.RegisterTileDestroyed(Tile(TileType.Red));
            objectives.RegisterTileDestroyed(Tile(TileType.Red));

            Assert.AreEqual(0, objectives.ColorGoals[0].TileCount);
        }

        [Test]
        public void ClearedDestroyable_CountsOnlyTowardTheDestroyableGoal()
        {
            var conditions = Conditions(red: 5, blue: 4);
            conditions.DestroyableTileCount = 3;
            var objectives = new LevelObjectives(conditions);

            objectives.RegisterTileDestroyed(Tile(TileType.Red, TileState.Destroyable));

            Assert.AreEqual(2, objectives.DestroyablesRemaining);
            Assert.AreEqual(5, objectives.ColorGoals[0].TileCount);
        }

        [Test]
        public void Progress_LeavesTheLevelDataAsAuthored()
        {
            var conditions = Conditions(red: 5, blue: 4);
            conditions.DestroyableTileCount = 1;
            var objectives = new LevelObjectives(conditions);

            objectives.RegisterTileDestroyed(Tile(TileType.Red));
            objectives.RegisterTileDestroyed(Tile(TileType.Red, TileState.Destroyable));

            Assert.AreEqual(5, conditions.RequiredColorMatchCount[0].TileCount);
            Assert.AreEqual(1, conditions.DestroyableTileCount);
        }

        [Test]
        public void LevelWithoutColorGoals_IgnoresColorTiles()
        {
            var objectives = new LevelObjectives(new VictoryConditions { DestroyableTileCount = 2 });

            Assert.DoesNotThrow(() => objectives.RegisterTileDestroyed(Tile(TileType.Green)));
            Assert.AreEqual(2, objectives.DestroyablesRemaining);
        }

        [Test]
        public void AreMet_RequiresEveryColorGoalAndEveryDestroyableCleared()
        {
            Assert.IsTrue(new LevelObjectives(Conditions(red: 0, blue: 0)).AreMet);
            Assert.IsFalse(new LevelObjectives(Conditions(red: 0, blue: 1)).AreMet);

            var withDestroyable = Conditions(red: 0, blue: 0);
            withDestroyable.DestroyableTileCount = 1;
            Assert.IsFalse(new LevelObjectives(withDestroyable).AreMet);
        }

        [Test]
        public void AreMet_WithNoGoals_IsTrue()
        {
            Assert.IsTrue(new LevelObjectives(new VictoryConditions()).AreMet);
        }

        private static VictoryConditions Conditions(int red, int blue)
        {
            return new VictoryConditions
            {
                MoveLimit = 20,
                RequiredColorMatchCount = new[]
                {
                    new TileMatch { TileColor = TileType.Red, TileCount = red },
                    new TileMatch { TileColor = TileType.Blue, TileCount = blue }
                }
            };
        }

        private static TileData Tile(TileType type, TileState state = TileState.Normal)
        {
            return new TileData(type, Vector2Int.zero, TilePower.None, state);
        }
    }
}
