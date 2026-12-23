using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// What a monster can leave or be robbed of: an item, or an attachment.
    /// </summary>
    public class RewardFile : ContentFile
    {
        public RewardFile()
            : base(EditorHelper.GUIRootPathBrightSkyItems, Item.ContentPath, Item.FileExtension)
        {
        }

        protected override string[] GetExtraNames()
        {
            return DungeonBoxItemPathConverter.GetListPath(Attachment.ContentPath, Attachment.FileExtension).ToArray();
        }
    }
}
