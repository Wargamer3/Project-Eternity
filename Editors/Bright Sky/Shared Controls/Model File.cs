using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A model, picked among the imported ones. The game names it by its pack: dun/monstor/e03a for dun/monstor/e03a.chr__e03a.mds.glb.
    /// </summary>
    public class ModelFile : DiskFile
    {
        public ModelFile()
            : base("Models", BrightSkyContent.ModelsPath, BrightSkyContent.ModelExtension, false)
        {
        }

        public override string GetGamePath(string PickedPath)
        {
            string RelativePath = GetRelativePath(PickedPath);
            int ExtensionIndex = RelativePath.IndexOf('.', RelativePath.LastIndexOf('/') + 1);
            if (ExtensionIndex >= 0)
            {
                return RelativePath.Substring(0, ExtensionIndex);
            }

            return RelativePath;
        }
    }
}
