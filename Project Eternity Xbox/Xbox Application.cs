using System;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.UI;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace ProjectEternity.Xbox
{
    public sealed class XboxApplication : Application
    {
        private readonly TextBlock StatusText;
        private readonly DispatcherTimer StatusTimer;
        private readonly Border DiagnosticsOverlay;
        private SorcererStreetLauncher Launcher;

        public XboxApplication()
        {
            ApplicationView.PreferredLaunchWindowingMode = ApplicationViewWindowingMode.FullScreen;
            RequiresPointerMode = ApplicationRequiresPointerMode.WhenRequested;
            StatusText = new TextBlock();
            StatusText.FontSize = 22;
            StatusText.TextWrapping = TextWrapping.Wrap;
            StatusText.Foreground = new SolidColorBrush(Colors.White);
            DiagnosticsOverlay = new Border();
            DiagnosticsOverlay.Visibility = Visibility.Collapsed;
            DiagnosticsOverlay.Padding = new Thickness(32);
            DiagnosticsOverlay.Background = new SolidColorBrush(Colors.Black);
            DiagnosticsOverlay.VerticalAlignment = VerticalAlignment.Top;
            DiagnosticsOverlay.Child = StatusText;
            StatusTimer = new DispatcherTimer();
            StatusTimer.Interval = TimeSpan.FromMilliseconds(100);
            StatusTimer.Tick += RefreshStatus;
            Suspending += SuspendApplication;
            Resuming += ResumeApplication;
        }

        protected override void OnLaunched(LaunchActivatedEventArgs LaunchArguments)
        {
            if (Launcher != null)
            {
                Window.Current.Activate();
                EnterFullScreen();
                return;
            }
            Grid Root = new Grid();
            SwapChainPanel GamePanel = new SwapChainPanel();
            Root.Children.Add(GamePanel);
            Root.Children.Add(DiagnosticsOverlay);
            Window.Current.Content = Root;
            Window.Current.Activate();
            EnterFullScreen();
            Launcher = MonoGame.Framework.XamlGame<SorcererStreetLauncher>.Create(LaunchArguments.Arguments, Window.Current.CoreWindow, GamePanel);
            StatusTimer.Start();
        }

        private void EnterFullScreen()
        {
            ApplicationView GameView = ApplicationView.GetForCurrentView();
            GameView.SetDesiredBoundsMode(ApplicationViewBoundsMode.UseCoreWindow);
            GameView.FullScreenSystemOverlayMode = FullScreenSystemOverlayMode.Minimal;
            GameView.TryEnterFullScreenMode();
        }

        private void RefreshStatus(object Sender, object EventArguments)
        {
            if (Launcher.ShowDiagnostics)
            {
                DiagnosticsOverlay.Visibility = Visibility.Visible;
            }
            else
            {
                DiagnosticsOverlay.Visibility = Visibility.Collapsed;
            }
            StatusText.Text = "Sorcerer Street Xbox | View / F1 closes diagnostics" + Environment.NewLine + Launcher.Audio.Status;
            StatusText.Text += Environment.NewLine + Launcher.ControllerStatus + Environment.NewLine + Launcher.Status;
        }

        private void SuspendApplication(object Sender, SuspendingEventArgs EventArguments)
        {
            if (Launcher != null)
            {
                Launcher.Audio.Suspend();
            }
        }

        private void ResumeApplication(object Sender, object EventArguments)
        {
            if (Launcher != null)
            {
                Launcher.Audio.Resume();
            }
        }
    }
}
