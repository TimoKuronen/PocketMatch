using Cysharp.Threading.Tasks;
using NUnit.Framework;
using PocketMatch.Game;
using PocketMatch.Save;

namespace PocketMatch.Tests
{
    /// <summary>
    /// Edit Mode coverage for <see cref="LevelProgressService"/>: the unlocked level advances only when the frontier
    /// level is won and never at the level cap.
    /// </summary>
    public class LevelProgressServiceTest
    {
        private LevelEvents levelEvents;
        private FakeSave save;
        private LevelProgressService progress;

        [SetUp]
        public void SetUp()
        {
            levelEvents = new LevelEvents();
            save = new FakeSave();
            progress = new LevelProgressService(save, levelEvents);
            progress.Start();
        }

        [TearDown]
        public void TearDown() => progress.Dispose();

        [Test]
        public void LevelCompleted_AdvancesProgressOnlyOnTheFrontierLevel()
        {
            RaiseCompleted(levelIndex: 0, capReached: false);
            Assert.AreEqual(1, save.PlayerData.nextLevelIndex);

            RaiseCompleted(levelIndex: 0, capReached: false);
            Assert.AreEqual(1, save.PlayerData.nextLevelIndex, "Replaying an earlier level keeps progress");

            RaiseCompleted(levelIndex: 1, capReached: false);
            Assert.AreEqual(2, save.PlayerData.nextLevelIndex);
        }

        [Test]
        public void LevelCompleted_SavesAfterEveryWin()
        {
            RaiseCompleted(levelIndex: 0, capReached: false);
            RaiseCompleted(levelIndex: 0, capReached: false);

            Assert.AreEqual(2, save.SaveCount);
        }

        [Test]
        public void LevelCompleted_AtLevelCap_DoesNotAdvanceOrSave()
        {
            save.PlayerData.nextLevelIndex = 3;

            RaiseCompleted(levelIndex: 3, capReached: true);

            Assert.AreEqual(3, save.PlayerData.nextLevelIndex);
            Assert.AreEqual(0, save.SaveCount);
        }

        [Test]
        public void Dispose_StopsListening()
        {
            progress.Dispose();

            RaiseCompleted(levelIndex: 0, capReached: false);

            Assert.AreEqual(0, save.PlayerData.nextLevelIndex);
        }

        private void RaiseCompleted(int levelIndex, bool capReached)
        {
            levelEvents.RaiseLevelCompleted(new LevelCompletedEventArgs("Level", 5, 5, 100, 30, capReached, levelIndex));
        }

        private sealed class FakeSave : ISaveService
        {
            public PlayerData PlayerData { get; } = new PlayerData();
            public CloudSyncStatus CloudSyncStatus => CloudSyncStatus.Disabled;
            public int SaveCount { get; private set; }

            public event System.Action CloudSyncStatusChanged { add { } remove { } }
            public event System.Action PlayerDataReplaced { add { } remove { } }

            public void Load() { }
            public void Save() => SaveCount++;
            public void ResetToDefaults() { }
            public UniTask InitializeCloudAsync() => UniTask.CompletedTask;
        }
    }
}
