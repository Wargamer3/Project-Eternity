using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Shield
    {
        public readonly string RelativePath = string.Empty;
        public string Name;
        public string Description;
        public string Bulk = "";
        public int RaisedBonus = 2;
        public int Hardness = 5;
        public int HitPoints = 20;
        public int BrokenThreshold = 10;
        // Speed lost while holding the shield, in feet.
        public int SpeedPenaltyFeet;

        public List<string> ListSpecialEffect;

        public Shield()
        {
            Name = string.Empty;
            Description = string.Empty;

            ListSpecialEffect = new List<string>();
        }

        public Shield(string ShieldPath, ContentManager Content)
            : this(File.OpenRead(ContentPaths.GetReadPath("Content/Life Sim/Shields/" + ShieldPath + ".pes")))
        {
            RelativePath = ShieldPath;
        }

        public Shield(Stream Data)
            : this()
        {
            using BinaryReader BR = new BinaryReader(Data, Encoding.UTF8);
            Name = BR.ReadString();
            Description = BR.ReadString();
            Bulk = BR.ReadString();
            RaisedBonus = BR.ReadInt32();
            Hardness = BR.ReadInt32();
            HitPoints = BR.ReadInt32();
            BrokenThreshold = BR.ReadInt32();
            SpeedPenaltyFeet = BR.ReadInt32();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(Description);
            BW.Write(Bulk);
            BW.Write(RaisedBonus);
            BW.Write(Hardness);
            BW.Write(HitPoints);
            BW.Write(BrokenThreshold);
            BW.Write(SpeedPenaltyFeet);
        }
    }
}
