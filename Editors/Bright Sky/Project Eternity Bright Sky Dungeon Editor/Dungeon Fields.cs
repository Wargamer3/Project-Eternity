using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// The fields of the dungeon editor.
    /// </summary>
    public static class DungeonFields
    {
        public static FieldPanel CreateGeneralPanel()
        {
            FieldPanel pnlGeneral = new FieldPanel(typeof(DungeonDefinition));
            pnlGeneral.StartColumn(400);
            FieldGroup gbGeneral = pnlGeneral.AddGroup("General", 130);
            gbGeneral.AddField("Name", nameof(DungeonDefinition.Name));
            gbGeneral.AddField("Map number", nameof(DungeonDefinition.MapNumber));
            gbGeneral.AddField("Event script", nameof(DungeonDefinition.EventScriptPath));
            gbGeneral.AddField("Dividing floor", nameof(DungeonDefinition.DividingFloor));

            pnlGeneral.StartColumn(300);
            FieldGroup gbAtla = pnlGeneral.AddGroup("Atla", 130);
            gbAtla.AddField("Centre floor", nameof(DungeonDefinition.AtlaCenterFloor));
            gbAtla.AddField("Last floor", nameof(DungeonDefinition.AtlaLastFloor));

            FieldGroup gbNoAtla = pnlGeneral.AddGroup("Floors without Atla", 130);
            gbNoAtla.AddNumberList(nameof(DungeonDefinition.ListNoAtlaFloor));
            return pnlGeneral;
        }

        public static FieldPanel CreateMonsterSetPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DungeonMonsterSet));
            pnlFields.StartColumn(380);
            FieldGroup gbFields = pnlFields.AddGroup("Floor", 120);
            gbFields.AddField("Floor", nameof(DungeonMonsterSet.Floor));
            gbFields.AddField("Monsters placed", nameof(DungeonMonsterSet.MonsterCount));
            return pnlFields;
        }

        public static FieldPanel CreateMonsterPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DungeonMonsterChoice));
            pnlFields.StartColumn(380);
            FieldGroup gbFields = pnlFields.AddGroup("Monster of the floor", 120);
            gbFields.AddField("Monster", nameof(DungeonMonsterChoice.Path));
            return pnlFields;
        }

        public static FieldPanel CreateBoxItemSetPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DungeonBoxItemSet));
            pnlFields.StartColumn(380);
            FieldGroup gbFields = pnlFields.AddGroup("List", 120);
            gbFields.AddField("Floors", nameof(DungeonBoxItemSet.Floors));
            gbFields.AddField("Floor", nameof(DungeonBoxItemSet.Floor));
            return pnlFields;
        }

        public static FieldPanel CreateShopPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DungeonShop));
            pnlFields.StartColumn(380);
            FieldGroup gbFields = pnlFields.AddGroup("Shop", 120);
            gbFields.AddField("Number", nameof(DungeonShop.Number));
            return pnlFields;
        }

        /// <summary>
        /// An item of a treasure box or of a shop.
        /// </summary>
        public static FieldPanel CreateBoxItemPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DungeonBoxItem));
            pnlFields.StartColumn(380);
            FieldGroup gbFields = pnlFields.AddGroup("Item", 120);
            gbFields.AddField("Kind", nameof(DungeonBoxItem.Kind));
            gbFields.AddField("Item", nameof(DungeonBoxItem.Path));
            gbFields.AddField("Refused %", nameof(DungeonBoxItem.RefusalRate));
            gbFields.AddFile("Model", nameof(DungeonBoxItem.ModelPath), new ModelFile());
            return pnlFields;
        }

        public static FieldPanel CreateScriptItemPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DungeonScriptItem));
            pnlFields.StartColumn(380);
            FieldGroup gbFields = pnlFields.AddGroup("Script item", 120);
            gbFields.AddField("Number", nameof(DungeonScriptItem.Number));
            gbFields.AddField("Kind", nameof(DungeonScriptItem.Item) + "." + nameof(DungeonBoxItem.Kind));
            gbFields.AddField("Item", nameof(DungeonScriptItem.Item) + "." + nameof(DungeonBoxItem.Path));
            gbFields.AddField("Refused %", nameof(DungeonScriptItem.Item) + "." + nameof(DungeonBoxItem.RefusalRate));
            gbFields.AddField("Model", nameof(DungeonScriptItem.Item) + "." + nameof(DungeonBoxItem.ModelPath));
            return pnlFields;
        }

        public static FieldPanel CreateClownItemSetPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DungeonClownItemSet));
            pnlFields.StartColumn(380);
            FieldGroup gbFields = pnlFields.AddGroup("List", 120);
            gbFields.AddField("Floors", nameof(DungeonClownItemSet.Floors));
            return pnlFields;
        }

        public static FieldPanel CreateClownItemPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(ClownItemNumber));
            pnlFields.StartColumn(330);
            FieldGroup gbFields = pnlFields.AddGroup("Item of the present", 70);
            gbFields.AddField("Item", nameof(ClownItemNumber.Number));
            return pnlFields;
        }

        public static FieldPanel CreateAtlaPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DungeonAtla));
            pnlFields.StartColumn(380);
            FieldGroup gbFields = pnlFields.AddGroup("Atla", 120);
            gbFields.AddField("Name", nameof(DungeonAtla.Name));
            gbFields.AddField("Id", nameof(DungeonAtla.Id));
            gbFields.AddField("Floor", nameof(DungeonAtla.Floor));
            gbFields.AddField("Count", nameof(DungeonAtla.Count));
            return pnlFields;
        }

        public static FieldPanel CreateBoxAreaPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DungeonBoxArea));
            pnlFields.StartColumn(380);
            FieldGroup gbFields = pnlFields.AddGroup("Area", 120);
            gbFields.AddField("Part", nameof(DungeonBoxArea.PartNumber));
            gbFields.AddField("Direction", nameof(DungeonBoxArea.Direction));
            return pnlFields;
        }

        public static FieldPanel CreateBoxRectPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DungeonBoxRect));
            pnlFields.StartColumn(380);
            FieldGroup gbFields = pnlFields.AddGroup("Rectangle", 120);
            gbFields.AddField("X0", nameof(DungeonBoxRect.X0));
            gbFields.AddField("Y0", nameof(DungeonBoxRect.Y0));
            gbFields.AddField("Z0", nameof(DungeonBoxRect.Z0));
            gbFields.AddField("X1", nameof(DungeonBoxRect.X1));
            gbFields.AddField("Y1", nameof(DungeonBoxRect.Y1));
            gbFields.AddField("Z1", nameof(DungeonBoxRect.Z1));
            return pnlFields;
        }

        public static FieldPanel CreateEventModelPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DungeonEventModel));
            pnlFields.StartColumn(270);
            FieldGroup gbFields = pnlFields.AddGroup("Model", 96);
            gbFields.AddField("Pack", nameof(DungeonEventModel.PackPath));
            gbFields.AddField("Settings", nameof(DungeonEventModel.ConfigName));
            gbFields.AddField("Model", nameof(DungeonEventModel.ModelName));
            gbFields.AddField("Shadow model", nameof(DungeonEventModel.ShadowModelName));
            gbFields.AddField("First motion", nameof(DungeonEventModel.FirstMotion));
            gbFields.AddField("Body height", nameof(DungeonEventModel.BodyHeight));
            return pnlFields;
        }
    }
}
