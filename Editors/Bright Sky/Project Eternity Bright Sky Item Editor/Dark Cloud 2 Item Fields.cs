using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// The fields of the Dark Cloud 2 item editor: those of any item, then those of its kind.
    /// </summary>
    public static class DarkCloud2ItemFields
    {
        private const int ItemColumnWidth = 330;
        private const int UseColumnWidth = 200;
        private const int ElementColumnWidth = 170;
        private const int LabelWidth = 90;

        public static FieldPanel CreateItemPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DarkCloud2ItemEntry));
            AddItemFields(pnlFields);
            return pnlFields;
        }

        public static FieldPanel CreateUsedItemPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DarkCloud2UsedItemEntry));
            AddItemFields(pnlFields);
            pnlFields.StartColumn(UseColumnWidth);
            FieldGroup gbActions = pnlFields.AddGroup("How it is used", LabelWidth);
            gbActions.AddFlagList(nameof(DarkCloud2UsedItemEntry.Actions));
            FieldGroup gbTargets = pnlFields.AddGroup("Used on", LabelWidth);
            gbTargets.AddFlagList(nameof(DarkCloud2UsedItemEntry.Targets));

            pnlFields.StartColumn(UseColumnWidth);
            FieldGroup gbEffects = pnlFields.AddGroup("Effects", LabelWidth);
            gbEffects.AddField("Amount", nameof(DarkCloud2UsedItemEntry.Amount));
            gbEffects.AddFlagList(nameof(DarkCloud2UsedItemEntry.Effects));
            return pnlFields;
        }

        public static FieldPanel CreateAttachmentPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DarkCloud2AttachmentEntry));
            AddItemFields(pnlFields);
            pnlFields.StartColumn(ElementColumnWidth);
            FieldGroup gbStatus = pnlFields.AddGroup("Added to the weapon", LabelWidth);
            gbStatus.AddField("Attack", nameof(DarkCloud2AttachmentEntry.ArrayStatus) + "." + DarkCloud2Attachment.StatusAttack);
            gbStatus.AddField("Durable", nameof(DarkCloud2AttachmentEntry.ArrayStatus) + "." + DarkCloud2Attachment.StatusEndurance);
            DarkCloud2Elements.AddFields(gbStatus, nameof(DarkCloud2AttachmentEntry.ArrayStatus), DarkCloud2Attachment.StatusFirstElement);

            pnlFields.StartColumn(UseColumnWidth);
            FieldGroup gbSpecials = pnlFields.AddGroup("Special abilities", LabelWidth);
            gbSpecials.AddFileList(nameof(DarkCloud2AttachmentEntry.ListEffectName), DarkCloud2WeaponFields.CreateEffectFile());
            return pnlFields;
        }

        private static void AddItemFields(FieldPanel pnlFields)
        {
            pnlFields.StartColumn(ItemColumnWidth);
            FieldGroup gbItem = pnlFields.AddGroup("Item", LabelWidth);
            gbItem.AddField("Name", nameof(DarkCloud2ItemEntry.Name));
            gbItem.AddLongText("Description", nameof(DarkCloud2ItemEntry.Description));
            gbItem.AddField("Icon picture", nameof(DarkCloud2ItemEntry.IconSheet));
            gbItem.AddField("Icon", nameof(DarkCloud2ItemEntry.IconNumber));
            gbItem.AddField("Model", nameof(DarkCloud2ItemEntry.ModelName));

            FieldGroup gbBag = pnlFields.AddGroup("In the bag", LabelWidth);
            gbBag.AddField("In one cell", nameof(DarkCloud2ItemEntry.StackCount));
            gbBag.AddField("At most", nameof(DarkCloud2ItemEntry.Maximum));
            gbBag.AddField("Goes in the quick slots", nameof(DarkCloud2ItemEntry.HasQuickSlot));

            FieldGroup gbAttributes = pnlFields.AddGroup("What can be done with it", LabelWidth);
            gbAttributes.AddFlagList(nameof(DarkCloud2ItemEntry.Attributes));
        }
    }
}
