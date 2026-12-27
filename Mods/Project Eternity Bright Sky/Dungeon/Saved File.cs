using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The last step of a save: the file written beside the old one takes its place at once.
    /// </summary>
    public static class SavedFile
    {
        public static void Replace(string WrittenPath, string FilePath)
        {
            if (File.Exists(FilePath))
            {
                File.Replace(WrittenPath, FilePath, null);
            }
            else
            {
                File.Move(WrittenPath, FilePath);
            }
        }
    }
}
