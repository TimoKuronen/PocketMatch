using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using PocketMatch.Game.Rules;

namespace PocketMatch.Tests
{
    public class MapDataValidatorTest
    {
        private MapData map;

        [SetUp]
        public void SetUp()
        {
            map = ScriptableObject.CreateInstance<MapData>();
            map.width = 4;
            map.height = 4;
            map.tiles = new TileDataEditorView[16];
            for (int i = 0; i < map.tiles.Length; i++)
                map.tiles[i] = new TileDataEditorView();

            map.AllowedTileColors = new[] { TileType.Red, TileType.Blue, TileType.Green };
            map.VictoryConditions = new VictoryConditions { MoveLimit = 10 };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(map);

        [Test]
        public void OpenBoard_IsValid()
        {
            Assert.IsEmpty(MapDataValidator.Validate(map));
        }

        [Test]
        public void WrongTileCount_ZeroMovesAndFewColors_AreReported()
        {
            map.VictoryConditions.MoveLimit = 0;
            map.AllowedTileColors = new[] { TileType.Red };
            Assert.AreEqual(2, MapDataValidator.Validate(map).Count);

            map.width = 5;
            Assert.IsNotEmpty(MapDataValidator.Validate(map));
        }

        [Test]
        public void CellSealedByObstacles_IsReported()
        {
            // A blocked row leaves no diagonal into the cells below it.
            for (int x = 0; x < 4; x++)
                map.tiles[2 * 4 + x].isBlocked = true;

            Assert.AreEqual(8, MapDataValidator.Validate(map).Count);
        }

        [Test]
        public void EveryLevelAsset_IsValid()
        {
            var guids = AssetDatabase.FindAssets("t:MapData");
            Assert.IsNotEmpty(guids);

            foreach (var guid in guids)
            {
                var level = AssetDatabase.LoadAssetAtPath<MapData>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsEmpty(MapDataValidator.Validate(level), level.name);
            }
        }
    }
}
