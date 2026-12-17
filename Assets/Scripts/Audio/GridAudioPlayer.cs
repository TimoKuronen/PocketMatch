using UnityEngine;
using VContainer;
using PocketMatch.Game.Rules;
using PocketMatch.Game;

namespace PocketMatch.Audio
{
    public class GridAudioPlayer : MonoBehaviour
    {
        [SerializeField] private AudioCue tileMoveAudio;
        [SerializeField] private AudioCue tileHitAudio;
        [SerializeField] private AudioCue tileMatchAudio;
        [SerializeField] private AudioCue tileSwitchErrorAudio;
        [SerializeField] private AudioCue tileDestroyAudio;
        [SerializeField] private AudioCue tileLineDestroyerAudio;
        [SerializeField] private AudioCue tileBombAudio;
        [SerializeField] private AudioCue tileRainbowAudio;
        [SerializeField] private AudioCue powerTileCreationAudio;
        [SerializeField] private AudioCue levelWonAudio;
        [SerializeField] private AudioCue levelLostAudio;
        [SerializeField] private AudioCue shuffleAudio;

        private AudioSource audioSource;
        private AudioSource hitAudioSource;
        private IAudioService audioService;
        private ILevelManager levelManager;
        private IBoardEvents boardEvents;

        [Inject]
        public void Construct(IAudioService audioService, ILevelManager levelManager, IBoardEvents boardEvents)
        {
            this.audioService = audioService;
            this.levelManager = levelManager;
            this.boardEvents = boardEvents;
        }

        public void Start()
        {
            audioSource = GetComponent<AudioSource>();
            hitAudioSource = gameObject.AddComponent<AudioSource>();
            hitAudioSource.playOnAwake = false;

            if (boardEvents != null)
                SubscribeToBoard();

            // Level manager events can be subscribed immediately
            if (levelManager != null)
            {
                levelManager.LevelWon += PlayLevelWonAudio;
                levelManager.LevelLost += PlayLevelLostAudio;
            }
        }

        private void SubscribeToBoard()
        {
            boardEvents.TileDropped += PlayHitAudio;
            boardEvents.TileSwapped += PlayMatchAudio;
            boardEvents.TileSwapFailed += PlaySwitchErrorAudio;
            boardEvents.TilesDestroyed += PlayDestroyAudio;
            boardEvents.TileMoved += PlayTileMoveAudio;
            boardEvents.PowerTileCreated += PlayPowerTileCreationAudio;
            boardEvents.SpecialTileTriggered += PlaySpecialTileAudio;
            boardEvents.BoardShuffled += PlayShuffleAudio;
        }

        private void PlaySpecialTileAudio(TileData data)
        {
            switch (data.Power)
            {
                case TilePower.ColumnClearer:
                    audioService.Play(tileLineDestroyerAudio, audioSource);
                    break;
                case TilePower.RowClearer:
                    audioService.Play(tileLineDestroyerAudio, audioSource);
                    break;
                case TilePower.Bomb:
                    audioService.Play(tileBombAudio, audioSource);
                    break;
                case TilePower.Rainbow:
                    audioService.Play(tileRainbowAudio, audioSource);
                    break;
                default:
                    break;
            }
        }

        private void PlayPowerTileCreationAudio(TileData tileData)
        {
            audioService.Play(powerTileCreationAudio, audioSource);
        }

        private void PlayTileMoveAudio()
        {
            audioService.Play(tileMoveAudio, audioSource);
        }

        private void PlayDestroyAudio()
        {
            audioService.Play(tileDestroyAudio, audioSource);
        }

        private void PlaySwitchErrorAudio()
        {
            audioService.Play(tileSwitchErrorAudio, audioSource);
        }

        private void PlayMatchAudio()
        {
            audioService.Play(tileMatchAudio, audioSource);
        }

        private void PlayHitAudio()
        {
            audioService.PlayExclusive(tileHitAudio, hitAudioSource);
        }

        private void PlayLevelLostAudio()
        {
            audioService.Play(levelLostAudio, audioSource);
        }

        private void PlayLevelWonAudio()
        {
            audioService.Play(levelWonAudio, audioSource);
        }

        private void PlayShuffleAudio()
        {
            audioService.Play(shuffleAudio, audioSource);
        }

        private void OnDestroy()
        {
            if (boardEvents != null)
            {
                boardEvents.TileDropped -= PlayHitAudio;
                boardEvents.TileSwapped -= PlayMatchAudio;
                boardEvents.TileSwapFailed -= PlaySwitchErrorAudio;
                boardEvents.TilesDestroyed -= PlayDestroyAudio;
                boardEvents.TileMoved -= PlayTileMoveAudio;
                boardEvents.PowerTileCreated -= PlayPowerTileCreationAudio;
                boardEvents.SpecialTileTriggered -= PlaySpecialTileAudio;
                boardEvents.BoardShuffled -= PlayShuffleAudio;
            }

            if (levelManager != null)
            {
                levelManager.LevelWon -= PlayLevelWonAudio;
                levelManager.LevelLost -= PlayLevelLostAudio;
            }
        }
    }
}
