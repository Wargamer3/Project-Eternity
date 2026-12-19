using System.Text;
using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// A KEY line of a model's info.cfg: the key frames of one motion and the frames it advances each tick (60 per second).
    /// The Dark Cloud Explorer exports each KEY line as one glTF animation of that range at that speed; the import keeps them as MonsterMotion.
    /// </summary>
    public class DarkCloudMotionKey
    {
        public readonly int Start;
        public readonly int End;
        public readonly float Speed;

        public DarkCloudMotionKey(int Start, int End, float Speed)
        {
            this.Start = Start;
            this.End = End;
            this.Speed = Speed;
        }

        /// <summary>
        /// The number a cfg's first KEY line plays as (KEY_START, such as 300 in the event packs that add motions to Toan), or 0 without one.
        /// </summary>
        public static int ReadFirstKey(byte[] ArrayConfig)
        {
            int FirstKey = 0;
            foreach (string ActiveLine in Encoding.Latin1.GetString(ArrayConfig).Split('\n'))
            {
                string Line = ActiveLine;
                int CommentIndex = Line.IndexOf("//");
                if (CommentIndex >= 0)
                {
                    Line = Line.Substring(0, CommentIndex);
                }

                Line = Line.Trim();
                if (!Line.StartsWith("KEY_START") || Line.Length <= 9 || !char.IsWhiteSpace(Line[9]))
                {
                    continue;
                }

                int.TryParse(Line.Substring(9).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out FirstKey);
            }

            return FirstKey;
        }

        /// <summary>
        /// Every KEY line of an info.cfg, in order. Lines are "KEY start, end, speed, // comment".
        /// </summary>
        public static List<DarkCloudMotionKey> ReadKeys(byte[] ArrayConfig)
        {
            List<DarkCloudMotionKey> ListKey = new List<DarkCloudMotionKey>();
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
                if (!Line.StartsWith("KEY") || Line.StartsWith("KEY_") || Line.Length < 4 || !char.IsWhiteSpace(Line[3]))
                {
                    continue;
                }

                string[] ArrayValue = Line.Substring(3).Split(',');
                if (ArrayValue.Length < 3)
                {
                    continue;
                }

                int Start;
                int End;
                float Speed;
                int.TryParse(ArrayValue[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out Start);
                int.TryParse(ArrayValue[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out End);
                float.TryParse(ArrayValue[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out Speed);
                ListKey.Add(new DarkCloudMotionKey(Start, End, Speed));
            }

            return ListKey;
        }
    }
}
