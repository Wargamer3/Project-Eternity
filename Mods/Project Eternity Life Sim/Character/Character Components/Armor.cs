using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Armor
    {
        public readonly string RelativePath = string.Empty;
        public string Name;
        public string Description;
        public string Bulk = "";
        public int ItemBonus;
        public int DexCap = -1;
        // The penalty to Strength and Dexterity skill checks, as a positive number.
        public int CheckPenalty;
        // Speed lost while wearing the armor, in feet, before the Strength requirement is checked.
        public int SpeedPenaltyFeet;
        // The Strength modifier that removes the check penalty and lowers the Speed penalty by 5 feet.
        public int StrengthRequirement;
        // The proficiency the armor uses: Unarmored, Light Armor, Medium Armor or Heavy Armor.
        public string Category = "";
        public string Group = "";

        public List<string> ListSpecialEffect;

        public Armor()
        {
            Name = string.Empty;
            Description = string.Empty;

            ListSpecialEffect = new List<string>();
        }

        public Armor(string ArmorPath, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : this(File.OpenRead(ContentPaths.GetReadPath("Content/Life Sim/Armors/" + ArmorPath + ".pea")))
        {
            RelativePath = ArmorPath;
        }

        public Armor(Stream Data)
            : this()
        {
            using BinaryReader BR = new BinaryReader(Data, Encoding.UTF8);
            Name = BR.ReadString();
            Description = BR.ReadString();
            Bulk = BR.ReadString();
            ItemBonus = BR.ReadInt32();
            DexCap = BR.ReadInt32();
            CheckPenalty = BR.ReadInt32();
            SpeedPenaltyFeet = BR.ReadInt32();
            StrengthRequirement = BR.ReadInt32();
            Category = BR.ReadString();
            Group = BR.ReadString();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(Description);
            BW.Write(Bulk);
            BW.Write(ItemBonus);
            BW.Write(DexCap);
            BW.Write(CheckPenalty);
            BW.Write(SpeedPenaltyFeet);
            BW.Write(StrengthRequirement);
            BW.Write(Category);
            BW.Write(Group);
        }

        public int GetSpeedPenaltyFeet(int Strength)
        {
            if (SpeedPenaltyFeet > 0 && Strength >= StrengthRequirement)
            {
                return SpeedPenaltyFeet - 5;
            }

            return SpeedPenaltyFeet;
        }
    }
}
