using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The scenes the world can play, in Content/Scenes/Life Sim. A scene is named by its path from that folder, with '/' and without the extension.
    public static class SceneCatalog
    {
        private const string ContentFolder = "Content";
        private const string SceneFolder = "Scenes/Life Sim";
        private const string SceneExtension = ".pes";

        // From the content folder, as the scenes write the one they go on to.
        public static string GetScenePath(string SceneName)
        {
            return SceneFolder + "/" + SceneName + SceneExtension;
        }

        // The name of the scene with that path; empty for a file outside of the folder of the scenes.
        public static string GetSceneName(string ScenePath)
        {
            string UnifiedPath = ScenePath.Replace('\\', '/');
            string FolderStart = SceneFolder + "/";
            if (!UnifiedPath.StartsWith(FolderStart, StringComparison.OrdinalIgnoreCase) || !UnifiedPath.EndsWith(SceneExtension, StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            return UnifiedPath.Substring(FolderStart.Length, UnifiedPath.Length - FolderStart.Length - SceneExtension.Length);
        }

        // Whether a scene can have that name: folders and a file, all under the folder of the scenes.
        public static bool IsName(string SceneName)
        {
            char[] ArrayInvalidLetter = Path.GetInvalidFileNameChars();
            foreach (string NamePart in SceneName.Split('/'))
            {
                if (NamePart.Trim().Length == 0 || NamePart.IndexOfAny(ArrayInvalidLetter) >= 0 || NamePart.EndsWith('.'))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool HasFile(string SceneName)
        {
            return SceneName.Length > 0 && File.Exists(GetFilePath(SceneName));
        }

        private static string GetFilePath(string SceneName)
        {
            return ContentPaths.GetReadPath(ContentFolder + "/" + GetScenePath(SceneName));
        }

        public static CinematicScene ReadScene(string SceneName)
        {
            return new CinematicScene(GetFilePath(SceneName));
        }

        // Empty when the scene has no file.
        public static byte[] ReadFile(string SceneName)
        {
            if (!HasFile(SceneName))
            {
                return Array.Empty<byte>();
            }

            return File.ReadAllBytes(GetFilePath(SceneName));
        }

        // Whether the file of the scene is exactly this one, or missing for an empty one.
        public static bool HoldsFile(string SceneName, byte[] ArrayFile)
        {
            return ReadFile(SceneName).AsSpan().SequenceEqual(ArrayFile);
        }

        public static void WriteFile(string SceneName, byte[] ArrayFile)
        {
            string FilePath = GetFilePath(SceneName);
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllBytes(FilePath, ArrayFile);
        }

        public static void DeleteFile(string SceneName)
        {
            File.Delete(GetFilePath(SceneName));
        }

        public static List<string> GetNames()
        {
            List<string> ListSceneName = new List<string>();
            string Folder = ContentFolder + "/" + SceneFolder;
            if (!Directory.Exists(Folder))
            {
                return ListSceneName;
            }

            foreach (string FilePath in Directory.EnumerateFiles(Folder, "*" + SceneExtension, SearchOption.AllDirectories))
            {
                string RelativePath = Path.GetRelativePath(Folder, FilePath).Replace(Path.DirectorySeparatorChar, '/');
                ListSceneName.Add(RelativePath.Substring(0, RelativePath.Length - SceneExtension.Length));
            }
            ListSceneName.Sort(StringComparer.OrdinalIgnoreCase);
            return ListSceneName;
        }

        // The answers the story remembers, each under a name of its own such as Welcome - Yes.
        public static List<string> GetAnswerNames()
        {
            List<string> ListAnswerName = new List<string>();
            foreach (string SceneName in GetNames())
            {
                foreach (SceneAnswer OfferedAnswer in ReadScene(SceneName).GetAllAnswers())
                {
                    AddName(ListAnswerName, OfferedAnswer.Name);
                }
            }

            return ListAnswerName;
        }

        public static List<string> GetSignalNames()
        {
            List<string> ListSignalName = new List<string>();
            foreach (string SceneName in GetNames())
            {
                foreach (CinematicScene SceneTimeline in ReadScene(SceneName).GetAllTimelines())
                {
                    foreach (SceneSignalWait SceneSignal in SceneTimeline.ListSignalWait)
                    {
                        AddName(ListSignalName, SceneSignal.SignalName);
                    }
                }
            }

            return ListSignalName;
        }

        private static void AddName(List<string> ListName, string NewName)
        {
            if (NewName.Length > 0 && !ListName.Contains(NewName))
            {
                ListName.Add(NewName);
            }
        }
    }
}
