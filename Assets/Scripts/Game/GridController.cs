using System;
using UnityEngine;
using VContainer;
using Cysharp.Threading.Tasks;
using PocketMatch.Game.Commands;
using PocketMatch.Game.Effects;
using PocketMatch.Game.Rules;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    /// <summary>Scene side of the board: builds it from the level data and frames it with the camera.</summary>
    public class GridController : MonoBehaviour
    {
        private const float StartDelay = 0.5f;

        [Header("Settings")]
        [SerializeField] private GridControllerSettings settings;
        [SerializeField] private PowerVfxSettings powerVfxSettings;
        [SerializeField] private RectTransform tileContainer;

        private IGameSessionService gameSessionService;
        private IEffectService effectService;
        private IBoardShaker boardShaker;
        private BoardController board;

        private int width;
        private int height;
        private float tileSize;

    #if UNITY_EDITOR
        public BoardController Board => board;
    #endif

        [Inject]
        public void Construct(
            IGameSessionService gameSessionService,
            IEffectService effectService,
            IBoardShaker boardShaker,
            BoardController board)
        {
            this.gameSessionService = gameSessionService;
            this.effectService = effectService;
            this.boardShaker = boardShaker;
            this.board = board;
        }

        private void Start()
        {
            StartAsync().Forget();
        }

        private async UniTask StartAsync()
        {
            var token = this.GetCancellationTokenOnDestroy();
            if (settings == null)
            {
                Debug.LogError("GridControllerSettings is not assigned!");
                return;
            }

            await UniTask.WaitUntil(() => gameSessionService.IsSessionLoaded, cancellationToken: token);

            var mapData = gameSessionService.CurrentMapData;
            foreach (var error in MapDataValidator.Validate(mapData))
                Debug.LogError($"{mapData.name}: {error}", mapData);

            width = mapData.width;
            height = mapData.height;
            tileSize = settings.tileSize > 0
                ? settings.tileSize
                : settings.normalTilePrefab.GetComponent<RectTransform>().sizeDelta.x;

            Func<TileType> nextTileType = () => GridHelperMethods.GetRandomTileType(mapData);
            var data = LevelBuilder.BuildLevelFromMapData(mapData);
            if (!BoardGenerator.RandomizeUntilPlayable(data, new MatchFinder(width, height), nextTileType))
                Debug.LogWarning("Could not generate a board with no matches and at least one possible move.");

            var pool = new TilePoolManager(
                settings.normalTilePrefab,
                settings.blockedTilePrefab,
                settings.breakableTilePrefab,
                tileContainer,
                board);

            var views = new TileView[width, height];
            LevelBuilder.SpawnGridViews(data, views, pool, tileContainer, GridToUIPos);
            LevelBuilder.SpawnGridFrames(width, height, settings.tileFramePrefab, tileContainer, GridToUIPos);
            CenterCameraOnGrid();

            var context = new GridContext(
                data,
                views,
                pool,
                new CommandInvoker(token),
                new BoardTiming(),
                GridToUIPos,
                effectService,
                powerVfxSettings,
                boardShaker);
            board.Initialize(context, nextTileType, token);

            await UniTask.Delay(TimeSpan.FromSeconds(StartDelay), cancellationToken: token);

            board.MarkReady();
        }

        private Vector2 GridToUIPos(Vector2Int gridPos)
        {
            float boardWidth = width * tileSize;
            float boardHeight = height * tileSize;

            float offsetX = -tileContainer.pivot.x * tileContainer.rect.width + (tileContainer.rect.width - boardWidth) / 2f;
            float offsetY = -tileContainer.pivot.y * tileContainer.rect.height + (tileContainer.rect.height - boardHeight) / 2f;

            float x = gridPos.x * tileSize + offsetX + tileSize / 2f;
            float y = gridPos.y * tileSize + offsetY + tileSize / 2f;

            return new Vector2(x, y);
        }

        private void CenterCameraOnGrid()
        {
            float gridWidth = width * tileSize;
            float gridHeight = height * tileSize;
            Vector3 centerPos = new Vector3(gridWidth / 2f - tileSize / 2f, gridHeight / 2f - tileSize / 2f, -10f);

            Camera.main.transform.position = centerPos;
            Camera.main.orthographic = true;
            Camera.main.orthographicSize = Mathf.Max(gridWidth, gridHeight) - 1;
        }
    }
}
