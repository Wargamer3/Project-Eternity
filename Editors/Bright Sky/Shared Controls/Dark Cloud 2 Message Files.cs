using System.IO;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// The message files the Dark Cloud 2 editors write.
    /// </summary>
    public static class DarkCloud2MessageFiles
    {
        /// <summary>
        /// The message file at MessagePath. A missing one is added to ListLoadError and has no message.
        /// </summary>
        public static MenuMessageFile Load(string MessagePath, List<string> ListLoadError)
        {
            if (!File.Exists(MessagePath))
            {
                ListLoadError.Add("Missing " + MessagePath);
                return new MenuMessageFile(new byte[0]);
            }

            return new MenuMessageFile(File.ReadAllBytes(MessagePath));
        }
    }
}
