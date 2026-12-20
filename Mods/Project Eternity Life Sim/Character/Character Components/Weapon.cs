using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Weapon
    {
        public enum HandTypes { OneHand, TwoHands }
        public enum WeaponTypes { Melee, Range }
        public enum WeaponCategories { Martial, Ammunition, Simple, Advanced, Unarmed }
        public enum WeaponGroups { Sword, Firearm, Brawling, Bow, Club, Axe, Bomb, Crossbow, Dart, Flail, Hammer, Knife, Pick, Polearm, Shield, Sling, Spear }

        public readonly string RelativePath = string.Empty;
        public string Name;
        public string Description;
        public WeaponVisual Visual;

        public List<Trait> ListTraits;
        public List<string> ListTraitsRelativePath;

        public string Damage;
        public string DamageType = "Slashing";
        public string Bulk;

        public HandTypes HandType;
        public WeaponTypes WeaponType;
        public WeaponCategories WeaponCategory;
        public WeaponGroups WeaponGroup;
        public string GroupName;

        public string Range;
        public float NearRange = 2f;
        public float FarRange = 2f;
        public float ThrownRangeFeet;
        public float MaximumStrikeRangeFeet;
        public bool IgnoresCover;
        public bool IgnoresConcealment;
        public int DamageAmount;
        public byte Reload;
        // What the weapon, or the projectile it fires, is made of, as Steel for a sword or an arrow or Wood for a club, which joins the materials of its Strikes.
        // Empty for an attack of the body, as a fist or jaws.
        public string Material;
        // A bestiary strike carries its printed attack modifier, which replaces ability, level and proficiency.
        public bool HasPrintedAttackBonus;
        public int PrintedAttackBonus;
        bool TraitsReady;

        public CharacterCapability[] ArrayCapability;
        public string[] ArrayCapabilityPath;

        public Weapon()
        {
            Name = string.Empty;
            Description = string.Empty;
            Material = string.Empty;

            ListTraitsRelativePath = new List<string>();
        }

        public Weapon(string WeaponPath, ContentManager Content)
        {
            RelativePath = WeaponPath;
            using FileStream FS = new FileStream("Content/Life Sim/Weapons/" + WeaponPath + ".pew", FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
        
            Name = BR.ReadString();
            Description = BR.ReadString();
        
            byte ListTraitsCount = BR.ReadByte();
            ListTraits = new List<Trait>(ListTraitsCount);
            ListTraitsRelativePath = new List<string>(ListTraitsCount);
            for (int T = 0; T < ListTraitsCount; ++T)
            {
                ListTraitsRelativePath.Add(BR.ReadString());
            }
        
        
            Damage = BR.ReadString();
            Bulk = BR.ReadString();
        
            HandType = (HandTypes)BR.ReadByte();
            WeaponType = (WeaponTypes)BR.ReadByte();
            WeaponCategory = (WeaponCategories)BR.ReadByte();
            WeaponGroup = (WeaponGroups)BR.ReadByte();
        
            Range = BR.ReadString();
            Reload = BR.ReadByte();
            Material = BR.ReadString();
        
            float ParsedRange;
            if (float.TryParse(Range, NumberStyles.Float, CultureInfo.InvariantCulture, out ParsedRange) && ParsedRange > 0f)
            {
                NearRange = ParsedRange;
                FarRange = ParsedRange;
            }
        
        
            byte CapabilityCount = BR.ReadByte();
            ArrayCapability = new CharacterCapability[CapabilityCount];
            ArrayCapabilityPath = new string[CapabilityCount];
        
            for (int S = 0; S < CapabilityCount; ++S)
            {
                string CapabilityName = BR.ReadString();
                ArrayCapabilityPath[S] = CapabilityName;
                ArrayCapability[S] = new CharacterCapability(CapabilityName, Content);
            }
        
        
            Visual = WeaponVisual.Read(BR);
        }

        public void EnsureTraits()
        {
            if (TraitsReady)
            {
                return;
            }

            if ((ListTraits == null || ListTraits.Count == 0) && ListTraitsRelativePath != null && ListTraitsRelativePath.Count > 0)
            {
                ListTraits = new List<Trait>(ListTraitsRelativePath.Count);
                foreach (string ActivePath in ListTraitsRelativePath)
                {
                    ListTraits.Add(new Trait(ActivePath));
                }
            }

            if (ListTraits != null)
            {
                LifeSimWeaponPropertiesContext PropertiesContext = LifeSimCharacterParams.GlobalParams.WeaponPropertiesContext;
                foreach (Trait ActiveTrait in ListTraits)
                {
                    foreach (BaseAutomaticSkill ActiveSkill in ActiveTrait.ListActiveSkill)
                    {
                        // Written before each skill: an effect can read the traits of another weapon.
                        PropertiesContext.Weapon = this;
                        ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.ApplyWeaponPropertiesRequirementName);
                    }
                }
            }
            TraitsReady = true;
        }

        public bool HasTraitAsset(string RelativePath)
        {
            if (ListTraitsRelativePath == null || string.IsNullOrWhiteSpace(RelativePath))
            {
                return false;
            }

            foreach (string ActivePath in ListTraitsRelativePath)
            {
                if (string.Equals(ActivePath.Replace('\\', '/'), RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public void Init(LifeSimCharacterParams Params)
        {
        }
    }
}
