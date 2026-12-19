using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How many models a group of pieces drew at each authored detail level, and how many pieces fell back to boxes.
    public sealed class PieceLodCounts
    {
        // The last level also holds the levels past it.
        const int LevelCount = 4;

        readonly int[] ArrayModelsByLevel;
        // Pieces drawn as plain boxes because their model is missing or not loaded.
        public int Boxes;
        // Models whose detail levels all left them out, being too small on screen.
        public int Hidden;
        // Where each counted model and box drew, for the editor's active LOD overlay. Clear leaves it alone; the frame ends it.
        public readonly DrawnPieceLods Drawn;

        public PieceLodCounts()
        {
            ArrayModelsByLevel = new int[LevelCount];
            Drawn = new DrawnPieceLods();
        }

        public int Total
        {
            get
            {
                int Count = Boxes + Hidden;
                for (int L = 0; L < LevelCount; L++)
                {
                    Count += ArrayModelsByLevel[L];
                }

                return Count;
            }
        }

        public void Clear()
        {
            for (int L = 0; L < LevelCount; L++)
            {
                ArrayModelsByLevel[L] = 0;
            }

            Boxes = 0;
            Hidden = 0;
        }

        // Level 0 is full detail; a negative level means every detail level left the model out. RenderPoint is where the model drew,
        // relative to the world anchor of the draw.
        public void AddModel(int Level, Vector3 RenderPoint)
        {
            if (Level < 0)
            {
                Hidden++;
                Drawn.Add(RenderPoint, DrawnPieceLods.HiddenLevel);
                return;
            }
            Drawn.Add(RenderPoint, Level);

            if (Level >= LevelCount)
            {
                Level = LevelCount - 1;
            }
            ArrayModelsByLevel[Level]++;
        }

        public void AddBox(Vector3 RenderPoint)
        {
            Boxes++;
            Drawn.Add(RenderPoint, DrawnPieceLods.BoxLevel);
        }

        // The counts that are not zero, such as "LOD0 40, LOD1 12, boxes 3", or an empty string.
        public string Describe()
        {
            if (Total == 0)
            {
                return string.Empty;
            }

            StringBuilder Text = new StringBuilder();
            bool HasEntry = false;
            for (int L = 0; L < LevelCount; L++)
            {
                if (ArrayModelsByLevel[L] == 0)
                {
                    continue;
                }

                string Name = "LOD" + L;
                if (L == LevelCount - 1)
                {
                    Name += "+";
                }
                AppendEntry(Text, HasEntry, Name, ArrayModelsByLevel[L]);
                HasEntry = true;
            }

            if (Hidden > 0)
            {
                AppendEntry(Text, HasEntry, "hidden", Hidden);
                HasEntry = true;
            }

            if (Boxes > 0)
            {
                AppendEntry(Text, HasEntry, "boxes", Boxes);
            }

            return Text.ToString();
        }

        static void AppendEntry(StringBuilder Text, bool HasEntry, string Name, int Count)
        {
            if (HasEntry)
            {
                Text.Append(", ");
            }

            Text.Append(Name);
            Text.Append(' ');
            Text.Append(Count);
        }
    }
}
