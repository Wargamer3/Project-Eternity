using System.Collections;
using System.ComponentModel;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A line of a list of texts, for the property grid to edit.
    /// </summary>
    public class ListText
    {
        private readonly IList ListLine;
        private readonly int LineIndex;

        public ListText(IList ListLine, int LineIndex)
        {
            this.ListLine = ListLine;
            this.LineIndex = LineIndex;
        }

        public override string ToString()
        {
            return Text;
        }

        #region Properties

        [Category("Text"),
        Description("The text of this line of the list.")]
        public string Text
        {
            get
            {
                return (string)ListLine[LineIndex];
            }
            set
            {
                ListLine[LineIndex] = value;
            }
        }

        #endregion
    }
}
