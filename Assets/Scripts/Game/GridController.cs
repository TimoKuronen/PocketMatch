using DG.Tweening;
using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;
using Cysharp.Threading.Tasks;

public class GridController : MonoBehaviour, IGridController
{
    [Header("Settings")]
    [SerializeField] private GridControllerSettings settings;
    [SerializeField] private PowerVfxSettings powerVfxSettings;
    [SerializeField] private RectTransform tileContainer;

    private TileData[,] gridData;
    private TileView[,] gridViews;
    private CommandInvoker commandInvoker;
    private MatchResolver matchResolver;
    private MapData mapData;
    private TilePoolManager tilePoolManager;
    private BoardStateEvaluator boardStateEvaluator;
    private IGameSessionService gameSessionService;
    private IEffectService effectService;

    private int width;
    private int height;
    private float tileSize;
    private Vector2Int? lastMovedTilePosition;

    public bool IsBoardInitialized { get; private set; } = false;
    public bool IsProcessingTiles { get; private set; }
    public MatchFinder MatchFinder { get; private set; }
    public GridContext GridContext { get; private set; }
    public BoardStateEvaluator BoardEvaluator => boardStateEvaluator;

#if UNITY_EDITOR
    /// <summary>For editor validation only: data and view arrays + dimensions.</summary>
    public TileData[,] GridDataForValidation => gridData;
    public TileView[,] GridViewsForValidation => gridViews;
    public int GridWidthForValidation => width;
    public int GridHeightForValidation => height;
#endif

    public event Action TileDrop;
    public event Action ActionTaken;
    public event Action TileMoved;
    public event Action TileSwapped;
    public event Action TileSwapError;
    public event Action<TileData> TileDestroyed;
    public event Action TilesDestroyed;
    public event Action<TileData[,]> BoardUpdated;
    public event Action<TileData> PowerTileCreated;
    public event Action OnBoardShuffle;

    [Inject]
    public void Construct(IGameSessionService gameSessionService, IEffectService effectService)
    {
        this.gameSessionService = gameSessionService;
        this.effectService = effectService;
    }

    private void RaiseTileDestroyed(TileData tile)
    {
        TileDestroyed?.Invoke(tile);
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

        tileSize = settings.tileSize;

        await UniTask.WaitUntil(() => GameSignals.IsSessionLoaded, cancellationToken: token);

        commandInvoker = new CommandInvoker(token);

        tilePoolManager = new TilePoolManager(
            settings.normalTilePrefab,
            settings.blockedTilePrefab,
            settings.breakableTilePrefab,
            tileContainer,
            this
        );

        mapData = gameSessionService.CurrentMapData;
        foreach (var error in MapDataValidator.Validate(mapData))
            Debug.LogError($"{mapData.name}: {error}", mapData);

        width = mapData.width;
        height = mapData.height;
        MatchFinder = new MatchFinder(width, height);

        GenerateGrid();
        CenterCameraOnGrid();

        GridContext = new GridContext(
            gridData,
            gridViews,
            width,
            height,
            tilePoolManager,
            commandInvoker,
            RaiseTileDestroyed,
            new BoardTiming(),
            () => TilesDestroyed?.Invoke()
        );
        GridContext.GridController = this;
        GridContext.EffectService = effectService;
        GridContext.PowerVfxSettings = powerVfxSettings;

        matchResolver = new MatchResolver(GridContext, MatchFinder, GridToUIPos,
            () => GridHelperMethods.GetRandomTileType(mapData));
        matchResolver.TileDropped += () => TileDrop?.Invoke();
        matchResolver.MatchesDestroying += () => TileSwapped?.Invoke();
        matchResolver.PowerTileCreated += tile => PowerTileCreated?.Invoke(tile);

        boardStateEvaluator = new BoardStateEvaluator(gridData, gridViews, width, height, this);

        await UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: token);

        BoardUpdated?.Invoke(gridData);
        BoardDebugHooks.NotifyBoardInitialized(this, gridData);
        IsBoardInitialized = true;
    }

    public void TrySwapTiles(Vector2Int origin, Vector2Int dir)
    {
        Vector2Int target = origin + dir;

        if (!GridHelperMethods.IsInsideGrid(target, width, height) || IsProcessingTiles)
            return;

        var tileA = gridData[origin.x, origin.y];
        var tileB = gridData[target.x, target.y];

        if (tileA == null || tileB == null || tileB.State != TileState.Normal)
            return;

        var viewA = gridViews[origin.x, origin.y];
        var viewB = gridViews[target.x, target.y];

        Vector2 origPosA = viewA.RectTransform.anchoredPosition;
        Vector2 origPosB = viewB.RectTransform.anchoredPosition;

        IsProcessingTiles = true;
        commandInvoker.AddCommand(new SwapCommand(viewA, viewB, origPosA, origPosB));
        commandInvoker.ExecuteAll();

        CheckSwapMatchAsync(origin, target, tileA, tileB, viewA, viewB, origPosA, origPosB).Forget();
    }

    public void AttemptPowerTrigger(TileView tileView)
    {
        if (tileView == null || tileView.Data == null || IsProcessingTiles)
            return;

        if (tileView.Data.Power == TilePower.None)
        {
            TileSwapError?.Invoke();
            return;
        }

        IsProcessingTiles = true;
        ActionTaken?.Invoke();
        ResolvePowersAsync(new List<(TileData, TileType)> { (tileView.Data, TileType.None) }).Forget();
    }

    public void SwapTilesInData(Vector2Int origin, Vector2Int target, TileData tileA, TileData tileB)
    {
        gridData[origin.x, origin.y] = tileB;
        gridData[target.x, target.y] = tileA;

        var viewA = gridViews[origin.x, origin.y];
        var viewB = gridViews[target.x, target.y];

        gridViews[origin.x, origin.y] = viewB;
        gridViews[target.x, target.y] = viewA;

        GridHelperMethods.UpdateTilePosition(tileA, viewA, target);
        GridHelperMethods.UpdateTilePosition(tileB, viewB, origin);
    }

    public async UniTask MatchCycleAsync()
    {
        IsProcessingTiles = true;

        try
        {
            await matchResolver.ResolveAsync(lastMovedTilePosition, this.GetCancellationTokenOnDestroy());
        }
        finally
        {
            lastMovedTilePosition = null;
            IsProcessingTiles = false;
        }

        BoardUpdated?.Invoke(gridData);
        BoardDebugHooks.NotifyBoardUpdated(this, gridData);

        var moves = boardStateEvaluator.CountPotentialMoves();
        if (moves.TotalMoves == 0)
        {
            Debug.Log($"No moves left! (Swaps: {moves.SwapMoveCount}, Power: {moves.PowerTileMoveCount})");

            // Input stays locked through the shuffle; the cycle it ends with releases the flag.
            IsProcessingTiles = true;
            try
            {
                OnBoardShuffle?.Invoke();
                BoardDebugHooks.NotifyBoardShuffled(this, gridData);
                boardStateEvaluator.ShuffleBoard();
            }
            catch
            {
                IsProcessingTiles = false;
                throw;
            }
        }
    }

    public Vector2 GridToUIPos(Vector2Int gridPos)
    {
        float boardWidth = width * tileSize;
        float boardHeight = height * tileSize;

        float offsetX = -tileContainer.pivot.x * tileContainer.rect.width + (tileContainer.rect.width - boardWidth) / 2f;
        float offsetY = -tileContainer.pivot.y * tileContainer.rect.height + (tileContainer.rect.height - boardHeight) / 2f;

        float x = gridPos.x * tileSize + offsetX + tileSize / 2f;
        float y = gridPos.y * tileSize + offsetY + tileSize / 2f;

        return new Vector2(x, y);
    }

    public void DestroyTargetTile(Vector2Int origin)
    {
        List<Vector2Int> flatMatches = new();
        flatMatches.Add(origin);

        TileSwapped?.Invoke();

        commandInvoker.AddCommand(new DestroyCommand(flatMatches, gridViews, gridData, tilePoolManager, RaiseTileDestroyed, GridContext, onDestroyBatch: () => TilesDestroyed?.Invoke()));
        commandInvoker.ExecuteAll();

        MatchCycleAsync().Forget();
    }

    private async UniTask CheckSwapMatchAsync(Vector2Int origin, Vector2Int target, TileData tileA, TileData tileB, TileView viewA, TileView viewB, Vector2 origPosA, Vector2 origPosB)
    {
        var token = this.GetCancellationTokenOnDestroy();
        IsProcessingTiles = true;
        TileMoved?.Invoke();

        await UniTask.Delay(TimeSpan.FromSeconds(0.2f), cancellationToken: token);

        var tempGridData = gridData.Clone() as TileData[,];
        tempGridData[origin.x, origin.y] = tileB;
        tempGridData[target.x, target.y] = tileA;

        if (tileA.Power != TilePower.None || tileB.Power != TilePower.None)
        {
            SwapTilesInData(origin, target, tileA, tileB);
            ActionTaken?.Invoke();

            var powers = new List<(TileData, TileType)>(2);
            if (tileA.Power != TilePower.None)
                powers.Add((tileA, tileB.Type));

            if (tileB.Power != TilePower.None)
                powers.Add((tileB, tileA.Type));

            ResolvePowersAsync(powers).Forget();
            return;
        }

        var matches = MatchFinder.GetMatchGroups(tempGridData);
        if (matches.Count > 0)
        {
            SwapTilesInData(origin, target, tileA, tileB);
            lastMovedTilePosition = target;
            MatchCycleAsync().Forget();
            ActionTaken?.Invoke();
        }
        else
        {
            TileSwapError?.Invoke();
            var revertCommand = new SwapCommand(viewA, viewB, origPosB, origPosA, Ease.OutBack);
            await revertCommand.ExecuteAsync(token);
            IsProcessingTiles = false;
        }
    }

    /// <summary>
    /// Triggers every given power first, then resolves the board once, so simultaneous powers never run
    /// two match cycles on the same board.
    /// </summary>
    private async UniTask ResolvePowersAsync(List<(TileData tile, TileType matchedWith)> powers)
    {
        var token = this.GetCancellationTokenOnDestroy();
        IsProcessingTiles = true;

        try
        {
            foreach (var (tile, matchedWith) in powers)
                GridContext.TriggerTilePower(tile.GridPosition, matchedWith);

            await matchResolver.DrainCommandsAsync(token);

            commandInvoker.AddCommand(matchResolver.CreateGravityCommand());
            await matchResolver.DrainCommandsAsync(token);
        }
        catch
        {
            IsProcessingTiles = false;
            throw;
        }

        await MatchCycleAsync();
    }

    private void GenerateGrid()
    {
        ClearBoard();

        gridData = LevelBuilder.BuildLevelFromMapData(mapData);
        gridViews = new TileView[gridData.GetLength(0), gridData.GetLength(1)];
        int w = gridData.GetLength(0);
        int h = gridData.GetLength(1);

        bool hasMatches = true;
        bool hasPotentialMoves = false;
        int safeguard = 200;

        while ((hasMatches || !hasPotentialMoves) && safeguard > 0)
        {
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    var data = gridData[x, y];
                    if (data == null || data.State != TileState.Normal) continue;
                    data.Type = GridHelperMethods.GetRandomTileType(mapData);
                }
            }

            hasMatches = MatchFinder.GetMatchGroups(gridData).Count > 0;
            hasPotentialMoves = GridHelperMethods.HasPotentialMoves(gridData, w, h);
            safeguard--;
        }

        if (safeguard <= 0)
        {
            Debug.LogWarning("GenerateGrid safeguard hit: could not get board with no matches and at least one possible move.");
        }

        if (tileSize <= 0)
        {
            tileSize = settings.normalTilePrefab.GetComponent<RectTransform>().sizeDelta.x;
        }

        LevelBuilder.SpawnGridViews(gridData, gridViews, tilePoolManager, tileContainer, this);
        LevelBuilder.SpawnGridFrames(width, height, settings.tileFramePrefab, tileContainer, this);
    }

    private void ClearBoard()
    {
        if (gridViews != null)
        {
            for (int x = 0; x < gridViews.GetLength(0); x++)
            {
                for (int y = 0; y < gridViews.GetLength(1); y++)
                {
                    var view = gridViews[x, y];
                    if (view != null && view.Data != null)
                        tilePoolManager.Release(view);
                }
            }
        }

        gridData = null;
        gridViews = null;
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