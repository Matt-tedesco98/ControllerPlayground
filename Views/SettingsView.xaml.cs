using ControllerPlayground.Input;
using ControllerPlayground.Navigation;
using ControllerPlayground.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using ControllerPlayground.Models;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace ControllerPlayground.Views {
    public sealed partial class SettingsView : UserControl {

        internal event Action<AppScreen>? NavigateRequested;
        public ControllerFamily ControllerFamily { get => PromptBar.Family; set => PromptBar.Family = value; }

        internal AudioService? AudioService { get; set; }

        private bool IsAudioFocused => ReferenceEquals(FocusManager.GetFocusedElement(SettingsRoot.XamlRoot), AudioButton);
        private bool IsPowerFocused => ReferenceEquals(FocusManager.GetFocusedElement(SettingsRoot.XamlRoot), PowerButton);

        internal event Action<bool>? ExitConfirmationStateChanged;
        internal event Action? ExitConfirmed;

        private PowerAction? _pendingPowerAction;
        internal event Action<PowerAction>? PowerActionConfirmed;
        internal bool IsExitConfirmationOpen => ExitConfirmationLayer.Visibility == Visibility.Visible;

        private UIElement ActiveFocusRoot => ExitConfirmationLayer.Visibility == Visibility.Visible ? ExitConfirmationLayer : PowerPanel.Visibility == Visibility.Visible ? PowerPanel : SettingsRoot;
        internal UIElement ExitConfirmationFocusRoot => ExitConfirmationLayer;

        public SettingsView() {
            InitializeComponent();
        }

        internal void HandleControllerAction(ControllerAction action) {
            switch (action) {
                case ControllerAction.Accept:
                    var focused = FocusManager.GetFocusedElement(SettingsRoot.XamlRoot);
                    // exit confirmation button
                    if (IsExitConfirmationOpen) {
                        if (ReferenceEquals(focused, CancelExitButton)) {
                            TryCancelExitConfirmation();
                        } else if (ReferenceEquals(focused, ConfirmExitButton)) {
                            if (_pendingPowerAction == PowerAction.ExitApplication) {
                                ExitConfirmed?.Invoke();

                            }
                        }
                        return;
                    }
                    // individual power buttons
                        if (ReferenceEquals(focused, SleepButton)) {
                        OpenPowerConfirmation(PowerAction.Sleep);
                        return;
                    } else if (ReferenceEquals(focused, RestartButton)) {
                        OpenPowerConfirmation(PowerAction.Restart);
                        return;
                    } else if (ReferenceEquals(focused, ShutdownButton)) {
                        OpenPowerConfirmation(PowerAction.Shutdown);
                        return;
                    } else if (ReferenceEquals(focused, ExitAppButton)) {
                        OpenPowerConfirmation(PowerAction.ExitApplication);
                        return;
                    }
                    //opens power panel
                    if (IsPowerFocused) {
                        AudioPanel.Visibility = Visibility.Collapsed;
                        PowerPanel.Visibility = Visibility.Visible;

                        SleepButton.Focus(FocusState.Programmatic);

                    }
                    // audio panel controls
                    if (IsAudioFocused && AudioService is AudioService audioService) {
                        try {
                            UpdateAudioDisplay(audioService);
                        } catch (Exception ex) {
                            AudioStatusText.Text = $"Audio unavailable: {ex.Message}";
                        }
                    }
                break;

                case ControllerAction.NavigateUp:
                            FocusManager.TryMoveFocus(FocusNavigationDirection.Up,
                                new FindNextElementOptions {
                                    SearchRoot = ActiveFocusRoot
                                });
                break;

                case ControllerAction.NavigateDown:
                    FocusManager.TryMoveFocus(FocusNavigationDirection.Down,
                        new FindNextElementOptions {
                            SearchRoot = ActiveFocusRoot
                    });
                break;

                case ControllerAction.NavigateLeft:
                    AdjustAudioVolume(-0.05f);
                    break;

                case ControllerAction.NavigateRight:
                    AdjustAudioVolume(0.05f);
                    break;

                case ControllerAction.X:
                    ToggleAudioMute();
                    break;
                }
            } 

        internal void RestoreFocus() {
            AudioButton.Focus(FocusState.Programmatic);

            if (AudioService is AudioService audioService) {
                try {
                    UpdateAudioDisplay(audioService);
                } catch (Exception ex) {
                    AudioStatusText.Text = $"Audio unavailable: {ex.Message}";
                }
            }
        }

        private void AdjustAudioVolume(float amount) {
            var audioService = AudioService;
            if (!IsAudioFocused || audioService == null)
                return;

            try {
                audioService.AdjustVolume(amount);

                UpdateAudioDisplay(audioService);
            } catch (Exception ex) { 
                AudioStatusText.Text = $"Audio error: {ex.Message}";
            }
        }

        private void ToggleAudioMute() {
            var audioService = AudioService;
            if (!IsAudioFocused || audioService == null)
                return;

            try {
                audioService.ToggleMute();

                UpdateAudioDisplay(audioService);
            } catch (Exception ex) { 
                AudioStatusText.Text = $"Audio error: {ex.Message}";
            }
        }

        private void UpdateAudioDisplay(AudioService audioService) {
            AudioStatusText.Text = audioService.GetDefaultOutputInfo();

            AudioVolumeBar.Value = audioService.GetDefaultVolumePercent();
        }

        internal bool TryClosePowerPanel() {
            if (PowerPanel.Visibility != Visibility.Visible)
                return false;

            PowerPanel.Visibility = Visibility.Collapsed;
            AudioPanel.Visibility = Visibility.Visible;

            PowerButton.Focus(FocusState.Programmatic);
            return true;
        }

        internal void ResetPanels() {
            PowerPanel.Visibility = Visibility.Collapsed;
            AudioPanel.Visibility = Visibility.Visible;
            HideExitConfirmationSurface();
        }

        internal bool TryCancelExitConfirmation() {
            if (ExitConfirmationLayer.Visibility != Visibility.Visible)
                return false;

            HideExitConfirmationSurface();
            ExitConfirmationStateChanged?.Invoke(false);
            return true;
        }

        internal void FocusExitConfirmation() {
            if (ExitConfirmationLayer.Visibility == Visibility.Visible)
                CancelExitButton.Focus(FocusState.Programmatic);
        }

        internal void HideExitConfirmationSurface() {
            ExitConfirmationLayer.Visibility = Visibility.Collapsed;
            _pendingPowerAction = null;
        }

        private void OpenPowerConfirmation(PowerAction action) {
            _pendingPowerAction = action;
            UpdatePowerConfirmationText(action);
            ExitConfirmationLayer.Visibility = Visibility.Visible;
            ExitConfirmationStateChanged?.Invoke(true);
            FocusExitConfirmation();
        }

        private void UpdatePowerConfirmationText(PowerAction action) {
            switch (action) {
                case PowerAction.Sleep:
                    PowerConfirmationTitle.Text = "Put PC to Sleep?";
                    PowerConfirmationDescription.Text = "This will put your PC to sleep.";
                    ConfirmExitButton.Content = "Sleep";
                    break;
                case PowerAction.Restart:
                    PowerConfirmationTitle.Text = "Restart PC?";
                    PowerConfirmationDescription.Text = "This will restart your PC.";
                    ConfirmExitButton.Content = "Restart";
                    break;
                case PowerAction.Shutdown:
                    PowerConfirmationTitle.Text = "Shutdown PC?";
                    PowerConfirmationDescription.Text = "This will shutdown your PC.";
                    ConfirmExitButton.Content = "Shutdown";
                    break;
                case PowerAction.ExitApplication:
                    PowerConfirmationTitle.Text = "Exit ControllerPlayground?";
                    PowerConfirmationDescription.Text = "This will close ControllerPlayground, not Windows.";
                    ConfirmExitButton.Content = "Exit";
                    break;
            }
        }
    }
}
