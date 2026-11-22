using Windows.UI.Xaml;

namespace ProjectEternity.Xbox
{
    internal static class Program
    {
        [System.MTAThread]
        private static void Main()
        {
            Application.Start(StartApplication);
        }

        private static void StartApplication(ApplicationInitializationCallbackParams ApplicationParameters)
        {
            XboxApplication Application = new XboxApplication();
        }
    }
}
