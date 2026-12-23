using System;
using System.Collections;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// Fields side by side for an array of numbers that always has the same length, such as a value for each phase of a shot.
    /// </summary>
    public class NumberArrayRow : FieldRow
    {
        private const int BoxSpacing = 4;

        private readonly List<NumberBox> ListNumberBox;

        public NumberArrayRow(string Title, string PropertyPath, Type NumberType, int NumberCount)
            : base(Title, PropertyPath)
        {
            ListNumberBox = new List<NumberBox>();
            for (int N = 0; N < NumberCount; ++N)
            {
                NumberBox NewBox = new NumberBox(NumberType);
                NewBox.Tag = N;
                NewBox.ValueChanged += NumberBox_ValueChanged;
                ListNumberBox.Add(NewBox);
            }
        }

        public override int AddControls(GroupBox gbOwner, int RowTop, int FieldLeft, int FieldWidth)
        {
            AddLabel(gbOwner, RowTop);
            int BoxWidth = (FieldWidth + BoxSpacing) / ListNumberBox.Count - BoxSpacing;
            for (int N = 0; N < ListNumberBox.Count; ++N)
            {
                AddField(gbOwner, ListNumberBox[N], FieldLeft + N * (BoxWidth + BoxSpacing), RowTop, BoxWidth);
            }

            return RowHeight;
        }

        protected override void ShowValue(object ShownValue)
        {
            for (int N = 0; N < ListNumberBox.Count; ++N)
            {
                if (ShownValue == null)
                {
                    ListNumberBox[N].ShowNumber(0);
                }
                else
                {
                    ListNumberBox[N].ShowNumber(((IList)ShownValue)[N]);
                }
            }
        }

        private void NumberBox_ValueChanged(object sender, EventArgs e)
        {
            if (IsFilling)
            {
                return;
            }

            NumberBox ChangedBox = (NumberBox)sender;
            GetList()[(int)ChangedBox.Tag] = ChangedBox.GetNumber();
            TellChanged();
        }
    }
}
