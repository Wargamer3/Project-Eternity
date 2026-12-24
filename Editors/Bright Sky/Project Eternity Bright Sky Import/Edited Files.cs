using System.IO;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// Tells an import which of the files that the editors change it can write: those that are there already hold the user's work and are kept,
    /// unless the import replaces them.
    /// </summary>
    public class EditedFiles
    {
        private int KeptCount;

        /// <summary>
        /// Whether the import writes over the files that are there.
        /// </summary>
        public bool AreReplaced { get; set; }

        public EditedFiles()
        {
            AreReplaced = true;
        }

        /// <summary>
        /// Whether the import can write the file; it is counted as kept when not.
        /// </summary>
        public bool CanWrite(string FilePath)
        {
            if (!AreReplaced && File.Exists(FilePath))
            {
                ++KeptCount;
                return false;
            }

            return true;
        }

        /// <summary>
        /// The report's line, or an empty text when nothing was kept.
        /// </summary>
        public string GetReport()
        {
            if (KeptCount == 0)
            {
                return string.Empty;
            }

            return "Kept " + KeptCount + " files that were already there and that the editors can change; the lines below count them too.";
        }
    }
}
