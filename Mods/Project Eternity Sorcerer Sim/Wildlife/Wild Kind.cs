using System;
using System.IO;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// What lives in a habitat, how many of them, when they come out and how they take a sorcerer who comes near.
    /// </summary>
    public sealed class WildKind
    {
        // Shy: it runs away. Wary: it warns first, and attacks those who stay. Fierce: it attacks as soon as it sees someone.
        public enum Tempers { Shy, Wary, Fierce }

        public enum Skies { Any, Clear, Cloudy, Rain, Fog }

        // Relative to Content/Life Sim/Bestiary, without its extension.
        public string BestiaryPath;
        // Relative to Content/Life Sim/Characters/Models. Empty for the model of the sheet.
        public string LookPath;
        public Tempers Temper;
        public int CreatureCount;
        // The first hour is after the last one for those who come out at night.
        public int FirstHour;
        public int LastHour;
        public Skies Sky;
        // The hours of the world before another one takes the place of one that was beaten or driven away.
        public int ReturnHours;
        // Nothing lives there for a sorcerer who is not that well known yet.
        public CepterRank.Ranks NeededRank;

        public WildKind()
        {
            BestiaryPath = string.Empty;
            LookPath = string.Empty;
            Temper = Tempers.Wary;
            CreatureCount = 1;
            FirstHour = 0;
            LastHour = 24;
            Sky = Skies.Any;
            ReturnHours = 48;
            NeededRank = CepterRank.Ranks.Novice;
        }

        public WildKind(BinaryReader BR)
        {
            BestiaryPath = BR.ReadString();
            LookPath = BR.ReadString();
            Temper = (Tempers)BR.ReadByte();
            CreatureCount = BR.ReadInt32();
            FirstHour = BR.ReadInt32();
            LastHour = BR.ReadInt32();
            Sky = (Skies)BR.ReadByte();
            ReturnHours = BR.ReadInt32();
            NeededRank = Enum.Parse<CepterRank.Ranks>(BR.ReadString());
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(BestiaryPath);
            BW.Write(LookPath);
            BW.Write((byte)Temper);
            BW.Write(CreatureCount);
            BW.Write(FirstHour);
            BW.Write(LastHour);
            BW.Write((byte)Sky);
            BW.Write(ReturnHours);
            BW.Write(NeededRank.ToString());
        }

        public WildKind Copy()
        {
            WildKind Clone = new WildKind();
            Clone.BestiaryPath = BestiaryPath;
            Clone.LookPath = LookPath;
            Clone.Temper = Temper;
            Clone.CreatureCount = CreatureCount;
            Clone.FirstHour = FirstHour;
            Clone.LastHour = LastHour;
            Clone.Sky = Sky;
            Clone.ReturnHours = ReturnHours;
            Clone.NeededRank = NeededRank;
            return Clone;
        }

        public bool IsOutAt(double Hour)
        {
            if (FirstHour <= LastHour)
            {
                return Hour >= FirstHour && Hour < LastHour;
            }

            return Hour >= FirstHour || Hour < LastHour;
        }
    }
}
