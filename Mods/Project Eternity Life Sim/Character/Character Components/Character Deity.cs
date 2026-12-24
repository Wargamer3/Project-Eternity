using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class CharacterDeity
    {
        public readonly string RelativePath;

        public string Name;
        public string Description;

        public string DeityCategoryRelativePath;
        public DeityCategory DeityCategory;
        public string DeityEdicts;
        public string DeityAnathema;
        public string AreaOfCocern;
        public string ReligiousSymbol;
        public string SacredAnimal;
        public string SacredColors;
        public string ParentPantheon;
        public List<string> ListPantheonMember;

        public DevoteeBenefits DevoteeBenefits;
        public DivineIntercession DivineIntercession;

        public CharacterDeity()
        {
            RelativePath = string.Empty;

            Name = string.Empty;
            Description = string.Empty;

            DeityCategoryRelativePath = string.Empty;
            DeityEdicts = string.Empty;
            DeityAnathema = string.Empty;
            AreaOfCocern = string.Empty;
            ReligiousSymbol = string.Empty;
            SacredAnimal = string.Empty;
            SacredColors = string.Empty;

            ParentPantheon = string.Empty;
            ListPantheonMember = new List<string>(0);

            DevoteeBenefits = new DevoteeBenefits();

            DivineIntercession = new DivineIntercession();
        }

        public CharacterDeity(string DeityPath, ContentManager Content)
        {
            RelativePath = DeityPath;

            FileStream FS = new FileStream("Content/Life Sim/Deities/" + DeityPath + ".ped", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            Name = BR.ReadString();
            Description = BR.ReadString();

            DeityCategoryRelativePath = BR.ReadString();
            DeityEdicts = BR.ReadString();
            DeityAnathema = BR.ReadString();
            AreaOfCocern = BR.ReadString();
            ReligiousSymbol = BR.ReadString();
            SacredAnimal = BR.ReadString();
            SacredColors = BR.ReadString();

            bool IsDeity = BR.ReadBoolean();
            if (IsDeity)
            {
                ParentPantheon = BR.ReadString();
            }
            else
            {
                byte PanthenonMembersCount = BR.ReadByte();
                ListPantheonMember = new List<string>(PanthenonMembersCount);
                for (int M = 0; M < PanthenonMembersCount; ++M)
                {
                    ListPantheonMember.Add(BR.ReadString());
                }
            }

            DevoteeBenefits = new DevoteeBenefits(BR);

            DivineIntercession = new DivineIntercession(BR);

            BR.Close();
            FS.Close();
        }

        public void Init(LifeSimCharacterParams Params)
        {
        }
    }

    public class DevoteeBenefits
    {
        public string DivineAttributeRelativePath;
        public CharacterBackground DivineAttribute;

        public string DivineSkillRelativePath;
        public CharacterSkill DivineSkill;

        // The weapons its devotees favor: the path of each one relative to Life Sim/Weapons, or for an attack of the body its name, as Jaws.
        public List<string> ListFavoriteWeapon;

        public List<Domain> ListDomain;
        public List<string> ListDomainRelativePath;

        public List<Domain> ListAlternateDomain;
        public List<string> ListAlternateDomainRelativePath;

        public List<DevoteeSpell> ListSpell;

        // The rules a devotee gets, such as the sanctification and divine font choices, read with the class unlockables.
        public List<Unlockable> ListUnlockable;

        public DevoteeBenefits()
        {
            DivineAttributeRelativePath = string.Empty;
            DivineSkillRelativePath = string.Empty;

            ListFavoriteWeapon = new List<string>(0);

            ListDomain = new List<Domain>(0);
            ListDomainRelativePath = new List<string>(0);

            ListAlternateDomain = new List<Domain>(0);
            ListAlternateDomainRelativePath = new List<string>(0);

            ListSpell = new List<DevoteeSpell>(0);

            ListUnlockable = new List<Unlockable>(0);
        }

        public DevoteeBenefits(BinaryReader BR)
        {
            DivineAttributeRelativePath = BR.ReadString();
            DivineSkillRelativePath = BR.ReadString();

            byte ListFavoriteWeaponCount = BR.ReadByte();
            ListFavoriteWeapon = new List<string>(ListFavoriteWeaponCount);
            for (int W = 0; W < ListFavoriteWeaponCount; ++W)
            {
                ListFavoriteWeapon.Add(BR.ReadString());
            }

            byte ListDomainCount = BR.ReadByte();
            ListDomain = new List<Domain>(ListDomainCount);
            ListDomainRelativePath = new List<string>(ListDomainCount);
            for (int M = 0; M < ListDomainCount; ++M)
            {
                ListDomainRelativePath.Add(BR.ReadString());
            }

            byte ListAlternateDomainCount = BR.ReadByte();
            ListAlternateDomain = new List<Domain>(ListAlternateDomainCount);
            ListAlternateDomainRelativePath = new List<string>(ListAlternateDomainCount);
            for (int M = 0; M < ListAlternateDomainCount; ++M)
            {
                ListAlternateDomainRelativePath.Add(BR.ReadString());
            }

            byte ListSpellCount = BR.ReadByte();
            ListSpell = new List<DevoteeSpell>(ListSpellCount);
            for (int S = 0; S < ListSpellCount; ++S)
            {
                ListSpell.Add(new DevoteeSpell(BR));
            }

            byte ListUnlockableCount = BR.ReadByte();
            ListUnlockable = new List<Unlockable>(ListUnlockableCount);
            for (int U = 0; U < ListUnlockableCount; ++U)
            {
                ListUnlockable.Add(new Unlockable(BR));
            }
        }

        // A magic weapon counts as the ordinary one it is made from, and a weapon with a shifting rune as the shape it has now.
        public bool IsFavoriteWeapon(Weapon HeldWeapon)
        {
            foreach (string FavoriteWeapon in ListFavoriteWeapon)
            {
                if (string.Equals(FavoriteWeapon, HeldWeapon.GetBaseWeaponPath(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                // Jaws are those of any creature, whatever made them grow.
                bool IsBodyAttackName = !FavoriteWeapon.Contains('/');
                if (IsBodyAttackName && HeldWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed && HeldWeapon.Name.Contains(FavoriteWeapon, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }

    // A spell the deity adds to the spell list of its clerics.
    public class DevoteeSpell
    {
        // The path of the spell relative to Life Sim/Spells.
        public readonly string RelativePath;
        public readonly byte Rank;

        public DevoteeSpell(BinaryReader BR)
        {
            RelativePath = BR.ReadString();
            Rank = BR.ReadByte();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(RelativePath);
            BW.Write(Rank);
        }

        public override string ToString()
        {
            return RelativePath + " (rank " + Rank + ")";
        }
    }

    public class DivineIntercession
    {
        public string Description;
        public string MinorBoon;
        public string ModerateBoon;
        public string MajorBoon;

        public string MinorCurse;
        public string ModerateCurse;
        public string MajorCurse;

        public DivineIntercession()
        {
            Description = string.Empty;

            MinorBoon = string.Empty;
            ModerateBoon = string.Empty;
            MajorBoon = string.Empty;

            MinorCurse = string.Empty;
            ModerateCurse = string.Empty;
            MajorCurse = string.Empty;
        }

        public DivineIntercession(BinaryReader BR)
        {
            Description = BR.ReadString();

            MinorBoon = BR.ReadString();
            ModerateBoon = BR.ReadString();
            MajorBoon = BR.ReadString();

            MinorCurse = BR.ReadString();
            ModerateCurse = BR.ReadString();
            MajorCurse = BR.ReadString();
        }
    }
}
