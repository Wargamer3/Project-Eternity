using System.IO;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A message file (.mes) that an editor changes some texts of. Several editors can have the same file open: saving only writes the texts changed here
    /// over the file as it is by then.
    /// </summary>
    public class EditedMessageFile
    {
        private readonly string FilePath;
        private readonly MessageGlyphTable Glyphs;
        private readonly Dictionary<int, string> DicChangedText;
        private MenuMessageFile Messages;

        /// <summary>
        /// A missing file is added to ListLoadError and has no message.
        /// </summary>
        public EditedMessageFile(string FilePath, List<string> ListLoadError)
        {
            this.FilePath = FilePath;
            Glyphs = new MessageGlyphTable(ListLoadError);
            DicChangedText = new Dictionary<int, string>();
            if (File.Exists(FilePath))
            {
                Messages = new MenuMessageFile(File.ReadAllBytes(FilePath));
            }
            else
            {
                ListLoadError.Add("Missing " + FilePath);
                Messages = new MenuMessageFile(new byte[0]);
            }
        }

        public List<int> GetNumbers()
        {
            return new List<int>(Messages.ListNumber);
        }

        public string GetText(int MessageNumber)
        {
            return Messages.GetText(MessageNumber, Glyphs);
        }

        public void SetText(int MessageNumber, string Text)
        {
            Messages.SetText(MessageNumber, Text, Glyphs);
            DicChangedText[MessageNumber] = Text;
        }

        public void Save()
        {
            if (DicChangedText.Count == 0)
            {
                return;
            }

            Messages = new MenuMessageFile(File.ReadAllBytes(FilePath));
            foreach (KeyValuePair<int, string> ActiveChange in DicChangedText)
            {
                Messages.SetText(ActiveChange.Key, ActiveChange.Value, Glyphs);
            }

            Messages.Save(FilePath);
            DicChangedText.Clear();
        }
    }
}
