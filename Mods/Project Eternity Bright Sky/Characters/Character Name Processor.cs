using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part of a text that is only read: the balloon draws the letters itself.
    /// </summary>
    public class ReadTextPart : DynamicTextPart
    {
        public ReadTextPart(DynamicText Owner, string OriginalText)
            : base(Owner, OriginalText, string.Empty)
        {
        }

        public override Vector2 UpdatePosition()
        {
            return Position;
        }

        public override void Update(GameTime gameTime)
        {
        }

        public override void Draw(CustomSpriteBatch g, Vector2 Offset)
        {
        }
    }

    /// <summary>
    /// The name the player gave a character; the name of the tag when nobody in the party has it.
    /// </summary>
    public class CharacterNamePart : ReadTextPart
    {
        private readonly Dictionary<string, string> DicGivenName;

        public CharacterNamePart(DynamicText Owner, Dictionary<string, string> DicGivenName)
            : base(Owner, string.Empty)
        {
            this.DicGivenName = DicGivenName;
        }

        public override void OnTextRead(string TextRead)
        {
            OriginalText = TextRead;
            if (DicGivenName.ContainsKey(TextRead))
            {
                OriginalText = DicGivenName[TextRead];
            }
        }
    }

    /// <summary>
    /// Reads the {{Name:Toan}} tags of a scene's texts. The text of any other tag stays, without its tag.
    /// </summary>
    public class CharacterNameProcessor : DynamicTextProcessor
    {
        private const string NamePrefix = "Name:";
        private const string TagStart = "{{";
        private const string TagEnd = "}}";
        private const char PrefixEnd = ':';

        private readonly DynamicText Owner;
        private readonly Dictionary<string, string> DicGivenName;

        public CharacterNameProcessor(DynamicText Owner, Dictionary<string, string> DicGivenName)
        {
            this.Owner = Owner;
            this.DicGivenName = DicGivenName;
        }

        public override void Load(ContentManager Content)
        {
        }

        public override DynamicTextPart GetTextObject(string Prefix)
        {
            if (Prefix == NamePrefix)
            {
                return new CharacterNamePart(Owner, DicGivenName);
            }

            return new ReadTextPart(Owner, string.Empty);
        }

        public override DynamicTextPart ParseText(string Text)
        {
            return new ReadTextPart(Owner, Text);
        }

        /// <summary>
        /// The text with the given names in place of their tags, its highlighted lines (HighlightedLine) still marked.
        /// </summary>
        public static string WriteNames(string Text, Dictionary<string, string> DicGivenName)
        {
            if (Text.IndexOf(HighlightedLine.TagStart, StringComparison.Ordinal) < 0)
            {
                return WriteLineNames(Text, DicGivenName);
            }

            string[] ArrayLine = Text.Replace("\r", string.Empty).Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                string Letters = WriteLineNames(HighlightedLine.GetLetters(ArrayLine[L]), DicGivenName);
                if (HighlightedLine.IsHighlighted(ArrayLine[L]))
                {
                    Letters = HighlightedLine.Highlight(Letters);
                }

                ArrayLine[L] = Letters;
            }

            return string.Join("\n", ArrayLine);
        }

        /// <summary>
        /// A text without a tag, or whose last tag isn't whole, stays as it was typed.
        /// </summary>
        private static string WriteLineNames(string Text, Dictionary<string, string> DicGivenName)
        {
            int LastTagIndex = Text.LastIndexOf(TagStart, StringComparison.Ordinal);
            if (LastTagIndex < 0)
            {
                return Text;
            }

            int PrefixEndIndex = Text.IndexOf(PrefixEnd, LastTagIndex);
            if (PrefixEndIndex < 0 || Text.IndexOf(TagEnd, PrefixEndIndex, StringComparison.Ordinal) < 0)
            {
                return Text;
            }

            DynamicText TaggedText = new DynamicText();
            CharacterNameProcessor NameProcessor = new CharacterNameProcessor(TaggedText, DicGivenName);
            TaggedText.SetDefaultProcessor(NameProcessor);
            TaggedText.ListProcessor.Add(NameProcessor);
            TaggedText.Root = NameProcessor.ParseText(string.Empty);
            TaggedText.ParseText(Text);
            return GetReadText(TaggedText.Root);
        }

        private static string GetReadText(DynamicTextPart TextPart)
        {
            string ReadText = TextPart.OriginalText;
            foreach (DynamicTextPart SubPart in TextPart.ListSubTextSection)
            {
                ReadText += GetReadText(SubPart);
            }

            return ReadText;
        }
    }
}
