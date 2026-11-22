using System;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.UI;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace ProjectEternity.LifeSim.Xbox
{
    public sealed class LifeSimApplication : Application
    {
        private LifeSimLauncher Launcher;
        private readonly TextBlock StatusText;
        private readonly DispatcherTimer StatusTimer;

        public LifeSimApplication()
        {
            RequiresPointerMode = ApplicationRequiresPointerMode.WhenRequested;
            ApplicationView.PreferredLaunchWindowingMode = ApplicationViewWindowingMode.FullScreen;
            StatusText = new TextBlock();
            StatusText.Foreground = new SolidColorBrush(Colors.White);
            StatusText.FontSize = 28;
            StatusText.TextWrapping = TextWrapping.Wrap;
            StatusText.Margin = new Thickness(64);
            StatusTimer = new DispatcherTimer();
            StatusTimer.Interval = TimeSpan.FromMilliseconds(250);
            StatusTimer.Tick += RefreshStatus;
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
                Root.Children.Add(StatusText);
                Window.Current.Content = Root;
                Launcher = MonoGame.Framework.XamlGame<LifeSimLauncher>.Create(Arguments.Arguments, Window.Current.CoreWindow, GamePanel);
                StatusTimer.Start();
            }
            Window.Current.Activate();
            ApplicationView.GetForCurrentView().FullScreenSystemOverlayMode = FullScreenSystemOverlayMode.Minimal;
            ApplicationView.GetForCurrentView().TryEnterFullScreenMode();
        }

        private void RefreshStatus(object Sender, object Arguments)
        {
            StatusText.Text = "Life Sim Xbox\n\n" + Launcher.Status + "\n\nLauncher foundation ready. Life Sim gameplay still needs its UWP port.";
        }

        private void SuspendGame(object Sender, SuspendingEventArgs Arguments)
        {
            if (Launcher != null)
            {
                Launcher.SuspendAudio();
            }
        }

        private void ResumeGame(object Sender, object Arguments)
        {
            if (Launcher != null)
            {
                Launcher.ResumeAudio();
            }
        }
    }
}
