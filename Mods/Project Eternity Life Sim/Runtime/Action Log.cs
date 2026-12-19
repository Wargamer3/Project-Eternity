using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionLogHolder
    {
        public struct ActionLog
        {
            public static DynamicText TextParser;
            public DynamicText DescriptionText;

            public DateTime TimeLogged;
            public string TextLogged;
            // A line of a fight, colored for its reader; null for other entries.
            public CombatLogLine CombatLine;
            // How many steps in the entry is drawn: an outcome lies under the action that brought it about.
            public int Indent;

            public ActionLog(string TextLogged)
            {
                TimeLogged = DateTime.Now;
                this.TextLogged = TextLogged;
                CombatLine = null;
                Indent = 0;
                DescriptionText = null;
                if (TextParser != null)
                {
                    DescriptionText = TextParser.Copy();
                    DescriptionText.ParseText(TextLogged);
                }
            }

            public ActionLog(CombatLogLine CombatLine, int Indent, SkirmishSide ReaderSide)
            {
                TimeLogged = DateTime.Now;
                TextLogged = CombatLine.GetPlainText();
                this.CombatLine = CombatLine;
                this.Indent = Indent;
                DescriptionText = null;
                if (TextParser != null)
                {
                    DescriptionText = TextParser.Copy();
                    DescriptionText.ParseText(CombatLine.GetColoredText(ReaderSide));
                }
            }
        }

        public List<ActionLog> ListLog;

        public ActionLogHolder()
        {
            ListLog = new List<ActionLog>();
        }

        public void AddLog(string NewLog)
        {
            ListLog.Add(new ActionLog(NewLog));
        }

        // A line of a fight, its combatants colored as allies or foes of a reader on ReaderSide.
        public void AddLog(CombatLogLine NewLine, int Indent, SkirmishSide ReaderSide)
        {
            ListLog.Add(new ActionLog(NewLine, Indent, ReaderSide));
        }

        public void ReplaceLastLog(string NewLog)
        {
            ListLog[ListLog.Count - 1] = new ActionLog(NewLog);
        }

        public void RemoveOldestLog()
        {
            ListLog.RemoveAt(0);
        }

        public static void InitTextParser(ContentManager Content, SpriteFont fntMenuText, Color TextColor)
        {
            ActionLog.TextParser = new DynamicText();
            ActionLog.TextParser.TextMaxWidthInPixel = 300;
            ActionLog.TextParser.LineHeight = fntMenuText.LineSpacing;
            ActionLog.TextParser.TextColor = TextColor;
            ActionLog.TextParser.ListProcessor.Add(new RegularTextProcessor(ActionLog.TextParser, fntMenuText));
            IconProcessor IconParser = new IconProcessor(ActionLog.TextParser);
            ActionLog.TextParser.ListProcessor.Add(IconParser);
            ActionLog.TextParser.ListProcessor.Add(new DiceRollProcessor(ActionLog.TextParser, fntMenuText));
            ActionLog.TextParser.ListProcessor.Add(new DiceResultProcessor(ActionLog.TextParser, fntMenuText));
            ActionLog.TextParser.ListProcessor.Add(new DefaultTextProcessor(ActionLog.TextParser, fntMenuText));
            ActionLog.TextParser.SetDefaultProcessor(new DefaultTextProcessor(ActionLog.TextParser, fntMenuText));
            ActionLog.TextParser.Load(Content);

            //IconParser.PreloadImage("rarityE", Symbols.sprRarityE);
        }
    }
}
