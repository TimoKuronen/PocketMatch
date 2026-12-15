using System;
using VContainer.Unity;

public class WinPresenter : IStartable, IDisposable
{
    private readonly IWinView view;
    private readonly MenuStackManager menuStackManager;
    private readonly IAdsService adsService;
    private readonly ILevelEarningsService levelEarningsService;
    private readonly ILevelManager levelManager;
    private readonly IGameSessionService gameSessionService;
    private readonly ConfirmationDialog confirmationDialog;
    private readonly ILocalizationService localization;
    private readonly ITunables tunables;
    private readonly ILevelRequest levelRequest;
    private readonly ISceneLoader sceneLoader;

    public WinPresenter(
        IWinView view,
        MenuStackManager menuStackManager,
        IAdsService adsService,
        ILevelEarningsService levelEarningsService,
        ILevelManager levelManager,
        IGameSessionService gameSessionService,
        ConfirmationDialog confirmationDialog,
        ILocalizationService localization,
        ITunables tunables,
        ILevelRequest levelRequest,
        ISceneLoader sceneLoader)
    {
        this.levelRequest = levelRequest;
        this.sceneLoader = sceneLoader;
        this.view = view;
        this.menuStackManager = menuStackManager;
        this.adsService = adsService;
        this.levelEarningsService = levelEarningsService;
        this.levelManager = levelManager;
        this.gameSessionService = gameSessionService;
        this.confirmationDialog = confirmationDialog;
        this.localization = localization;
        this.tunables = tunables;
    }

    public void Start()
    {
        view.NextLevelClicked += OnNextLevelClicked;
        view.MainMenuClicked += OnMainMenuClicked;
        levelManager.OnLevelWon += OnLevelWon;
    }

    private void OnLevelWon()
    {
        var earnings = levelEarningsService.GetLevelEarnings(levelManager.MovesRemaining).Total;
        view.SetEarnedCoins(earnings);
        view.SetNextLevelButtonVisible(!gameSessionService.IsLevelCapReached);
    }

    private void OnNextLevelClicked()
    {
        menuStackManager.PopMenu();
        levelRequest.Request(gameSessionService.ActiveLevelIndex + 1);
        LoadScene(GameScene.PlayScene);
    }

    private void OnMainMenuClicked()
    {
        if (!menuStackManager.CanOpenMenu())
            return;

        confirmationDialog.Setup(localization.Get(LocalizationKeys.CommonConfirmMainMenu), () =>
        {
            menuStackManager.ClearStack();
            LoadScene(GameScene.MainMenu);
        });
        menuStackManager.PushMenu(confirmationDialog);
    }

    private void LoadScene(GameScene scene)
    {
        if (tunables.InterstitialsEnabled)
            sceneLoader.ShowInterstitialThenContinue(adsService, scene);
        else
            sceneLoader.Load(scene);
    }

    public void Dispose()
    {
        view.NextLevelClicked -= OnNextLevelClicked;
        view.MainMenuClicked -= OnMainMenuClicked;
        levelManager.OnLevelWon -= OnLevelWon;
    }
}
