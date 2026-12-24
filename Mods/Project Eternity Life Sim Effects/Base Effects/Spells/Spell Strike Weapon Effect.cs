using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the weapon of the last Strike the spell has its user make must be: one of the two it wields, one with a trait or from a group, one that takes that many actions to
    // reload, and how much farther it reaches. Runs at the Spell Cast moment, after the Strike.
    public sealed class SpellStrikeWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Weapon";

        private SpellStrikeRules.PairedWeapons _PairedWeapon = SpellStrikeRules.PairedWeapons.Any;
        private string _WeaponTraitPaths = "";
        private int _MinimumReload = 0;
        private int _MaximumReload = -1;
        private bool _NeedsEarlierReload = false;
        private string _WeaponGroups = "";
        private int _ReachBonusFeet = 0;

        public SpellStrikeWeaponEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeWeaponEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _PairedWeapon = (SpellStrikeRules.PairedWeapons)BR.ReadByte();
            _WeaponTraitPaths = BR.ReadString();
            _MinimumReload = BR.ReadInt32();
            _MaximumReload = BR.ReadInt32();
            _NeedsEarlierReload = BR.ReadBoolean();
            _WeaponGroups = BR.ReadString();
            _ReachBonusFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_PairedWeapon);
            BW.Write(_WeaponTraitPaths);
            BW.Write(_MinimumReload);
            BW.Write(_MaximumReload);
            BW.Write(_NeedsEarlierReload);
            BW.Write(_WeaponGroups);
            BW.Write(_ReachBonusFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<SpellStrikeRules> ListStrike = Params.SpellCastContext.ListStrike;
            if (ListStrike.Count == 0)
            {
                return "Has no Strike";
            }

            SpellStrikeRules LastStrikeRules = ListStrike[ListStrike.Count - 1];
            LastStrikeRules.PairedWeapon = _PairedWeapon;
            LastStrikeRules.MinimumReload = _MinimumReload;
            LastStrikeRules.NeedsEarlierReload = _NeedsEarlierReload;
            LastStrikeRules.ReachBonusFeet = _ReachBonusFeet;
            if (_MaximumReload >= 0)
            {
                LastStrikeRules.MaximumReload = _MaximumReload;
            }

            if (_WeaponTraitPaths.Length > 0)
            {
                LastStrikeRules.ListWeaponTraitPath.AddRange(_WeaponTraitPaths.Split('|'));
            }

            if (_WeaponGroups.Length > 0)
            {
                LastStrikeRules.ListWeaponGroup.AddRange(_WeaponGroups.Split('|'));
            }

            return "Limits the weapon of a Strike";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeWeaponEffect NewEffect = new SpellStrikeWeaponEffect(Params);
            NewEffect._PairedWeapon = _PairedWeapon;
            NewEffect._WeaponTraitPaths = _WeaponTraitPaths;
            NewEffect._MinimumReload = _MinimumReload;
            NewEffect._MaximumReload = _MaximumReload;
            NewEffect._NeedsEarlierReload = _NeedsEarlierReload;
            NewEffect._WeaponGroups = _WeaponGroups;
            NewEffect._ReachBonusFeet = _ReachBonusFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeWeaponEffect CopyEffect = (SpellStrikeWeaponEffect)Copy;
            _PairedWeapon = CopyEffect._PairedWeapon;
            _WeaponTraitPaths = CopyEffect._WeaponTraitPaths;
            _MinimumReload = CopyEffect._MinimumReload;
            _MaximumReload = CopyEffect._MaximumReload;
            _NeedsEarlierReload = CopyEffect._NeedsEarlierReload;
            _WeaponGroups = CopyEffect._WeaponGroups;
            _ReachBonusFeet = CopyEffect._ReachBonusFeet;
        }

        #region Properties

        [Category("Weapon")]
        [Description("Which of the two melee weapons held one in each hand makes the Strike.")]
        [DefaultValue(SpellStrikeRules.PairedWeapons.Any)]
        public SpellStrikeRules.PairedWeapons PairedWeapon
        {
            get
            {
                return _PairedWeapon;
            }
            set
            {
                _PairedWeapon = value;
            }
        }

        [Category("Weapon")]
        [Description("Paths under Life Sim/Traits, separated by |, of the traits the weapon has at least one of. Empty for any weapon.")]
        [DefaultValue("")]
        public string WeaponTraitPaths
        {
            get
            {
                return _WeaponTraitPaths;
            }
            set
            {
                _WeaponTraitPaths = value;
            }
        }

        [Category("Weapon")]
        [Description("Groups the weapon can be from, separated by |, as Spear|Polearm. With traits too, one of the traits or one of the groups is enough. Empty for any weapon.")]
        [DefaultValue("")]
        public string WeaponGroups
        {
            get
            {
                return _WeaponGroups;
            }
            set
            {
                _WeaponGroups = value;
            }
        }

        [Category("Reach")]
        [Description("How much farther than its weapon a melee Strike reaches, in feet, as a lunge.")]
        [DefaultValue(0)]
        public int ReachBonusFeet
        {
            get
            {
                return _ReachBonusFeet;
            }
            set
            {
                _ReachBonusFeet = value;
            }
        }

        [Category("Reload")]
        [Description("The fewest actions the weapon takes to reload.")]
        [DefaultValue(0)]
        public int MinimumReload
        {
            get
            {
                return _MinimumReload;
            }
            set
            {
                _MinimumReload = value;
            }
        }

        [Category("Reload")]
        [Description("The most actions the weapon takes to reload. A negative number for any.")]
        [DefaultValue(-1)]
        public int MaximumReload
        {
            get
            {
                return _MaximumReload;
            }
            set
            {
                _MaximumReload = value;
            }
        }

        [Category("Reload")]
        [Description("The weapon can only have been reloaded before the last turn of its holder ended.")]
        [DefaultValue(false)]
        public bool NeedsEarlierReload
        {
            get
            {
                return _NeedsEarlierReload;
            }
            set
            {
                _NeedsEarlierReload = value;
            }
        }

        #endregion
    }
}
