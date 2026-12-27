using System;
using Windows.UI.Xaml;

namespace ProjectEternity.BrightSky.Xbox
{
    internal static class Program
    {
        [MTAThread]
        private static void Main()
        {
            AppDomain.CurrentDomain.UnhandledException += RecordError;
            Application.Start(StartApplication);
        }

        private static void RecordError(object Sender, System.UnhandledExceptionEventArgs Arguments)
        {
            Exception Error = Arguments.ExceptionObject as Exception;
            if (Error != null)
            {
                ErrorRecord.Write(Error);
            }
        }

        private static void StartApplication(ApplicationInitializationCallbackParams Parameters)
        {
            BrightSkyApplication Application = new BrightSkyApplication();
        }
    }
}
