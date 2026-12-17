using UnityEngine;
using VContainer;
using PocketMatch.Audio;
using PocketMatch.UI.Views;

namespace PocketMatch.UI
{
    public class UIAudioPlayer : MonoBehaviour
    {
        [SerializeField] AudioSource audioSource;

        [SerializeField] private AudioCue openMenuSFX;
        [SerializeField] private AudioCue closeMenuSFX;
        [SerializeField] private AudioCue buttonPressSFX;

        private UIMenu uiMenu;
        private IAudioService audioService;

        [Inject]
        public void Construct(IAudioService audioService)
        {
            this.audioService = audioService;
        }

        void Start()
        {
            uiMenu = GetComponent<UIMenu>();

            uiMenu.MenuOpened += OnMenuOpened;
            uiMenu.MenuClosed += OnMenuClosed;
            uiMenu.ButtonPressed += OnButtonClicked;
        }

        private void OnMenuOpened() => audioService.Play(openMenuSFX, audioSource);
        private void OnMenuClosed() => audioService.Play(closeMenuSFX, audioSource);
        private void OnButtonClicked() => audioService.Play(buttonPressSFX, audioSource);

        private void OnDestroy()
        {
            if (uiMenu == null)
                return;

            uiMenu.MenuOpened -= OnMenuOpened;
            uiMenu.MenuClosed -= OnMenuClosed;
            uiMenu.ButtonPressed -= OnButtonClicked;
        }
    }
}
