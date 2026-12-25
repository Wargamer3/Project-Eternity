using System.ComponentModel;
using ProjectEternity.Editors.BrightSkyControls;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// A text of the menus or a notice of the game as the editor shows it.
    /// </summary>
    public class MessageEntry
    {
        private readonly EditedMessageFile Messages;
        private readonly int _Number;

        public MessageEntry(EditedMessageFile Messages, int Number)
        {
            this.Messages = Messages;
            _Number = Number;
        }

        #region Properties

        [Category("Text"),
        Description("The number the game asks for the text by.")]
        public int Number
        {
            get
            {
                return _Number;
            }
        }

        [Category("Text"),
        Description("The text. {name}, {number} and the other words between braces are what the game puts there: a name, a count, the picture of a button. The font has no accents.")]
        public string Text
        {
            get
            {
                return Messages.GetText(_Number);
            }
            set
            {
                Messages.SetText(_Number, value);
            }
        }

        [Category("Text"),
        Browsable(false),
        Description("The text on one row, for the list.")]
        public string ShownText
        {
            get
            {
                return Text.Replace('\n', ' ');
            }
        }

        #endregion
    }
}
