using UnityEngine;
using UnityEngine.EventSystems;
using PocketMatch.Game.Rules;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    public class TileInputHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Tile View Reference")]
        [SerializeField] private TileView tileView;

        [Header("Double Tap Settings")]
        [SerializeField] private float doubleTapTimeThreshold = 0.5f;

        private Vector2 startPointerPos;
        private bool isDragging;
        private IBoardInput boardInput;
        private int tapCount = 0;
        private float lastTapTime;

        void OnEnable()
        {
            isDragging = false;
            tapCount = 0;
        }

        public void Construct(IBoardInput boardInput)
        {
            this.boardInput = boardInput;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsInputAllowed())
                return;

    #if UNITY_EDITOR
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                (boardInput as IBoardEditorInput)?.DestroyTargetTile(tileView.Data.GridPosition);
                return;
            }
    #endif
            startPointerPos = eventData.pressPosition;
            isDragging = true;

            CheckDoubleTap();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!IsInputAllowed())
                return;

            if (!isDragging)
                return;

            Vector2 dragDelta = eventData.position - startPointerPos;

            if (dragDelta.magnitude < 35f)
                return;

            Vector2Int dir = Vector2Int.zero;
            if (Mathf.Abs(dragDelta.x) > Mathf.Abs(dragDelta.y))
                dir = dragDelta.x > 0 ? Vector2Int.right : Vector2Int.left;
            else
                dir = dragDelta.y > 0 ? Vector2Int.up : Vector2Int.down;

            boardInput.TrySwapTiles(tileView.Data.GridPosition, dir);

            isDragging = false;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isDragging = false;
        }

        private void CheckDoubleTap()
        {
            float currentTime = Time.time;
            if (currentTime - lastTapTime < doubleTapTimeThreshold)
            {
                tapCount++;
                if (tapCount == 2)
                {
                    HandleDoubleTap();
                    tapCount = 0;
                }
            }
            else
            {
                tapCount = 1;
            }
            lastTapTime = currentTime;
        }

        private void HandleDoubleTap()
        {
            isDragging = false;
            boardInput.AttemptPowerTrigger(tileView);
        }

        private bool IsInputAllowed()
        {
            return boardInput != null && !boardInput.IsProcessingTiles && !boardInput.InputBlocked && tileView.Data.State == TileState.Normal;
        }
    }
}
