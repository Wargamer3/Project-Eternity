using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A TEX_ANIME group of a map: the records it plays one after the other, those that wait no tick together with the next (mgCTextureAnime::TexAnime).
    /// </summary>
    public class GridTextureGroup
    {
        public readonly List<GridTextureRecord> ListRecord;
        public readonly bool IsEnabled;

        private int CurrentRecord;
        private int TickCount;

        public GridTextureGroup(bool IsEnabled)
        {
            this.IsEnabled = IsEnabled;
            ListRecord = new List<GridTextureRecord>();
            CurrentRecord = 0;
            TickCount = 0;
        }

        /// <summary>
        /// The records of this tick, in the order they are drawn.
        /// </summary>
        public void AddShownRecords(List<GridTextureRecord> ListShownRecord)
        {
            int R = CurrentRecord;
            ListShownRecord.Add(ListRecord[R]);
            while (ListRecord[R].Wait == 0 && R + 1 < ListRecord.Count)
            {
                ++R;
                ListShownRecord.Add(ListRecord[R]);
            }

            ++TickCount;
            if (ListRecord[R].Wait < 0)
            {
                TickCount = 0;
            }
            else if (TickCount > ListRecord[R].Wait)
            {
                TickCount = 0;
                CurrentRecord = (R + 1) % ListRecord.Count;
            }
        }
    }
}
