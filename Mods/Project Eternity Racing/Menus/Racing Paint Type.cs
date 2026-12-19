using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A paint type of the garage's paint menu, as FIUIPaintSelect's m_sPaintTypeNames: its name and its palette, each paint with the career's paint
    /// set that opens it, its PaintSet field, as FIPaintProvider lists only the paints of unlocked sets (0x82d481f8 in default.xex).
    /// </summary>
    public class RacingPaintType
    {
        public readonly string Name;
        public readonly List<RacingPaintSwatch> ListPaint;
        private readonly List<int> ListPaintSetIndex;

        public RacingPaintType(ContentManager Content, string Name, Dictionary<string, string> DicPaintValueByField)
        {
            this.Name = Name;

            ListPaint = new List<RacingPaintSwatch>();
            ListPaintSetIndex = new List<int>();
            for (int P = 0; DicPaintValueByField.ContainsKey("Picture" + P); ++P)
            {
                ListPaint.Add(new RacingPaintSwatch(Content, DicPaintValueByField, P));
                ListPaintSetIndex.Add(int.Parse(DicPaintValueByField["PaintSet" + P]));
            }
        }

        public List<RacingPaintSwatch> GetListUnlockedPaint(RacingCareerProgress Progress)
        {
            List<RacingPaintSwatch> ListUnlockedPaint = new List<RacingPaintSwatch>();
            for (int P = 0; P < ListPaint.Count; ++P)
            {
                if (Progress.IsUnlocked(RacingCareerUnlock.PaintSetsCategory, ListPaintSetIndex[P]))
                {
                    ListUnlockedPaint.Add(ListPaint[P]);
                }
            }

            return ListUnlockedPaint;
        }
    }
}
