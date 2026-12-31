using System;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Asks for the files a scene names, always by their path inside Content.
    /// </summary>
    public static class SceneAssetPicker
    {
        public static string GetContentRelativePath(string ItemPath)
        {
            return Path.GetRelativePath("Content", ItemPath).Replace('\\', '/');
        }

        /// <summary>
        /// The files a setting can name, as a file dialog asks for them; empty for a setting that isn't a path.
        /// </summary>
        public static string GetFilter(string PropertyName)
        {
            switch (PropertyName)
            {
                case nameof(SceneModel.ModelPath):
                case nameof(SceneWorldModel.PreviewModelPath):
                case nameof(SceneShadow.ShadowModelPath):
                    return "Models (*.glb)|*.glb";

                case nameof(SceneTexture.TexturePath):
                case nameof(SceneMouthTexture.ClosedTexture):
                case nameof(SceneMouthTexture.OpenTexture):
                    return "Compiled textures (*.xnb)|*.xnb";

                case nameof(SceneColorGrade.TablePath):
                    return "Color tables (*.cube;*.png)|*.cube;*.png";

                case nameof(SceneAudio.SoundPath):
                case nameof(SceneDialoguePage.VoicePath):
                    return "Audio (*.wav;*.ogg;*.mp3)|*.wav;*.ogg;*.mp3";

                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Asks for a file and gives back its path; empty when none was chosen, or with the reason one can't be used.
        /// </summary>
        public static string PickAsset(IWin32Window Owner, string Filter, out string Refusal)
        {
            Refusal = string.Empty;
            string ContentRoot = Path.GetFullPath("Content");
            OpenFileDialog Picker = new OpenFileDialog();
            Picker.InitialDirectory = ContentRoot;
            Picker.Filter = Filter;
            DialogResult PickerResult = Picker.ShowDialog(Owner);
            string PickedFilePath = Picker.FileName;
            Picker.Dispose();
            if (PickerResult != DialogResult.OK)
            {
                return string.Empty;
            }

            string AssetPath = Path.GetRelativePath(ContentRoot, PickedFilePath).Replace('\\', '/');
            if (AssetPath.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(AssetPath))
            {
                Refusal = "Choose a file inside Content.";
                return string.Empty;
            }

            return AssetPath;
        }
    }
}
