using System;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a town holds against the household beside its reputation, and the rumor that makes the rounds in it.
    public sealed class TownLaw
    {
        // What the household owes for its crimes, in coins, and how long the guards still look for it. 0 for nothing.
        public int Fine;
        public double WantedHours;
        // How long the guards know where to find the household, after a call for help, and how long they leave it alone once it paid.
        public double AlertHours;
        public double PardonHours;
        // The fine of a stranger nobody knows and how long the guards look for them, when the household hid its face.
        public int StrangerFine;
        public double StrangerWantedHours;
        // The bonus the household has with the people of the town, or the penalty when it is known to lie, and for how long.
        public int RumorBonus;
        public double RumorHours;

        public void Read(BinaryReader BR)
        {
            Fine = BR.ReadInt32();
            WantedHours = BR.ReadDouble();
            AlertHours = BR.ReadDouble();
            PardonHours = BR.ReadDouble();
            StrangerFine = BR.ReadInt32();
            StrangerWantedHours = BR.ReadDouble();
            RumorBonus = BR.ReadInt32();
            RumorHours = BR.ReadDouble();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Fine);
            BW.Write(WantedHours);
            BW.Write(AlertHours);
            BW.Write(PardonHours);
            BW.Write(StrangerFine);
            BW.Write(StrangerWantedHours);
            BW.Write(RumorBonus);
            BW.Write(RumorHours);
        }

        public void Advance(double Hours)
        {
            WantedHours = Math.Max(0d, WantedHours - Hours);
            if (WantedHours == 0d)
            {
                Fine = 0;
            }

            AlertHours = Math.Max(0d, AlertHours - Hours);
            PardonHours = Math.Max(0d, PardonHours - Hours);
            StrangerWantedHours = Math.Max(0d, StrangerWantedHours - Hours);
            if (StrangerWantedHours == 0d)
            {
                StrangerFine = 0;
            }

            RumorHours = Math.Max(0d, RumorHours - Hours);
            if (RumorHours == 0d)
            {
                RumorBonus = 0;
            }
        }
    }
}
