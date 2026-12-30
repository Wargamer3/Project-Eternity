using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One strike of a bestiary entry as the stat block prints it: the full attack bonus and the full damage, ability included.
    public sealed class BestiaryStrike
    {
        private string _Name;
        private int _AttackBonus;
        private string _Damage;
        private string _DamageType;
        private bool _Ranged;
        private int _RangeFeet;
        private byte _Reload;
        private string _WeaponModel;
        private string _Material;
        private string _TechniqueName;
        private readonly List<string> ListTraitPath;

        public BestiaryStrike()
        {
            _Name = "Strike";
            _AttackBonus = 0;
            _Damage = "1d4";
            _DamageType = "Bludgeoning";
            _Ranged = false;
            _RangeFeet = 5;
            _Reload = 0;
            _WeaponModel = string.Empty;
            _Material = string.Empty;
            _TechniqueName = string.Empty;
            ListTraitPath = new List<string>();
        }

        public BestiaryStrike(BinaryReader BR)
            : this()
        {
            _Name = BR.ReadString();
            _AttackBonus = BR.ReadInt32();
            _Damage = BR.ReadString();
            _DamageType = BR.ReadString();
            _Ranged = BR.ReadBoolean();
            _RangeFeet = BR.ReadInt32();
            _Reload = BR.ReadByte();
            int TraitCount = BR.ReadInt32();
            for (int T = 0; T < TraitCount; T++)
            {
                ListTraitPath.Add(BR.ReadString());
            }
            _WeaponModel = BR.ReadString();
            _Material = BR.ReadString();
            _TechniqueName = BR.ReadString();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_AttackBonus);
            BW.Write(_Damage);
            BW.Write(_DamageType);
            BW.Write(_Ranged);
            BW.Write(_RangeFeet);
            BW.Write(_Reload);
            BW.Write(ListTraitPath.Count);
            foreach (string TraitPath in ListTraitPath)
            {
                BW.Write(TraitPath);
            }
            BW.Write(_WeaponModel);
            BW.Write(_Material);
            BW.Write(_TechniqueName);
        }

        // The strike as a weapon of the creature, with the printed attack bonus and no ability added to the damage.
        public Weapon CreateWeapon()
        {
            Weapon PrintedWeapon = new Weapon();
            PrintedWeapon.Name = _Name;
            PrintedWeapon.Damage = _Damage;
            PrintedWeapon.DamageType = _DamageType;
            PrintedWeapon.GroupName = _Name;
            PrintedWeapon.HandType = Weapon.HandTypes.OneHand;
            PrintedWeapon.WeaponCategory = Weapon.WeaponCategories.Simple;
            PrintedWeapon.WeaponType = Weapon.WeaponTypes.Melee;
            if (_Ranged)
            {
                PrintedWeapon.WeaponType = Weapon.WeaponTypes.Range;
            }
            PrintedWeapon.FarRange = _RangeFeet * PracticeMath.FeetToMeters;
            PrintedWeapon.NearRange = PrintedWeapon.FarRange;
            PrintedWeapon.Reload = _Reload;
            PrintedWeapon.Material = _Material;
            PrintedWeapon.TechniqueName = _TechniqueName;
            PrintedWeapon.HasPrintedAttackBonus = true;
            PrintedWeapon.PrintedAttackBonus = _AttackBonus;
            PrintedWeapon.ListTraits = new List<Trait>();
            PrintedWeapon.ListTraitsRelativePath.AddRange(ListTraitPath);
            if (_WeaponModel.Length > 0)
            {
                PrintedWeapon.Visual = WeaponVisual.LoadModelGrip(Path.Combine("Content", "Life Sim", "Assets", "Models", "Weapons", _WeaponModel));
            }
            else if (_Ranged && ShotWeaponCatalog.HasWeapon(_Name))
            {
                // One made of fire or of ice has no material, and is still held.
                PrintedWeapon.Visual = ShotWeaponCatalog.GetWeapon(_Name).GetShownVisual().Copy();
            }
            else if (_Material.Length > 0)
            {
                PrintedWeapon.Visual = WeaponGroupLook.CreateNamedVisual(_Name);
            }
            return PrintedWeapon;
        }

        public override string ToString()
        {
            string Sign = "+";
            if (_AttackBonus < 0)
            {
                Sign = string.Empty;
            }
            return _Name + " " + Sign + _AttackBonus + ", " + _Damage + " " + _DamageType;
        }

        #region Properties

        [CategoryAttribute("Strike"),
        DescriptionAttribute("The strike's name, such as Dagger, Shortbow or Jaws."),
        DefaultValueAttribute("Strike")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [CategoryAttribute("Strike"),
        DescriptionAttribute("The printed attack modifier, with level, proficiency and ability already in it."),
        DefaultValueAttribute(0)]
        public int AttackBonus
        {
            get
            {
                return _AttackBonus;
            }
            set
            {
                _AttackBonus = value;
            }
        }

        [CategoryAttribute("Strike"),
        DescriptionAttribute("The printed damage dice with the flat bonus, such as 1d4+2. No ability is added to it."),
        DefaultValueAttribute("1d4")]
        public string Damage
        {
            get
            {
                return _Damage;
            }
            set
            {
                _Damage = value;
            }
        }

        [CategoryAttribute("Strike"),
        DescriptionAttribute("The damage type, such as Piercing, Slashing or Bludgeoning."),
        DefaultValueAttribute("Bludgeoning")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        [CategoryAttribute("Range"),
        DescriptionAttribute("True for a ranged strike such as a bow, false for a melee strike."),
        DefaultValueAttribute(false)]
        public bool Ranged
        {
            get
            {
                return _Ranged;
            }
            set
            {
                _Ranged = value;
            }
        }

        [CategoryAttribute("Range"),
        DescriptionAttribute("The reach of a melee strike, or the range increment of a ranged strike, in feet."),
        DefaultValueAttribute(5)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }
            set
            {
                _RangeFeet = value;
            }
        }

        [CategoryAttribute("Range"),
        DescriptionAttribute("The actions needed to reload after each ranged strike; 0 for bows."),
        DefaultValueAttribute((byte)0)]
        public byte Reload
        {
            get
            {
                return _Reload;
            }
            set
            {
                _Reload = value;
            }
        }

        [CategoryAttribute("Strike"),
        DescriptionAttribute("The model held for the strike, a GLB with its grip under Life Sim/Assets/Models/Weapons, such as Shortbow.glb. Empty holds nothing."),
        DefaultValueAttribute("")]
        public string WeaponModel
        {
            get
            {
                return _WeaponModel;
            }
            set
            {
                _WeaponModel = value;
            }
        }

        [CategoryAttribute("Strike"),
        DescriptionAttribute("What the strike's weapon, or the projectile it fires, is made of, such as Steel for a longsword or an arrow and Wood for a club. Empty for an attack of the body, such as jaws or a claw."),
        DefaultValueAttribute("")]
        public string Material
        {
            get
            {
                return _Material;
            }
            set
            {
                _Material = value;
            }
        }

        [CategoryAttribute("Strike"),
        DisplayNameAttribute("Technique"),
        DescriptionAttribute("How the body strikes with it: a file of Weapon Techniques, such as Jaws, Claws or Slam. Leave it empty for a weapon: it is used as the one the strike is named after, such as Longsword."),
        DefaultValueAttribute(""),
        TypeConverterAttribute(typeof(WeaponTechniqueNameConverter))]
        public string TechniqueName
        {
            get
            {
                return _TechniqueName;
            }
            set
            {
                _TechniqueName = value;
            }
        }

        [CategoryAttribute("Strike"),
        DescriptionAttribute("The strike's traits as paths under Content/Life Sim/Traits, separated by commas, such as Agile, Finesse."),
        DefaultValueAttribute("")]
        public string Traits
        {
            get
            {
                return string.Join(", ", ListTraitPath);
            }
            set
            {
                ListTraitPath.Clear();
                foreach (string TraitPath in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    ListTraitPath.Add(TraitPath);
                }
            }
        }

        #endregion
    }
}
