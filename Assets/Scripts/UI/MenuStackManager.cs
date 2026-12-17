using System;
using System.Collections.Generic;
using UnityEngine;
using PocketMatch.Game;
using PocketMatch.UI.Views;

namespace PocketMatch.UI
{
    /// <summary>
    /// Manages a stack of menus, ensuring proper layering and preventing menu opening during match processing.
    /// </summary>
    public class MenuStackManager : IDisposable
    {
        private Stack<IMenu> menuStack = new Stack<IMenu>();
        private IBoardState boardState;

        public bool HasMenuOfType(MenuType menuType)
        {
            foreach (var menu in menuStack)
            {
                if (menu.MenuType == menuType)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Removes the target menu from the stack, closing every menu above it and reopening menus below.
        /// </summary>
        public bool PopMenuOfType(MenuType menuType)
        {
            if (!HasMenuOfType(menuType))
                return false;

            var menusToRestore = new Stack<IMenu>();
            bool found = false;

            while (menuStack.Count > 0)
            {
                var menu = menuStack.Pop();
                menu.Close();

                if (menu.MenuType == menuType)
                {
                    found = true;
                    break; // Do not restore menus that were above the target.
                }

                menusToRestore.Push(menu);
            }

            // Menus below the target were closed during the pop walk; put them back on the stack opened.
            while (menusToRestore.Count > 0)
            {
                var menu = menusToRestore.Pop();
                menuStack.Push(menu);
                menu.Open();
            }

            SyncInputBlock();
            return found;
        }

        /// <summary>
        /// Supplies the play-scene grid so <see cref="CanOpenMenu"/> can block UI during tile processing.
        /// </summary>
        public void SetBoardState(IBoardState boardState)
        {
            this.boardState = boardState;
        }

        /// <summary>
        /// Returns false while the board is resolving matches; main-menu scenes allow menus when no grid is bound.
        /// </summary>
        public bool CanOpenMenu()
        {
            if (boardState == null)
                return true;

            return !boardState.IsProcessingTiles;
        }

        public bool PushMenu(IMenu menu)
        {
            if (menu == null)
            {
                Debug.LogWarning("[MenuStackManager] Attempted to push null menu");
                return false;
            }

            if (!CanOpenMenu())
            {
                Debug.LogWarning("[MenuStackManager] Cannot open menu - matches are being processed");
                return false;
            }

            if (!menu.CanOpen())
            {
                Debug.LogWarning($"[MenuStackManager] Menu {menu.MenuType} cannot be opened");
                return false;
            }

            // Inactive menu objects must be enabled so Awake runs before Open.
            if (menu is MonoBehaviour menuBehaviour && !menuBehaviour.gameObject.activeSelf)
            {
                menuBehaviour.gameObject.SetActive(true);
            }

            menuStack.Push(menu);
            menu.Open();
            SyncInputBlock();
            return true;
        }

        public bool PopMenu()
        {
            if (menuStack.Count == 0)
            {
                Debug.LogWarning("[MenuStackManager] Attempted to pop from empty stack");
                return false;
            }

            var menu = menuStack.Pop();
            menu.Close();
            SyncInputBlock();
            return true;
        }

        /// <summary>
        /// Closes every menu and clears the stack without per-pop warnings; used when leaving a level.
        /// </summary>
        public void ClearStack()
        {
            while (menuStack.Count > 0)
            {
                var menu = menuStack.Pop();
                menu.Close();
            }

            SyncInputBlock();
        }

        private void SyncInputBlock()
        {
            if (boardState != null)
                boardState.InputBlocked = menuStack.Count > 0;
        }

        public void Dispose()
        {
            ClearStack();
        }
    }
}
