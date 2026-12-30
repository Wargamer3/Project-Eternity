using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a kind of weapon, or a part of the body, is used: the gestures of its Strikes in reach, those of its shots or its throws, and the blows it chains in an action fight. Each group of weapons has one that bears its
    // name. A weapon that is used another way names its own.
    public sealed class WeaponTechnique
    {
        // The hands that use it: those the weapon is held in, or always the same ones, whatever the weapon says.
        public enum Hands { AsHeld, Empty, One, Both }

        public const string ContentFolder = "Content/Life Sim/Weapon Techniques/";
        public const string FileExtension = ".pewt";
        // The fists, and what is worn on them.
        public const string BareHandsName = "Brawling";
        // Anything that is thrown and has no gesture for it.
        public const string ThrownWeaponName = "Thrown Weapon";

        private static readonly Dictionary<string, WeaponTechnique> DicTechniqueByName = new Dictionary<string, WeaponTechnique>(StringComparer.OrdinalIgnoreCase);

        public readonly string Name;
        private readonly TechniqueBlow _Blow;
        private readonly TechniqueShot _Shot;
        private readonly TechniqueChain _Chain;
        private string _Description;
        private Hands _HandsUsed;

        public WeaponTechnique(string Name)
        {
            this.Name = Name;
            _Blow = new TechniqueBlow();
            _Shot = new TechniqueShot();
            _Chain = new TechniqueChain();
            _Description = string.Empty;
        }

        public WeaponTechnique(string Name, BinaryReader BR)
        {
            this.Name = Name;
            _Description = BR.ReadString();
            _HandsUsed = (Hands)BR.ReadByte();
            _Blow = new TechniqueBlow(BR);
            _Shot = new TechniqueShot(BR);
            _Chain = new TechniqueChain(BR);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Description);
            BW.Write((byte)_HandsUsed);
            _Blow.Write(BW);
            _Shot.Write(BW);
            _Chain.Write(BW);
        }

        public static WeaponTechnique Load(string Name)
        {
            using FileStream FS = new FileStream(ContentFolder + Name + FileExtension, FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            return new WeaponTechnique(Name, BR);
        }

        // Reads every technique while the game loads, for none to be read in the middle of a fight.
        public static void LoadAll()
        {
            foreach (string TechniqueName in WeaponTechniqueNameConverter.GetNames())
            {
                Get(TechniqueName);
            }
        }

        public static WeaponTechnique Get(string Name)
        {
            WeaponTechnique NamedTechnique;
            if (!DicTechniqueByName.TryGetValue(Name, out NamedTechnique))
            {
                NamedTechnique = Load(Name);
                DicTechniqueByName.Add(Name, NamedTechnique);
            }

            return NamedTechnique;
        }

        // The hands of its gestures, Unarmed, One Handed or Two Handed, for a weapon held this way.
        public string GetHandsName(Weapon.HandTypes HandType)
        {
            switch (_HandsUsed)
            {
                case Hands.Empty:
                    return "Unarmed";

                case Hands.One:
                    return "One Handed";

                case Hands.Both:
                    return "Two Handed";
            }

            if (HandType == Weapon.HandTypes.TwoHands)
            {
                return "Two Handed";
            }

            return "One Handed";
        }

        // The hands of its shots. What is thrown goes from one hand, open under a weapon that isn't seen.
        public string GetShotHandsName(Weapon ShotWeapon)
        {
            if (!_Shot.ThrowsWeapon)
            {
                return GetHandsName(WeaponTechniqueChoice.GetShotHandType(ShotWeapon));
            }

            if (ShotWeapon.GetShownVisual() == null)
            {
                return "Unarmed";
            }

            return "One Handed";
        }

        // The blows of an action fight, in order. A technique without a chain strikes with its usual blow again and again.
        public List<ChainedBlow> GetChainedBlows(TechniqueChain.Grips Grip, string DamageType)
        {
            List<ChainedBlow> ListBlow = _Chain.GetBlows(Grip, DamageType);
            if (ListBlow.Count > 0)
            {
                return ListBlow;
            }

            return new List<ChainedBlow> { new ChainedBlow(_Blow.GetUsual(DamageType)) };
        }

        #region Properties

        [Category("Technique"),
        Description("What is used this way. The game doesn't show it."),
        DefaultValue("")]
        public string Description
        {
            get
            {
                return _Description;
            }
            set
            {
                _Description = value;
            }
        }

        [Category("Technique"),
        DisplayName("Hands"),
        Description("The hands that make the gestures. AsHeld follows the weapon, which one hand or both can hold."),
        DefaultValue(Hands.AsHeld)]
        public Hands HandsUsed
        {
            get
            {
                return _HandsUsed;
            }
            set
            {
                _HandsUsed = value;
            }
        }

        [Category("What the body does"),
        Description("What the body does to strike what is in reach.")]
        public TechniqueBlow Blow
        {
            get
            {
                return _Blow;
            }
        }

        [Category("What the body does"),
        Description("What the body does to shoot or throw.")]
        public TechniqueShot Shot
        {
            get
            {
                return _Shot;
            }
        }

        [Category("What the body does"),
        Description("The blows the body chains in an action fight, in a dungeon.")]
        public TechniqueChain Chain
        {
            get
            {
                return _Chain;
            }
        }

        #endregion
    }
}
