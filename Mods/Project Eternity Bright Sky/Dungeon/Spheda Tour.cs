using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Spheda Practice Area of the title's extras: Max plays nine holes, one after the other, for a place in the records.
    /// </summary>
    public class SphedaTour
    {
        public const int HoleCount = 9;

        /// <summary>
        /// SetHorlScore and GetHorlScore: the hole played, and the total of all.
        /// </summary>
        private const int ActiveSlot = -1;
        private const int StartProgram = 6000;
        private const int OtherProgram = 6001;

        /// <summary>
        /// DebugGetItem(15): the club in Max's hand and those in the bag.
        /// </summary>
        public const int HeldClub = 10;
        public static readonly int[] ArrayBagClub = { 9, 11, 12, 13, 14 };

        public static readonly SphedaHole[] ArrayHole =
        {
            new SphedaHole(GridDungeon.FirstDungeon, 1, "d01f01", "mstage0", StartProgram, new Vector3(0f, 30f, 0f), new Vector3(640f, 3f, 1280f), 3),
            new SphedaHole(GridDungeon.ButterflyWood, 1, "d02f01", "mstage1", StartProgram, new Vector3(960f, 30f, 960f), new Vector3(640f, 3f, 1920f), 3),
            new SphedaHole(GridDungeon.StarlightCanyon, 1, "d03f01", "mstage2", StartProgram, new Vector3(1600f, 30f, 960f), new Vector3(1600f, 5f, 2880f), 3),
            new SphedaHole(GridDungeon.OceanCave, 6, "d04f01", "mstage3", StartProgram, new Vector3(1280f, 30f, 0f), new Vector3(1280f, 3f, 3840f), 4),
            new SphedaHole(GridDungeon.MountGundor, 1, "d05f01", "mstage4", StartProgram, new Vector3(2800f, 30f, 800f), new Vector3(1600f, 3f, 5600f), 15),
            new SphedaHole(GridDungeon.MountGundor, 17, "d05f02", "mstage5", OtherProgram, new Vector3(0f, 30f, 4000f), new Vector3(2800f, 3f, 800f), 6),
            new SphedaHole(GridDungeon.MoonFlowerPalace, 1, "d06f01", "mstage6", StartProgram, new Vector3(1600f, 30f, 1600f), new Vector3(2800f, 3f, 2800f), 10),
            new SphedaHole(GridDungeon.ZelmiteMine, 1, "d07f01", "mstage7", StartProgram, new Vector3(1280f, 30f, 2560f), new Vector3(1280f, 3f, 3200f), 7),
            new SphedaHole(GridDungeon.FirstDungeon, 1, "d01f01", "mstage8", OtherProgram, new Vector3(0f, 30f, 4480f), new Vector3(4160f, 3f, 4480f), 7),
        };

        public readonly BrightSky2Extras Extras;
        public readonly SphedaRecords Records;
        public readonly int[] ArrayScore;
        private readonly Random ColorRandom;

        /// <summary>
        /// The hole whose floor is made next, and the one the scores are for, which the script gives once it is there.
        /// </summary>
        public SphedaHole FloorHole;
        public int HoleNumber;
        public string PlayerName;

        public SphedaTour(Random ColorRandom)
        {
            this.ColorRandom = ColorRandom;
            Extras = BrightSky2Extras.Read();
            Records = Extras.Records;
            ArrayScore = new int[HoleCount];
            FloorHole = ArrayHole[0];
            HoleNumber = 0;
            PlayerName = string.Empty;
        }

        /// <summary>
        /// The hole a script's program starts, or null when it is not one's.
        /// </summary>
        public static SphedaHole GetHole(string ScriptName, int Program)
        {
            foreach (SphedaHole ActiveHole in ArrayHole)
            {
                if (ActiveHole.Program == Program && GridDungeon.GetDungeon(ActiveHole.DungeonNumber).TourScriptName == ScriptName)
                {
                    return ActiveHole;
                }
            }

            return null;
        }

        /// <summary>
        /// CSphidaData::InitPlay.
        /// </summary>
        public void Clear()
        {
            HoleNumber = 0;
            PlayerName = string.Empty;
            Array.Clear(ArrayScore, 0, HoleCount);
        }

        public void SetScore(int Slot, int Score)
        {
            if (Slot == ActiveSlot)
            {
                Slot = HoleNumber;
            }

            if (Slot >= 0 && Slot < HoleCount)
            {
                ArrayScore[Slot] = Score;
            }
        }

        public int GetScore(int Slot)
        {
            if (Slot == ActiveSlot)
            {
                int Total = 0;
                foreach (int HoleScore in ArrayScore)
                {
                    Total += HoleScore;
                }

                return Total;
            }

            if (Slot >= HoleCount)
            {
                return 0;
            }

            return ArrayScore[Slot];
        }

        /// <summary>
        /// The colours of the ball and of the distortion come out by chance, each on its own.
        /// </summary>
        public int GetNextColor()
        {
            return ColorRandom.Next(StoryEventSpheda.ColorCount);
        }

        /// <summary>
        /// The end of the nine holes: the player's place in the records, which are kept at once.
        /// </summary>
        public void EnterScore()
        {
            Records.Enter(new SphedaRecord(PlayerName, GetScore(ActiveSlot), ArrayScore));
            Extras.Write();
        }
    }
}
