# Architecture

One-page overview of the PocketMatch client.

## Scene and boot flow

Build order:

1. `Loader` — cold-start hub, progress UI, optional interstitial gate
2. `MainMenu` — meta / menu presenters
3. `PlayScene` — Match-3 gameplay

Typical transitions:

```text
Cold start
  -> Loader (bootstrap services live here)
  -> MainMenu
  -> Loader
  -> PlayScene
  -> Loader (win path may show interstitial)
  -> PlayScene or MainMenu
```

`SceneLoader` (`ISceneLoader`) runs every transition. `LoaderEntry` is the loader scene's scope: it creates the app-wide scope at cold start, fills the progress bar, and starts the pending load.

In the Unity Editor, `EditorBootstrapper` (Editor assembly) forces Play Mode to start from `Loader` when the open scene is in the build list, and `SceneLoader` reads the scene that was open from `SessionState`.

```mermaid
flowchart LR
  Bootstrap[BootstrapLifetimeScope]
  Loader[Loader scene]
  Menu[MainMenu + MenuLifetimeScope]
  Play[PlayScene + GameLifetimeScope]
  Bootstrap --> Loader
  Loader --> Menu
  Menu --> Loader
  Loader --> Play
  Play --> Loader
```

## DI scopes

| Scope | Lifetime | Responsibilities |
|-------|----------|------------------|
| `BootstrapLifetimeScope` | `DontDestroyOnLoad` singleton | Save, economy, analytics and consent, audio, ads, localization, Unity Gaming Services, remote tunables, scene loading, level events, level selection |
| `MenuLifetimeScope` | Main menu scene | Menu presenters and views |
| `GameLifetimeScope` | Play scene | Session, level rules, level earnings, continue, HUD presenters, board |
| `LoaderEntry` | Loader scene | Progress bar, start of the pending load |

Services register through VContainer with constructor injection; scene components receive their dependencies through an `[Inject]` method.

## Code layout

Scripts sit under `Assets/Scripts/`, one folder per feature. A folder's namespace is `PocketMatch.` followed by its path, so `Assets/Scripts/Game/Commands/` is `PocketMatch.Game.Commands`.

| Folder | Holds |
|--------|-------|
| `Game/` | Board, session, level flow, scene components; subfolders `Commands/`, `Effects/`, `TilePowers/`, `Performance/` |
| `Game/Rules/` | Match detection, potential moves, board generation, level data and validation, objectives |
| `UI/` | Menu stack; `Views/` for views and `Presenters/` for presenters and level navigation |
| `Economy/` | Wallet, level earnings, continue offer |
| `Save/` | Local save, cloud save provider, conflict resolution, level progress |
| `Monetization/` | Ad service, controllers, retry policy, simulation |
| `Analytics/` | Event dictionary, service, consent, transport |
| `Audio/`, `Localization/`, `Backend/` | Cue-based audio, localization lookup, Unity Gaming Services and remote tunables |
| `SceneLoading/`, `DI/` | Scene transitions and the VContainer scopes |
| `Diagnostics/` | Debug panel, ad diagnostics, build info |

Four assemblies enforce the layering:

| Assembly | Folder | References |
|----------|--------|------------|
| `PocketMatch.Core` | `Assets/Scripts/Game/Rules/` | Engine only: no UI, DOTween, SDK, or other first-party assembly |
| `PocketMatch.Runtime` | `Assets/Scripts/` | Core, VContainer, UniTask, DOTween, Addressables, UI, Unity Gaming Services, LevelPlay, Localization |
| `PocketMatch.Editor` | `Assets/Editor/` | Core and Runtime; Editor platform only |
| `PocketMatch.Tests` | `Assets/Tests/` | Core, Runtime, and Editor; Edit Mode tests |

Runtime never references the Editor assembly. The Editor's play-mode start hook hands the open scene's name to `SceneLoader` through `SessionState`. DOTween's extension modules compile as their own `DOTween.Modules` assembly so the first-party assemblies can use them.

## Core services

| Service | Responsibility |
|---------|----------------|
| `SaveService` | Obfuscated local save (`save.dat`, AES through `SaveCrypto`) and cloud sync through `ICloudSaveProvider` |
| `LevelProgressService` | Advances the unlocked level when the frontier level is won, then saves; replays and the level cap leave it unchanged |
| `EconomyService` | Wallet ledger (`PlayerData.coins`), spend/add, save trigger, balance events |
| `LevelEarningsService` | Per-attempt earnings from gameplay (power tiles, unused-move bonus) |
| `LevelContinueService` | Lose-menu continue gate (once per attempt); applies `ShopOffer` rewards |
| `AnalyticsService` | Maps level and economy events to analytics names; queues and delivers them through `IAnalyticsTransport` (`UgsAnalyticsTransport`, gated by `IAnalyticsConsent`) |
| `UgsInitializer` | Initializes Unity Gaming Services once, with the development or production environment |
| `AdsService` | LevelPlay `IAdsService` facade over per-format controllers (banner, interstitial, rewarded), SDK init, and a retry policy shared by the banner, interstitial, and rewarded controllers |
| `SimulatedAdsService` | `IAdsService` that produces ad outcomes locally; Editor and development builds only |
| `AudioService` | Cue-based SFX |
| `EffectService` | VFX pooling and playback under the canvas marked by `VfxCanvasRoot` |

Optional SDK and save configuration load from gitignored files under `Assets/StreamingAssets/`.

## Board command cycle

Board mutations run through an async command queue:

- `ICommand` / `CommandInvoker` serialize `ExecuteAsync` work; a failing command clears the queue so the board is released
- Gameplay commands include `SwapCommand`, `DestroyCommand`, `GravityCommand`, `CreatePowerTileCommand`, and `StaggeredDestroyCommand`
- `GridController` is the scene component: it builds the board from the level data and frames the camera
- `BoardController` handles player actions (swaps, power triggers); `MatchResolver` runs the match cycle (gravity, matches, power tile creation, destruction) until the board is stable
- Listeners use `IBoardEvents`, input and menus use `IBoardInput` and `IBoardState`, and commands and tile powers work on a `GridContext`
- `DestroyCommand` and `StaggeredDestroyCommand` share `DestroyCommandBase`, which collects chain powers, clears the cells, and triggers the powers; each adds its own animation
- Runs of three or more that share a tile (L, T, cross) form one match; runs that only touch are separate matches
- Commands pace themselves through `IBoardTiming`, so Edit Mode tests run the real commands without animation waits, and a destroyed scene cancels the queue
- Board size, obstacles, colors, and the move limit come from the level's `MapData`; `MapDataValidator` rejects layouts with cells that can never be refilled
- Power tiles caught in a match queue their own destroy commands, which drain before gravity; a double tap or a power swap locks input, costs one move, and resolves the board once
- `PotentialMoves` finds the moves left (power tiles and match-making swaps). With none, `BoardShuffler` rearranges the colors until the board is playable; input stays locked until the shuffle's match cycle ends
- `LevelObjectives` holds what is left to clear in an attempt; `MapData` assets are only read

## Ads

| Format | Placement | Behavior |
|--------|-----------|----------|
| Banner | Bottom center | Shown on the main menu when loaded; hidden when a level starts |
| Interstitial | Loader transitions | Tried when leaving the win screen, to the next level or the main menu |
| Rewarded | Lose menu continue | Opt-in; extra moves granted only on a confirmed reward. One continue (coins or ad) per attempt; repeat taps while the ad is up are ignored |

Editor builds and debug builds register `DebugAdsService`, which routes each call to `SimulatedAdsService` while simulation is on (always in the Editor) and to `AdsService` otherwise; simulated banner, interstitial, and rewarded outcomes need no network, and the rewarded outcome is selectable. Release builds register `AdsService` alone, so the ad controllers carry no simulation branches. Debug builds also expose an ads report that checks the local configuration and lists per-format load state and the last load error. Device builds initialize LevelPlay when local ad configuration is present, waiting for a network connection if the device starts offline. A banner that finishes loading after it was hidden stays hidden. The rewarded unit is optional there: without it the ad continue stays unavailable on device. Ad failure paths (including rewarded no-fill) log a warning and continue scene flow, and the Loader waits for ads with timeouts so they never block loading; a failed rewarded show turns the ad option off for that lose screen.

## Save

- Local save is obfuscated JSON at `Application.persistentDataPath/save.dat`: AES with a random IV per write, keyed from `save-config.json`. The key ships with the app, so this deters casual editing and is not a security boundary. Release builds made in the Editor require that file; development builds and batch mode builds fall back to a development key. `AtomicFile` writes a temporary file and swaps it in, keeping the previous file as `save.dat.bak`; a load that cannot read `save.dat` falls back to the backup
- `PlayerData.meta.saveVersion` is the schema version; `SaveService` runs `DataMigrator` when on-disk schema lags `SaveService.CurrentSaveVersion`
- **Cloud sync:** `SaveService` talks to `ICloudSaveProvider`; `UgsCloudSaveProvider` stores the save as one JSON item in Unity Cloud Save after an anonymous Unity Authentication sign-in, in the same Unity Gaming Services environment as analytics. The sign-in persists per install
- **Conflict policy (no merge):** `SaveConflictResolver` compares the first cloud download with the local save. The copy with more levels unlocked wins; equal progress goes to the newer `meta.lastSaveTime`. A winning cloud copy replaces the in-memory and on-disk save and raises `ISaveService.PlayerDataReplaced`, which `EconomyService` turns into a balance update; a winning local copy is uploaded. Saves upload only after that first comparison, so a fresh local save cannot overwrite a better cloud copy. Upload and init failures leave the local save intact and set `ISaveService.CloudSyncStatus`
- `PlayerData.coins` is the wallet field; all mutations go through `EconomyService`

## UI

Screens follow MVP: a presenter subscribes to a view interface (`IWinView`, `ILoseView`, `IPauseSettingsView`, `ILevelSelectView`, `IMainMenuSettingsView`) and to the services it needs. Overlay views are `IMenu`s that `MenuStackManager` layers, and each overlay presenter pushes its own view: `WinPresenter` on a win, `LosePresenter` on a loss, `PauseSettingsPresenter` from the HUD settings button. `LevelNavigation` holds the exits shared by the overlays: restart, next level, and the confirmed return to the main menu.

Events are named for what happened (`LevelWon`, `BalanceChanged`, `MenuOpened`); handler methods keep the `On` prefix.

## Economy

```text
LevelEarningsService (game-scoped, ephemeral)
  -> computes attempt earnings on win
  -> ILevelEvents.LevelCompleted
EconomyService (bootstrap singleton)
  -> AddCoins on win / TrySpendCoins on purchases
  -> SaveService.Save()
LevelContinueService (game-scoped)
  -> TryContinueWithCoins via ShopOffer asset
  -> LevelManager.GrantExtraMoves (resume without scene reload)
```

| Data | Location |
|------|----------|
| Wallet | `PlayerData.coins` |
| Continue offer | `Assets/_Project/Scriptables/Resources/ContinueExtraMoves.asset` (loaded via `Resources.Load("ContinueExtraMoves")`) |
| Attempt earnings | `LevelEarningsService` only; not persisted until win |

Win UI shows coins earned this level; HUD and lose panel show wallet balance (`x N`). Objectives and moves stay visible on fail so the player can judge whether continue is worthwhile.

Continue is once per attempt, paid with coins or by watching a rewarded ad.

## Live-service hooks

| Hook | Entry point |
|------|-------------|
| Level start / complete / fail | `ILevelEvents` → `AnalyticsService` |
| Coins earned | `ILevelEvents.LevelCompleted` → `EconomyService.AddCoins` |
| Coins spent | `EconomyService.TrySpendCoins` → `CoinsSpent` → `coins_spent` |
| Lose continue | `LosePresenter` → `LevelContinueService` → `EconomyService` or `AdsService.ShowRewardedAdAsync` → `LevelManager.GrantExtraMoves` |
| Interstitial gate | `WinPresenter` → `LevelNavigation` → `ITunables.InterstitialsEnabled` → `ISceneLoader.ShowInterstitialThenContinue` |
| Banner | `MainMenuPresenter` shows; `LevelSelectPresenter` and interstitial show hide |

## Remote tunables

`ITunables` exposes four values: continue coin cost, continue extra moves, an interstitial on/off flag, and the level 1 move limit. `UgsTunables` starts from the last cached payload (`tunables_cache.json`, atomic write) or the defaults in `TunableValues`, then fetches Unity Remote Config in the background once `UgsInitializer.EnsureSignedInAsync` completes. Each key is read independently: a missing, wrongly typed, or out-of-range value keeps its previous value. A fetch replaces the live values, which scoped consumers read when a level scene loads (`GameLifetimeScope` builds the continue offer from a copy of the offer asset, `LevelManager` applies the level 1 limit to the attempt's move count), so a level attempt never changes mid-play.

## Localization

- Package: `com.unity.localization` with locales `en` (source) and `es`
- Player-facing copy lives in the `UI` String Table Collection (`ui.*` keys); placeholders use indexed `{0}`
- Runtime lookup goes through `ILocalizationService` / `LocalizationService` (bootstrap singleton)
- Static TMP chrome uses `LocalizedTmpLabel`; loader progress text and dynamic HUD/dialog copy also resolve through the same service
- Empty or missing `es` cells fall back to `en` (no player-facing MISSING text)
- Spanish Locale asset carries **Fallback Locale** metadata pointing at English; String Database **Use Fallback** is enabled
- Startup locale: device/system via Unity selectors, with `en` fallback
- Editor Play Mode: Game View locale dropdown (Unity Localization, on by default)
- Localizer interchange uses the Unity String Table CSV format only, exported to and imported from `Assets/Localization/Export/{TableCollectionName}.csv` by Editor tooling. Catalog JSON stays out of this repo.

## Related docs

- [Analytics events](analytics-events.md)
- [Third-party attribution](third-party.md)
