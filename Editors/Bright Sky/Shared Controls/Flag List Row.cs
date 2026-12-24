using System;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A list of check boxes for a value that can be several of its enumeration's at once. It takes the whole width of its group, whose title
    /// names it.
    /// </summary>
    public class FlagListRow : FieldRow
    {
        private const int MaximumListHeight = 140;
        private const int ListBorder = 6;
        private const int ListSpacing = 6;

        private readonly CheckedListBox lstFlag;
        private readonly Type FlagType;

        public FlagListRow(string Title, string PropertyPath, Type FlagType)
            : base(Title, PropertyPath)
        {
            this.FlagType = FlagType;
            lstFlag = new CheckedListBox();
            lstFlag.CheckOnClick = true;
            lstFlag.IntegralHeight = false;
            foreach (object ActiveFlag in Enum.GetValues(FlagType))
            {
                // The value without any flag is an empty list.
                if (Convert.ToInt32(ActiveFlag) != 0)
                {
                    lstFlag.Items.Add(ActiveFlag);
                }
            }

            lstFlag.ItemCheck += lstFlag_ItemCheck;
        }

        public override int AddControls(GroupBox gbOwner, int RowTop, int FieldLeft, int FieldWidth)
        {
            AddField(gbOwner, lstFlag, LabelLeft, RowTop, FieldLeft + FieldWidth - LabelLeft);
            lstFlag.Height = Math.Min(MaximumListHeight, lstFlag.Items.Count * lstFlag.ItemHeight + ListBorder);
            return lstFlag.Height + ListSpacing;
        }

        protected override void ShowValue(object ShownValue)
        {
            int ShownFlags = 0;
            if (ShownValue != null)
            {
                ShownFlags = Convert.ToInt32(ShownValue);
            }

            for (int F = 0; F < lstFlag.Items.Count; ++F)
            {
                int ActiveFlag = Convert.ToInt32(lstFlag.Items[F]);
                lstFlag.SetItemChecked(F, (ShownFlags & ActiveFlag) == ActiveFlag);
            }
        }

        private void lstFlag_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (IsFilling)
            {
                return;
            }

            int ChangedFlags = Convert.ToInt32(GetValue());
            int ChangedFlag = Convert.ToInt32(lstFlag.Items[e.Index]);
            if (e.NewValue == CheckState.Checked)
            {
                ChangedFlags |= ChangedFlag;
            }
            else
            {
                ChangedFlags &= ~ChangedFlag;
            }

            if (GetProperty().PropertyType.IsEnum)
            {
                ChangeValue(Enum.ToObject(FlagType, ChangedFlags));
            }
            else
            {
                ChangeValue(ChangedFlags);
            }
        }
    }
}
