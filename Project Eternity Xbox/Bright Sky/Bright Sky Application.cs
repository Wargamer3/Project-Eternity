using System;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.UI;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace ProjectEternity.BrightSky.Xbox
{
    /// <summary>
    /// The window: the game's picture, with what the launcher says over it when it cannot go on or when both sticks are pressed.
    /// </summary>
    public sealed class BrightSkyApplication : Application
    {
        private const int StatusMilliseconds = 250;

        private readonly TextBlock StatusText;
        private readonly Border StatusBoard;
        private readonly DispatcherTimer StatusTimer;
        private BrightSkyLauncher Launcher;

        public BrightSkyApplication()
        {
            ApplicationView.PreferredLaunchWindowingMode = ApplicationViewWindowingMode.FullScreen;
            RequiresPointerMode = ApplicationRequiresPointerMode.WhenRequested;
            StatusText = new TextBlock();
            StatusText.FontSize = 20;
            StatusText.TextWrapping = TextWrapping.Wrap;
            StatusText.Foreground = new SolidColorBrush(Colors.White);
            StatusBoard = new Border();
            StatusBoard.Visibility = Visibility.Collapsed;
            StatusBoard.Padding = new Thickness(48);
            StatusBoard.Background = new SolidColorBrush(Colors.Black);
            StatusBoard.VerticalAlignment = VerticalAlignment.Top;
            StatusBoard.Child = StatusText;
            StatusTimer = new DispatcherTimer();
            StatusTimer.Interval = TimeSpan.FromMilliseconds(StatusMilliseconds);
            StatusTimer.Tick += RefreshStatus;
            UnhandledException += RecordError;
            Suspending += SuspendGame;
            Resuming += ResumeGame;
        }

        protected override void OnLaunched(LaunchActivatedEventArgs Arguments)
        {
            if (Launcher == null)
            {
                Grid Root = new Grid();
                SwapChainPanel GamePanel = new SwapChainPanel();
                Root.Children.Add(GamePanel);
                Root.Children.Add(StatusBoard);
                Window.Current.Content = Root;
                Window.Current.Activate();
                EnterFullScreen();
                Launcher = MonoGame.Framework.XamlGame<BrightSkyLauncher>.Create(Arguments.Arguments, Window.Current.CoreWindow, GamePanel);
                StatusTimer.Start();
                return;
            }

            Window.Current.Activate();
            EnterFullScreen();
        }

        private static void EnterFullScreen()
        {
            ApplicationView GameView = ApplicationView.GetForCurrentView();
            GameView.SetDesiredBoundsMode(ApplicationViewBoundsMode.UseCoreWindow);
            GameView.FullScreenSystemOverlayMode = FullScreenSystemOverlayMode.Minimal;
            GameView.TryEnterFullScreenMode();
        }

        private void RefreshStatus(object Sender, object Arguments)
        {
            if (Launcher.IsStatusShown)
            {
                StatusBoard.Visibility = Visibility.Visible;
                StatusText.Text = Launcher.GetStatus();
            }
            else
            {
                StatusBoard.Visibility = Visibility.Collapsed;
            }
        }

        private void RecordError(object Sender, Windows.UI.Xaml.UnhandledExceptionEventArgs Arguments)
        {
            ErrorRecord.Write(Arguments.Exception);
        }

        private void SuspendGame(object Sender, SuspendingEventArgs Arguments)
        {
            if (Launcher != null)
            {
                Launcher.Audio.Suspend();
            }
        }

        private void ResumeGame(object Sender, object Arguments)
        {
            if (Launcher != null)
            {
                Launcher.Audio.Resume();
            }
        }
    }
}
