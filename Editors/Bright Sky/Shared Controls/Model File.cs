using System.IO;
using System.Windows.Forms;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A model, picked among the imported ones. The game names it by its pack: dun/monstor/e03a for dun/monstor/e03a.chr__e03a.mds.glb.
    /// </summary>
    public class ModelFile : ContentFile
    {
        public ModelFile()
            : base(string.Empty, BrightSkyContent.ModelsPath, BrightSkyContent.ModelExtension)
        {
        }

        public override string PickPath()
        {
            using (OpenFileDialog ModelPicker = new OpenFileDialog())
            {
                ModelPicker.InitialDirectory = Path.GetFullPath(ContentPath);
                ModelPicker.Filter = "Models (*" + BrightSkyContent.ModelExtension + ")|*" + BrightSkyContent.ModelExtension;
                ModelPicker.RestoreDirectory = true;
                if (ModelPicker.ShowDialog() != DialogResult.OK)
                {
                    return null;
                }

                return GetPackPath(ModelPicker.FileName);
            }
        }

        public string GetPackPath(string ModelFilePath)
        {
            string RelativePath = GetRelativePath(ModelFilePath);
            int ExtensionIndex = RelativePath.IndexOf('.', RelativePath.LastIndexOf('/') + 1);
            if (ExtensionIndex >= 0)
            {
                return RelativePath.Substring(0, ExtensionIndex);
            }

            return RelativePath;
        }
    }
}
