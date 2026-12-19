using System.Text;
using System.Globalization;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// The TEX_ lines of a character's info.cfg, as CTextureAnime::LoadCFGFile reads them: TEX_ANIME n,on picks group n and turns it on or
    /// off, then each TEX_ANIME_DATA "source",x,y,w,h,"destination",x,y,duration,hold, TEX_ANIME_DATA2 (the same then the linked group) and
    /// TEX_SCROLL_DATA "source",x,y,w,h,"destination",x,y,step x,step y,duration,hold adds a record to it; a hold turns the duration into -1.
    /// </summary>
    public static class DarkCloudTextureAnimations
    {
        private const string GroupTag = "TEX_ANIME";
        private const string CopyTag = "TEX_ANIME_DATA";
        private const string LinkedCopyTag = "TEX_ANIME_DATA2";
        private const string ScrollTag = "TEX_SCROLL_DATA";
        private const int CopyArgumentCount = 10;
        private const int LinkedCopyArgumentCount = 11;
        private const int ScrollArgumentCount = 12;

        public static List<MonsterTextureGroup> ReadGroups(byte[] ArrayConfig)
        {
            List<MonsterTextureGroup> ListGroup = new List<MonsterTextureGroup>();
            MonsterTextureGroup ActiveGroup = null;
            string Config = Encoding.Latin1.GetString(ArrayConfig);

            foreach (string ActiveLine in Config.Split('\n'))
            {
                string Line = ActiveLine;
                int CommentIndex = Line.IndexOf("//");
                if (CommentIndex >= 0)
                {
                    Line = Line.Substring(0, CommentIndex);
                }

                Line = Line.Trim();
                string Tag = GetTag(Line);
                if (Tag == null)
                {
                    continue;
                }

                string[] ArrayValue = Line.Substring(Tag.Length).Split(',');
                for (int V = 0; V < ArrayValue.Length; ++V)
                {
                    ArrayValue[V] = ArrayValue[V].Trim().Trim('"');
                }

                if (Tag == GroupTag)
                {
                    if (ArrayValue.Length < 2)
                    {
                        continue;
                    }

                    ActiveGroup = GetGroup(ListGroup, ReadInteger(ArrayValue[0]));
                    ActiveGroup.IsEnabled = ReadInteger(ArrayValue[1]) != 0;
                    continue;
                }

                // Records before any TEX_ANIME line go to group 0 (now_group starts at 0).
                if (ActiveGroup == null)
                {
                    ActiveGroup = GetGroup(ListGroup, 0);
                }

                MonsterTextureFrame NewFrame = ReadFrame(Tag, ArrayValue);
                if (NewFrame != null)
                {
                    ActiveGroup.ListFrame.Add(NewFrame);
                }
            }

            return ListGroup;
        }

        /// <summary>
        /// The tag a line starts with, the longest first so TEX_ANIME_DATA2 is not read as TEX_ANIME_DATA; null for any other line, TEX_ANIME_END
        /// included (it does nothing).
        /// </summary>
        private static string GetTag(string Line)
        {
            if (StartsWithTag(Line, LinkedCopyTag))
            {
                return LinkedCopyTag;
            }

            if (StartsWithTag(Line, CopyTag))
            {
                return CopyTag;
            }

            if (StartsWithTag(Line, ScrollTag))
            {
                return ScrollTag;
            }

            if (StartsWithTag(Line, GroupTag))
            {
                return GroupTag;
            }

            return null;
        }

        private static bool StartsWithTag(string Line, string Tag)
        {
            return Line.StartsWith(Tag) && Line.Length > Tag.Length && char.IsWhiteSpace(Line[Tag.Length]);
        }

        private static MonsterTextureGroup GetGroup(List<MonsterTextureGroup> ListGroup, int Number)
        {
            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                if (ActiveGroup.Number == Number)
                {
                    return ActiveGroup;
                }
            }

            MonsterTextureGroup NewGroup = new MonsterTextureGroup(Number);
            ListGroup.Add(NewGroup);
            return NewGroup;
        }

        private static MonsterTextureFrame ReadFrame(string Tag, string[] ArrayValue)
        {
            int ArgumentCount = CopyArgumentCount;
            if (Tag == LinkedCopyTag)
            {
                ArgumentCount = LinkedCopyArgumentCount;
            }
            else if (Tag == ScrollTag)
            {
                ArgumentCount = ScrollArgumentCount;
            }

            if (ArrayValue.Length < ArgumentCount)
            {
                return null;
            }

            MonsterTextureFrame NewFrame = new MonsterTextureFrame();
            NewFrame.SourceName = ArrayValue[0];
            NewFrame.SourceX = ReadInteger(ArrayValue[1]);
            NewFrame.SourceY = ReadInteger(ArrayValue[2]);
            NewFrame.Width = ReadInteger(ArrayValue[3]);
            NewFrame.Height = ReadInteger(ArrayValue[4]);
            NewFrame.DestinationName = ArrayValue[5];
            NewFrame.DestinationX = ReadInteger(ArrayValue[6]);
            NewFrame.DestinationY = ReadInteger(ArrayValue[7]);

            int DurationIndex = 8;
            if (Tag == ScrollTag)
            {
                NewFrame.Kind = MonsterTextureFrame.FrameKinds.Scroll;
                NewFrame.ScrollStepX = ReadFloat(ArrayValue[8]);
                NewFrame.ScrollStepY = ReadFloat(ArrayValue[9]);
                DurationIndex = 10;
            }

            NewFrame.Duration = ReadInteger(ArrayValue[DurationIndex]);
            if (ReadInteger(ArrayValue[DurationIndex + 1]) != 0)
            {
                NewFrame.Duration = MonsterTextureFrame.HoldDuration;
            }

            if (Tag == LinkedCopyTag)
            {
                NewFrame.LinkedGroup = ReadInteger(ArrayValue[10]);
            }

            return NewFrame;
        }

        private static int ReadInteger(string Value)
        {
            int Result;
            int.TryParse(Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out Result);
            return Result;
        }

        private static float ReadFloat(string Value)
        {
            float Result;
            float.TryParse(Value, NumberStyles.Float, CultureInfo.InvariantCulture, out Result);
            return Result;
        }
    }
}
