using UnityEngine;
using UnityEngine.Pool;
using DG.Tweening;
using PocketMatch.Game.Rules;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    public class TilePoolManager
    {
        private readonly ObjectPool<TileView> normalPool;
        private readonly ObjectPool<TileView> blockedPool;
        private readonly ObjectPool<TileView> breakablePool;
        private readonly IBoardInput boardInput;

        public TilePoolManager(TileView normalPrefab, TileView blockedPrefab, TileView breakablePrefab, Transform parent, IBoardInput boardInput)
        {
            this.boardInput = boardInput;

            normalPool = new ObjectPool<TileView>(
                () =>
                {
                    var view = GameObject.Instantiate(normalPrefab, parent);
                    InjectBoardInput(view.gameObject);
                    return view;
                },
                t => t.gameObject.SetActive(true),
                t => t.gameObject.SetActive(false),
                t =>
                {
                    if (t != null && t.gameObject != null)
                        GameObject.Destroy(t.gameObject);
                },
                false, 100);

            blockedPool = new ObjectPool<TileView>(
                () =>
                {
                    var view = GameObject.Instantiate(blockedPrefab, parent);
                    InjectBoardInput(view.gameObject);
                    return view;
                },
                t => t.gameObject.SetActive(true),
                t => t.gameObject.SetActive(false),
                t =>
                {
                    if (t != null && t.gameObject != null)
                        GameObject.Destroy(t.gameObject);
                },
                false, 50);

            breakablePool = new ObjectPool<TileView>(
                () =>
                {
                    var view = GameObject.Instantiate(breakablePrefab, parent);
                    InjectBoardInput(view.gameObject);
                    return view;
                },
                t => t.gameObject.SetActive(true),
                t => t.gameObject.SetActive(false),
                t =>
                {
                    if (t != null && t.gameObject != null)
                        GameObject.Destroy(t.gameObject);
                },
                false, 50);
        }

        private void InjectBoardInput(GameObject tileObject)
        {
            var inputHandler = tileObject.GetComponent<TileInputHandler>();
            if (inputHandler != null)
            {
                inputHandler.Construct(boardInput);
            }
        }

        public TileView GetForState(TileState state)
        {
            var effective = state == TileState.Empty ? TileState.Normal : state;
            TileView view = effective switch
            {
                TileState.Normal => normalPool.Get(),
                TileState.Blocked => blockedPool.Get(),
                TileState.Destroyable => breakablePool.Get(),
                _ => normalPool.Get()
            };

            view.ViewKind = effective;
            // Hard reset for reused views: stop all tweens and normalize scale.
            if (view != null)
            {
                view.transform.DOKill();
                var rect = view.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.localScale = Vector3.one;
                }
                else
                {
                    view.transform.localScale = Vector3.one;
                }
            }
            return view;
        }

        public void Release(TileView view)
        {
            switch (view.ViewKind)
            {
                case TileState.Normal: normalPool.Release(view); break;
                case TileState.Blocked: blockedPool.Release(view); break;
                case TileState.Destroyable: breakablePool.Release(view); break;
                default: normalPool.Release(view); break;
            }
        }
    }
}
