using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// The lists of a page of texture animations: its groups, then the frames of the selected one.
    /// </summary>
    public static class TextureGroupColumns
    {
        private const int ShortWidth = 62;
        private const int KindWidth = 70;
        private const int PictureWidth = 95;

        public static ElementList CreateGroupList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Number", ElementColumn.ColumnKinds.Property, nameof(MonsterTextureGroup.Number), ShortWidth));
            ListColumn.Add(new ElementColumn("Starts on", ElementColumn.ColumnKinds.Property, nameof(MonsterTextureGroup.IsEnabled), ShortWidth));
            ListColumn.Add(new ElementColumn("Frames", ElementColumn.ColumnKinds.Count, nameof(MonsterTextureGroup.ListFrame), ShortWidth));
            return new ElementList("Groups", ListColumn, true, false);
        }

        public static ElementList CreateFrameList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Kind", ElementColumn.ColumnKinds.Property, nameof(MonsterTextureFrame.Kind), KindWidth));
            ListColumn.Add(new ElementColumn("Duration", ElementColumn.ColumnKinds.Property, nameof(MonsterTextureFrame.Duration), ShortWidth));
            ListColumn.Add(new ElementColumn("Source", ElementColumn.ColumnKinds.Property, nameof(MonsterTextureFrame.SourceName), PictureWidth));
            ListColumn.Add(new ElementColumn("Destination", ElementColumn.ColumnKinds.Property, nameof(MonsterTextureFrame.DestinationName), PictureWidth));
            return new ElementList("Frames of the group", ListColumn, true, false);
        }
    }
}
