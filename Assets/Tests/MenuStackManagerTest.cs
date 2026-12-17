using System;
using NUnit.Framework;
using PocketMatch.Game;
using PocketMatch.UI;
using PocketMatch.UI.Views;

namespace PocketMatch.Tests
{
    /// <summary>Edit Mode coverage for the board input block that follows the open menu stack.</summary>
    public class MenuStackManagerTest
    {
        private MenuStackManager stack;
        private FakeBoardState board;

        [SetUp]
        public void SetUp()
        {
            board = new FakeBoardState();
            stack = new MenuStackManager();
            stack.SetBoardState(board);
        }

        [Test]
        public void PushingAMenuBlocksBoardInputUntilTheStackIsEmpty()
        {
            var pause = new FakeMenu(MenuType.PauseMenu);
            var confirm = new FakeMenu(MenuType.PauseMenu);

            Assert.IsTrue(stack.PushMenu(pause));
            Assert.IsTrue(board.InputBlocked);

            Assert.IsTrue(stack.PushMenu(confirm));
            stack.PopMenu();
            Assert.IsTrue(board.InputBlocked, "A menu is still open below");

            stack.PopMenu();
            Assert.IsFalse(board.InputBlocked);
        }

        [Test]
        public void ClearingTheStackUnblocksBoardInput()
        {
            stack.PushMenu(new FakeMenu(MenuType.PauseMenu));
            stack.ClearStack();

            Assert.IsFalse(board.InputBlocked);
        }

        [Test]
        public void PoppingByTypeUnblocksBoardInput()
        {
            stack.PushMenu(new FakeMenu(MenuType.PauseMenu));
            stack.PopMenuOfType(MenuType.PauseMenu);

            Assert.IsFalse(board.InputBlocked);
        }

        private class FakeBoardState : IBoardState
        {
            public bool IsBoardInitialized => true;
            public bool IsProcessingTiles => false;
            public bool InputBlocked { get; set; }
        }

        private class FakeMenu : IMenu
        {
            public FakeMenu(MenuType type) => MenuType = type;

            public MenuType MenuType { get; }
            public bool IsOpen { get; private set; }

            public event Action MenuOpened;
            public event Action MenuClosed;

            public void Open()
            {
                IsOpen = true;
                MenuOpened?.Invoke();
            }

            public void Close()
            {
                IsOpen = false;
                MenuClosed?.Invoke();
            }

            public bool CanOpen() => true;
        }
    }
}
