using System;
using System.IO;
using Windows.Storage;

namespace ProjectEternity.BrightSky.Xbox
{
    /// <summary>
    /// The last error, in a file beside the saves, which the console's Device Portal can read.
    /// </summary>
    public static class ErrorRecord
    {
        private const string FileName = "Last Error.txt";

        public static void Write(Exception Error)
        {
            string FilePath = Path.Combine(ApplicationData.Current.LocalFolder.Path, FileName);
            File.WriteAllText(FilePath, DateTime.Now + Environment.NewLine + Error);
        }
    }
}
