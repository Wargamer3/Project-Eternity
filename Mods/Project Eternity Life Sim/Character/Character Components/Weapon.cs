using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Weapon
    {
        public enum HandTypes { OneHand, TwoHands }
        public enum WeaponTypes { Melee, Range }
        public enum WeaponCategories { Martial, Ammunition }
        public enum WeaponGroups { Sword, Firearm }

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
        public int DamageAmount;
        public byte Reload;
        bool TraitsReady;

        public CharacterCapability[] ArrayCapability;
        public string[] ArrayCapabilityPath;

        public Weapon()
        {
            Name = string.Empty;
            Description = string.Empty;

            ListTraitsRelativePath = new List<string>();
        }

        public Weapon(string WeaponPath, ContentManager Content)
        {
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
        
            float ParsedRange;
            if (float.TryParse(Range, out ParsedRange) && ParsedRange > 0f)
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
        
        
            if (FS.Position < FS.Length)
            {
                Visual = WeaponVisual.FromJson(BR.ReadString());
            }
        }

        public void EnsureTraits()
        {
            if (TraitsReady)
            {
                return;
            }

            if (ListTraits != null && ListTraits.Count > 0)
            {
                TraitsReady = true;
                return;
            }

            if (ListTraitsRelativePath == null || ListTraitsRelativePath.Count == 0)
            {
                TraitsReady = true;
                return;
            }

            List<Trait> ListLoaded = new List<Trait>(ListTraitsRelativePath.Count);
            for (int T = 0; T < ListTraitsRelativePath.Count; T++)
            {
                ListLoaded.Add(new Trait(ListTraitsRelativePath[T]));
            }

            ListTraits = ListLoaded;
            TraitsReady = true;
        }

        public void Init(LifeSimCharacterParams Params)
        {
        }
    }
}
