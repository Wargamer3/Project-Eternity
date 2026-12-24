using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Finds the mistakes of a scene that keep it from showing as written: cues that never play, files that don't exist, and names of objects the scene doesn't have
    /// or of cameras it never shows.
    /// </summary>
    public sealed class SceneIssues
    {
        private const string ContentFolder = "Content/";
        // Compiled content is named without this extension.
        private const string CompiledExtension = ".xnb";
        private const string FileSettingEnd = "Path";
        private const string ModelNameSetting = "ModelName";
        private const string ObjectNameSetting = "ObjectName";
        private const string CameraNameSetting = "CameraName";

        private readonly HashSet<string> SetObjectName;
        private readonly HashSet<string> SetCameraName;
        // The object these keys name is a camera.
        private readonly HashSet<SceneEvent> SetCameraKey;
        // The scene can't be shown before these are fixed.
        public readonly List<string> ListMissingFile;
        public readonly List<string> ListMistake;

        public SceneIssues(CinematicScene Scene)
        {
            SetObjectName = new HashSet<string>();
            SetCameraName = new HashSet<string>();
            SetCameraKey = new HashSet<SceneEvent>();
            ListMissingFile = new List<string>();
            ListMistake = new List<string>();
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                SetObjectName.Add(StageModel.Name);
            }

            foreach (SceneWorldModel CastModel in Scene.ListWorldModel)
            {
                SetObjectName.Add(CastModel.Name);
            }

            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                AddNames(SceneTimeline);
            }

            foreach (SceneOutlineEntry ListedEntry in new SceneOutline(Scene).ListEntry)
            {
                CheckFrame(ListedEntry);
                CheckNames(ListedEntry);
            }
        }

        private void AddNames(CinematicScene SceneTimeline)
        {
            foreach (SceneOverlay NamedOverlay in SceneTimeline.ListOverlay)
            {
                SetObjectName.Add(NamedOverlay.Name);
            }

            foreach (SceneAnimation NamedAnimation in SceneTimeline.ListAnimation)
            {
                SetObjectName.Add(NamedAnimation.Name);
            }

            foreach (SceneCameraCut ShownCameraCut in SceneTimeline.ListCameraCut)
            {
                SetCameraName.Add(ShownCameraCut.CameraName);
            }

            SetCameraKey.UnionWith(SceneTimeline.ListCameraPosition);
            SetCameraKey.UnionWith(SceneTimeline.ListCameraTarget);
        }

        // A file only keeps the cues that start before the end of their timeline.
        private void CheckFrame(SceneOutlineEntry ListedEntry)
        {
            if (ListedEntry.Cue == null || ListedEntry.Cue.Frame < ListedEntry.Holder.Timeline.GetLength())
            {
                return;
            }

            ListMistake.Add(ListedEntry.Address + " starts on frame " + ListedEntry.Cue.Frame + ", but " + ListedEntry.Holder.Address + " ends at " + ListedEntry.Holder.Timeline.GetLength() + ".");
        }

        private void CheckNames(SceneOutlineEntry ListedEntry)
        {
            foreach (PropertyDescriptor Setting in LogicGraph.GetProperties(ListedEntry.SettingOwner))
            {
                if (Setting.PropertyType == typeof(string))
                {
                    CheckName(ListedEntry, Setting, RemoteSettings.GetValueText(ListedEntry.SettingOwner, Setting));
                }
            }
        }

        private void CheckName(SceneOutlineEntry ListedEntry, PropertyDescriptor Setting, string ValueText)
        {
            if (ValueText.Length == 0)
            {
                return;
            }

            string SettingText = ListedEntry.Address + ": " + Setting.Name + " " + ValueText;
            if (Setting.Name.EndsWith(FileSettingEnd))
            {
                if (!HasFile(ValueText))
                {
                    ListMissingFile.Add(SettingText + " does not exist.");
                }
            }
            else if (Setting.Name == CameraNameSetting || (Setting.Name == ObjectNameSetting && SetCameraKey.Contains(ListedEntry.Cue)))
            {
                if (!SetCameraName.Contains(ValueText))
                {
                    ListMistake.Add(SettingText + " is a camera the scene never cuts to.");
                }
            }
            else if ((Setting.Name == ModelNameSetting || Setting.Name == ObjectNameSetting) && !SetObjectName.Contains(ValueText))
            {
                ListMistake.Add(SettingText + " is the name of nothing in the scene.");
            }
        }

        private static bool HasFile(string AssetPath)
        {
            string FilePath = ContentFolder + AssetPath;
            return File.Exists(ContentPaths.GetReadPath(FilePath)) || File.Exists(ContentPaths.GetReadPath(FilePath + CompiledExtension));
        }
    }
}
