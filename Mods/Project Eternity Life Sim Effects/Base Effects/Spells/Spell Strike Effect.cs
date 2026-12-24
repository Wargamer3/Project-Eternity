using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Its user makes a Strike as part of the cast, or of the Sustain it runs at, with a weapon it holds or an attack of its body that fits. Several of these effects make
    // several Strikes, in their order. Its degree is to the spell what that of a spell attack is, and what the spell does to an area comes after. The Strike Made By Spell
    // requirement tells these Strikes from the others. Runs at the Spell Cast and the Spell Sustain moments.
    public sealed class SpellStrikeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike";

        private SpellStrikeRules.Attacks _Attack = SpellStrikeRules.Attacks.Melee;
        private string _GivenAttackName = "";
        private bool _NeedsHeldWeapon = false;
        private SpellStrikeRules.Grips _Grip = SpellStrikeRules.Grips.Any;
        private string _WeaponGroup = "";
        private string _BaseWeaponPath = "";
        private bool _RequiresTraining = false;
        private string _WeaponNeeded = "";
        private int _ReachFeet = 0;
        private float _RangeIncrementMultiplier = 1f;
        private bool _HurlsWeapon = false;
        private bool _UsesSpellAttack = false;
        private SpellStrikeRules.Targets _Target = SpellStrikeRules.Targets.CastTarget;
        private bool _TargetMustBeInArea = false;

        public SpellStrikeEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Attack = (SpellStrikeRules.Attacks)BR.ReadByte();
            _GivenAttackName = BR.ReadString();
            _NeedsHeldWeapon = BR.ReadBoolean();
            _Grip = (SpellStrikeRules.Grips)BR.ReadByte();
            _WeaponGroup = BR.ReadString();
            _BaseWeaponPath = BR.ReadString();
            _RequiresTraining = BR.ReadBoolean();
            _WeaponNeeded = BR.ReadString();
            _ReachFeet = BR.ReadInt32();
            _RangeIncrementMultiplier = BR.ReadSingle();
            _HurlsWeapon = BR.ReadBoolean();
            _UsesSpellAttack = BR.ReadBoolean();
            _Target = (SpellStrikeRules.Targets)BR.ReadByte();
            _TargetMustBeInArea = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Attack);
            BW.Write(_GivenAttackName);
            BW.Write(_NeedsHeldWeapon);
            BW.Write((byte)_Grip);
            BW.Write(_WeaponGroup);
            BW.Write(_BaseWeaponPath);
            BW.Write(_RequiresTraining);
            BW.Write(_WeaponNeeded);
            BW.Write(_ReachFeet);
            BW.Write(_RangeIncrementMultiplier);
            BW.Write(_HurlsWeapon);
            BW.Write(_UsesSpellAttack);
            BW.Write((byte)_Target);
            BW.Write(_TargetMustBeInArea);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellStrikeRules StrikeRules = new SpellStrikeRules();
            StrikeRules.Attack = _Attack;
            StrikeRules.GivenAttackName = _GivenAttackName;
            StrikeRules.NeedsHeldWeapon = _NeedsHeldWeapon;
            StrikeRules.Grip = _Grip;
            StrikeRules.WeaponGroup = _WeaponGroup;
            StrikeRules.BaseWeaponPath = _BaseWeaponPath;
            StrikeRules.RequiresTraining = _RequiresTraining;
            StrikeRules.WeaponNeeded = _WeaponNeeded;
            StrikeRules.ReachFeet = _ReachFeet;
            StrikeRules.RangeIncrementMultiplier = _RangeIncrementMultiplier;
            StrikeRules.HurlsWeapon = _HurlsWeapon;
            StrikeRules.UsesSpellAttack = _UsesSpellAttack;
            StrikeRules.Target = _Target;
            StrikeRules.TargetMustBeInArea = _TargetMustBeInArea;
            if (_Target == SpellStrikeRules.Targets.AnotherFlanker)
            {
                ListFlankers(StrikeRules.ListFlanker);
            }

            Params.SpellCastContext.ListStrike.Add(StrikeRules);
            return "Strike";
        }

        private void ListFlankers(List<PlayerCharacter> ListFlanker)
        {
            PlayerCharacter SpellUser = Params.BattleContext.Self;
            if (SpellUser.Combat.CombatEncounter == null)
            {
                return;
            }

            Skirmish Fight = SpellUser.Combat.CombatEncounter.Fight;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Fight.Relations.IsHostile(SpellUser, Combatant) && Fight.IsFlanked(SpellUser, Combatant))
                {
                    ListFlanker.Add(Combatant);
                }
            }
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeEffect NewEffect = new SpellStrikeEffect(Params);
            NewEffect._Attack = _Attack;
            NewEffect._GivenAttackName = _GivenAttackName;
            NewEffect._NeedsHeldWeapon = _NeedsHeldWeapon;
            NewEffect._Grip = _Grip;
            NewEffect._WeaponGroup = _WeaponGroup;
            NewEffect._BaseWeaponPath = _BaseWeaponPath;
            NewEffect._RequiresTraining = _RequiresTraining;
            NewEffect._WeaponNeeded = _WeaponNeeded;
            NewEffect._ReachFeet = _ReachFeet;
            NewEffect._RangeIncrementMultiplier = _RangeIncrementMultiplier;
            NewEffect._HurlsWeapon = _HurlsWeapon;
            NewEffect._UsesSpellAttack = _UsesSpellAttack;
            NewEffect._Target = _Target;
            NewEffect._TargetMustBeInArea = _TargetMustBeInArea;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeEffect CopyEffect = (SpellStrikeEffect)Copy;
            _Attack = CopyEffect._Attack;
            _GivenAttackName = CopyEffect._GivenAttackName;
            _NeedsHeldWeapon = CopyEffect._NeedsHeldWeapon;
            _Grip = CopyEffect._Grip;
            _WeaponGroup = CopyEffect._WeaponGroup;
            _BaseWeaponPath = CopyEffect._BaseWeaponPath;
            _RequiresTraining = CopyEffect._RequiresTraining;
            _WeaponNeeded = CopyEffect._WeaponNeeded;
            _ReachFeet = CopyEffect._ReachFeet;
            _RangeIncrementMultiplier = CopyEffect._RangeIncrementMultiplier;
            _HurlsWeapon = CopyEffect._HurlsWeapon;
            _UsesSpellAttack = CopyEffect._UsesSpellAttack;
            _Target = CopyEffect._Target;
            _TargetMustBeInArea = CopyEffect._TargetMustBeInArea;
        }

        #region Properties

        [Category("Attack")]
        [Description("What the Strike is made with: a melee attack, a ranged or thrown weapon, an unarmed attack, or the attack the spell itself gives.")]
        [DefaultValue(SpellStrikeRules.Attacks.Melee)]
        public SpellStrikeRules.Attacks Attack
        {
            get
            {
                return _Attack;
            }
            set
            {
                _Attack = value;
            }
        }

        [Category("Attack")]
        [Description("Name of the attack the spell gives that makes the Strike, as its Spell Unarmed Attack effect names it. Read only for GivenBySpell.")]
        [DefaultValue("")]
        public string GivenAttackName
        {
            get
            {
                return _GivenAttackName;
            }
            set
            {
                _GivenAttackName = value;
            }
        }

        [Category("Weapon")]
        [Description("True when only a weapon its user holds can make the Strike, not an unarmed attack.")]
        [DefaultValue(false)]
        public bool NeedsHeldWeapon
        {
            get
            {
                return _NeedsHeldWeapon;
            }
            set
            {
                _NeedsHeldWeapon = value;
            }
        }

        [Category("Weapon")]
        [Description("How the weapon is held. OneHandWithoutShield: in one hand, with nothing or another melee weapon in the other.")]
        [DefaultValue(SpellStrikeRules.Grips.Any)]
        public SpellStrikeRules.Grips Grip
        {
            get
            {
                return _Grip;
            }
            set
            {
                _Grip = value;
            }
        }

        [Category("Weapon")]
        [Description("The only group the weapon can be from, such as Firearm. Empty for any.")]
        [DefaultValue("")]
        public string WeaponGroup
        {
            get
            {
                return _WeaponGroup;
            }
            set
            {
                _WeaponGroup = value;
            }
        }

        [Category("Weapon")]
        [Description("Path under Life Sim/Weapons of the only base weapon it can be, such as the staff. Empty for any.")]
        [DefaultValue("")]
        public string BaseWeaponPath
        {
            get
            {
                return _BaseWeaponPath;
            }
            set
            {
                _BaseWeaponPath = value;
            }
        }

        [Category("Weapon")]
        [Description("True when its user must be trained with the weapon.")]
        [DefaultValue(false)]
        public bool RequiresTraining
        {
            get
            {
                return _RequiresTraining;
            }
            set
            {
                _RequiresTraining = value;
            }
        }

        [Category("Weapon")]
        [Description("What the spell needs in hand, told when it can't be cast without it, such as: a loaded firearm.")]
        [DefaultValue("")]
        public string WeaponNeeded
        {
            get
            {
                return _WeaponNeeded;
            }
            set
            {
                _WeaponNeeded = value;
            }
        }

        [Category("Range")]
        [Description("How far the Strike reaches whatever its weapon, in feet. 0 for the reach or the range of the weapon.")]
        [DefaultValue(0)]
        public int ReachFeet
        {
            get
            {
                return _ReachFeet;
            }
            set
            {
                _ReachFeet = value;
            }
        }

        [Category("Range")]
        [Description("Multiplies the range increment of a ranged weapon, such as 2.")]
        [DefaultValue(1f)]
        public float RangeIncrementMultiplier
        {
            get
            {
                return _RangeIncrementMultiplier;
            }
            set
            {
                _RangeIncrementMultiplier = value;
            }
        }

        [Category("Range")]
        [Description("True when the spell hurls the weapon at the target and brings it back to the hand.")]
        [DefaultValue(false)]
        public bool HurlsWeapon
        {
            get
            {
                return _HurlsWeapon;
            }
            set
            {
                _HurlsWeapon = value;
            }
        }

        [Category("Roll")]
        [Description("True when the attack is a spell attack: rolled with the spell attack modifier, with the spellcasting attribute instead of Strength on its damage.")]
        [DefaultValue(false)]
        public bool UsesSpellAttack
        {
            get
            {
                return _UsesSpellAttack;
            }
            set
            {
                _UsesSpellAttack = value;
            }
        }

        [Category("Target")]
        [Description("The creature the spell is cast at, one its user chooses as it makes the Strike, or another one than those its earlier Strikes were made against.")]
        [DefaultValue(SpellStrikeRules.Targets.CastTarget)]
        public SpellStrikeRules.Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Target")]
        [Description("True when the creature must stand in the area of the spell, which fails without one there.")]
        [DefaultValue(false)]
        public bool TargetMustBeInArea
        {
            get
            {
                return _TargetMustBeInArea;
            }
            set
            {
                _TargetMustBeInArea = value;
            }
        }

        #endregion
    }
}
