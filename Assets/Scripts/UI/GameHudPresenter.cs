using System;
using VContainer.Unity;

/// <summary>
/// Play-scene HUD presenter; binds after session load and pushes win, lose, and pause overlays onto the menu stack.
/// </summary>
public class GameHudPresenter : IStartable, IDisposable
{
    private readonly IGameHudView view;
    private readonly ILevelManager levelManager;
    private readonly IGameSessionService gameSessionService;
    private readonly IEconomyService economyService;
    private readonly MenuStackManager menuStackManager;
    private readonly IWinView winView;
    private readonly ILoseView loseView;
    private readonly IPauseSettingsView settingsView;

    public GameHudPresenter(
        IGameHudView view,
        ILevelManager levelManager,
        IGameSessionService gameSessionService,
        IEconomyService economyService,
        MenuStackManager menuStackManager,
        IWinView winView,
        ILoseView loseView,
        IPauseSettingsView settingsView)
    {
        this.view = view;
        this.levelManager = levelManager;
        this.gameSessionService = gameSessionService;
        this.economyService = economyService;
        this.menuStackManager = menuStackManager;
        this.winView = winView;
        this.loseView = loseView;
        this.settingsView = settingsView;
    }

    public void Start()
    {
        view.SettingsClicked += OnSettingsClicked;
        levelManager.LevelLoaded += InitializeAfterLevelLoaded;
        levelManager.OnVictoryConditionsUpdated += HandleVictoryConditionUpdate;
        levelManager.OnLevelContinued += OnLevelContinued;
        levelManager.OnLevelWon += OnLevelWon;
        levelManager.OnLevelLost += OnLevelLost;
        economyService.OnBalanceChanged += OnWalletBalanceChanged;

        if (levelManager.Objectives != null)
            InitializeAfterLevelLoaded();
    }

    private void InitializeAfterLevelLoaded()
    {
        view.SetLevelIndex(gameSessionService.ActiveLevelIndex + 1);
        view.InitializeVictoryConditions(levelManager.Objectives, levelManager.MovesRemaining);
        view.ShowVictoryConditions();
        view.SetGameAreaVisible(true);
        UpdateWalletBalance();
        UpdateMoves();
    }

    private void HandleVictoryConditionUpdate()
    {
        UpdateMoves();
        view.UpdateVictoryConditions(levelManager.Objectives, levelManager.MovesRemaining);
    }

    private void OnLevelContinued()
    {
        view.ShowVictoryConditions();
        view.SetGameAreaVisible(true);
        UpdateMoves();
        UpdateWalletBalance();
        view.UpdateVictoryConditions(levelManager.Objectives, levelManager.MovesRemaining);
    }

    private void OnLevelWon()
    {
        view.HideVictoryConditions();
        view.SetGameAreaVisible(false);
        if (winView is IMenu menu)
            menuStackManager.PushMenu(menu);
    }

    private void OnLevelLost()
    {
        UpdateWalletBalance();
        if (loseView is IMenu menu)
            menuStackManager.PushMenu(menu);
    }

    private void OnWalletBalanceChanged(int balance)
    {
        view.SetWalletBalance(balance);
    }

    private void OnSettingsClicked()
    {
        if (menuStackManager.HasMenuOfType(MenuType.PauseMenu))
        {
            menuStackManager.PopMenuOfType(MenuType.PauseMenu);
            return;
        }

        if (!menuStackManager.CanOpenMenu())
            return;

        if (settingsView is IMenu menu)
            menuStackManager.PushMenu(menu);
    }

    private void UpdateMoves()
    {
        view.SetMoves(levelManager.MovesRemaining);
    }

    private void UpdateWalletBalance()
    {
        view.SetWalletBalance(economyService.Balance);
    }

    public void Dispose()
    {
        view.SettingsClicked -= OnSettingsClicked;
        levelManager.LevelLoaded -= InitializeAfterLevelLoaded;
        levelManager.OnVictoryConditionsUpdated -= HandleVictoryConditionUpdate;
        levelManager.OnLevelContinued -= OnLevelContinued;
        levelManager.OnLevelWon -= OnLevelWon;
        levelManager.OnLevelLost -= OnLevelLost;
        economyService.OnBalanceChanged -= OnWalletBalanceChanged;
    }
}
