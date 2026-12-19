using System;
using System.Diagnostics;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Starts the editor GUI on a world effect file so it opens in the editor that lists it, the Animation Editor for .pea files.
    public static class EffectEditorLaunch
    {
        public const string EditorFileName = "Project Eternity GUI.exe";

        public static string Open(string AnimationName, string AnimationFilePath)
        {
            string EditorPath = Path.Combine(AppContext.BaseDirectory, EditorFileName);
            if (!File.Exists(EditorPath))
            {
                return "The animation editor is not built: " + EditorFileName + " is missing next to the game.";
            }

            string FullAnimationPath = Path.GetFullPath(AnimationFilePath);
            if (!File.Exists(FullAnimationPath))
            {
                return "No effect file for " + AnimationName + " at " + AnimationFilePath + ".";
            }

            ProcessStartInfo StartInfo = new ProcessStartInfo(EditorPath);
            // The editor GUI finds its editor DLLs and Content folder through paths relative to its working directory.
            StartInfo.WorkingDirectory = AppContext.BaseDirectory;
            StartInfo.UseShellExecute = false;
            StartInfo.ArgumentList.Add(FullAnimationPath);
            Process EditorProcess = Process.Start(StartInfo);
            EditorProcess.Dispose();
            return "Opened " + AnimationName + " in the animation editor. Saved changes reload here.";
        }
    }
}
