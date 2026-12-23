using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Lists the content's monsters in the editor's drop-down.
    /// </summary>
    public class DungeonMonsterPathConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext Context)
        {
            return true;
        }

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext Context)
        {
            return false;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext Context)
        {
            return new StandardValuesCollection(DungeonBoxItemPathConverter.GetListPath(Monster.ContentPath, Monster.FileExtension));
        }
    }
}
