using Windows.UI.Xaml;

namespace ProjectEternity.LifeSim.Xbox
{
    internal static class Program
    {
        [System.MTAThread]
        private static void Main()
        {
            Application.Start(StartApplication);
        }

        private static void StartApplication(ApplicationInitializationCallbackParams Parameters)
        {
            LifeSimApplication Application = new LifeSimApplication();
        }
    }
}
