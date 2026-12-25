using System.Collections.Generic;
using ProjectEternity.Editors.BrightSkyControls;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// The texts of a message file under a title.
    /// </summary>
    public class MessageGroup
    {
        public readonly string Title;
        public readonly List<MessageEntry> ListEntry;

        /// <summary>
        /// The texts from FirstHidden to LastHidden are left out: another editor has them.
        /// </summary>
        public MessageGroup(string Title, EditedMessageFile Messages, int FirstHidden, int LastHidden)
        {
            this.Title = Title;
            ListEntry = new List<MessageEntry>();
            foreach (int MessageNumber in Messages.GetNumbers())
            {
                if (MessageNumber < FirstHidden || MessageNumber > LastHidden)
                {
                    ListEntry.Add(new MessageEntry(Messages, MessageNumber));
                }
            }
        }
    }
}
