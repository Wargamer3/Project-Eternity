using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// The fields of the Dark Cloud 2 dungeon editor.
    /// </summary>
    public static class DarkCloud2DungeonFields
    {
        private const int ColumnWidth = 380;
        private const int FloorColumnWidth = 310;
        private const int LabelWidth = 120;
        private const int FloorLabelWidth = 90;

        public static FieldPanel CreateFloorPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(GridFloorDefinition));
            pnlFields.StartColumn(FloorColumnWidth);
            FieldGroup gbFloor = pnlFields.AddGroup("Floor", FloorLabelWidth);
            gbFloor.AddField("Number", nameof(GridFloorDefinition.Number));
            gbFloor.AddField("Title", nameof(GridFloorDefinition.Title));
            gbFloor.AddField("Geostone", nameof(GridFloorDefinition.HasGeostone));
            gbFloor.AddField("Seal", nameof(GridFloorDefinition.SealType));

            FieldGroup gbMedals = pnlFields.AddGroup("Medals", FloorLabelWidth);
            gbMedals.AddField("Clear time", nameof(GridFloorDefinition.ClearTime));
            gbMedals.AddField("Task", nameof(GridFloorDefinition.TaskType));
            gbMedals.AddField("Task value", nameof(GridFloorDefinition.TaskParameter));

            pnlFields.StartColumn(FloorColumnWidth);
            FieldGroup gbSpheda = pnlFields.AddGroup("Spheda and fishing", FloorLabelWidth);
            gbSpheda.AddField("Spheda", nameof(GridFloorDefinition.HasSpheda));
            gbSpheda.AddField("Fishing", nameof(GridFloorDefinition.HasFishing));
            gbSpheda.AddField("Fish size", nameof(GridFloorDefinition.FishingRecord));

            FieldGroup gbTreasure = pnlFields.AddGroup("Groups of the treasure boxes", FloorLabelWidth);
            gbTreasure.AddNumberList(nameof(GridFloorDefinition.ListTreasureGroupNumber));
            return pnlFields;
        }

        public static FieldPanel CreateMonsterPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(GridFloorMonster));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbFields = pnlFields.AddGroup("Monster of the floor", LabelWidth);
            gbFields.AddField("Monster", nameof(GridFloorMonster.Number));
            gbFields.AddField("Talk", nameof(GridFloorMonster.TalkNumber));
            return pnlFields;
        }

        public static FieldPanel CreatePrizePanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(GridFloorPrize));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbFields = pnlFields.AddGroup("Spheda prize", LabelWidth);
            gbFields.AddField("Item", nameof(GridFloorPrize.ItemNumber));
            gbFields.AddField("Count", nameof(GridFloorPrize.Count));
            return pnlFields;
        }

        public static FieldPanel CreateGroupPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DarkCloud2TreasureGroup));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbFields = pnlFields.AddGroup("Group", LabelWidth);
            gbFields.AddField("Number", nameof(DarkCloud2TreasureGroup.Number));
            return pnlFields;
        }

        public static FieldPanel CreateItemPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DarkCloud2TreasureItem));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbFields = pnlFields.AddGroup("Item of the group", LabelWidth);
            gbFields.AddField("Item", nameof(DarkCloud2TreasureItem.ItemNumber));
            gbFields.AddField("Rank", nameof(DarkCloud2TreasureItem.Rank));
            gbFields.AddField("Count", nameof(DarkCloud2TreasureItem.Count));
            return pnlFields;
        }
    }
}
