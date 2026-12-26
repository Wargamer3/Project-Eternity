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
        private const int CoveringDexterity = 3;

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
        // The paths of its traits under Life Sim/Traits, as Noisy or Flexible.
        public List<string> ListTraitsRelativePath;

        public List<string> ListSpecialEffect;

        public Armor()
        {
            Name = string.Empty;
            Description = string.Empty;

            ListSpecialEffect = new List<string>();
            ListTraitsRelativePath = new List<string>();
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
            int TraitCount = BR.ReadByte();
            for (int T = 0; T < TraitCount; T++)
            {
                ListTraitsRelativePath.Add(BR.ReadString());
            }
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
            BW.Write(Convert.ToByte(ListTraitsRelativePath.Count));
            foreach (string TraitPath in ListTraitsRelativePath)
            {
                BW.Write(TraitPath);
            }
        }

        public int GetSpeedPenaltyFeet(int Strength)
        {
            int PenaltyFeet = SpeedPenaltyFeet;
            if (SpeedPenaltyFeet > 0 && Strength >= StrengthRequirement)
            {
                PenaltyFeet -= 5;
            }

            // An armor so bulky that it slows anyone, however strong.
            if (HasTrait("Hindering"))
            {
                PenaltyFeet += 5;
            }

            return PenaltyFeet;
        }

        public bool HasTrait(string TraitName)
        {
            return SaveEffect.HasTraitName(ListTraitsRelativePath, TraitName);
        }

        // The penalty to a Strength or Dexterity skill check that isn't an attack. A strong enough wearer has none.
        public int GetCheckPenalty(int Strength)
        {
            if (Strength >= StrengthRequirement)
            {
                return 0;
            }

            return CheckPenalty;
        }

        // The penalty to Stealth. A noisy armor is heard however strong its wearer is.
        // QuietReduction: how much lower a wearer that knows how to quiet the armor makes it. A noisy one then only makes the noise of another armor.
        public int GetStealthPenalty(int Strength, int QuietReduction)
        {
            if (!HasTrait("Noisy"))
            {
                return Math.Max(0, GetCheckPenalty(Strength) - QuietReduction);
            }

            if (QuietReduction > 0)
            {
                return GetCheckPenalty(Strength);
            }

            return CheckPenalty;
        }

        // The penalty to Acrobatics and Athletics, which a flexible armor doesn't have, nor one made for the water while its wearer is in it.
        public int GetAgilityPenalty(int Strength, bool IsInWater)
        {
            if (HasTrait("Flexible") || (IsInWater && HasTrait("Aquadynamic")))
            {
                return 0;
            }

            return GetCheckPenalty(Strength);
        }

        // What the armor adds to a Reflex save to avoid damage, as it covers its wearer so well that it needs no quickness: it counts as that much Dexterity.
        public int GetCoveringBonus(int Dexterity)
        {
            if (!HasTrait("Bulwark"))
            {
                return 0;
            }

            return Math.Max(0, CoveringDexterity - Dexterity);
        }

        // The penalty to initiative of an armor whose moving parts take time.
        public int GetInitiativePenalty(int Strength)
        {
            if (!HasTrait("Ponderous"))
            {
                return 0;
            }

            return Math.Max(1, GetCheckPenalty(Strength));
        }
    }
}
