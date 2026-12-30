using System.IO;
using System.ComponentModel;
using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives each creature the spell affects an unarmed attack while it lasts, as claws or jaws, which it can Strike with besides its own. Runs at the Spell Cast moment.
    public sealed class SpellUnarmedAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Unarmed Attack";

        private string _AttackName = "Claws";
        private string _DamageDice = "1d6";
        private string _DamageType = "Slashing";
        private Weapon.WeaponGroups _WeaponGroup = Weapon.WeaponGroups.Brawling;
        private string _TechniqueName = WeaponTechnique.BareHandsName;
        private string _TraitPaths = "";
        private int _ReachFeet = 5;
        private bool _ReplacesFist = false;
        private bool _NeedsFreeHand = false;
        private bool _OffersGrab = false;
        private bool _UsesBestProficiency = false;

        public SpellUnarmedAttackEffect()
            : base(Name, false)
        {
        }

        public SpellUnarmedAttackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackName = BR.ReadString();
            _DamageDice = BR.ReadString();
            _DamageType = BR.ReadString();
            _WeaponGroup = (Weapon.WeaponGroups)BR.ReadByte();
            _TraitPaths = BR.ReadString();
            _ReachFeet = BR.ReadInt32();
            _ReplacesFist = BR.ReadBoolean();
            _NeedsFreeHand = BR.ReadBoolean();
            _OffersGrab = BR.ReadBoolean();
            _UsesBestProficiency = BR.ReadBoolean();
            _TechniqueName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttackName);
            BW.Write(_DamageDice);
            BW.Write(_DamageType);
            BW.Write((byte)_WeaponGroup);
            BW.Write(_TraitPaths);
            BW.Write(_ReachFeet);
            BW.Write(_ReplacesFist);
            BW.Write(_NeedsFreeHand);
            BW.Write(_OffersGrab);
            BW.Write(_UsesBestProficiency);
            BW.Write(_TechniqueName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            string AttackDice = _DamageDice;
            if (AttackDice.Length == 0)
            {
                AttackDice = GetOwnDice(Params.BattleContext.Opponent);
            }

            List<string> ListTraitPath = new List<string>(_TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            SpellUnarmedAttack Attack = new SpellUnarmedAttack(_AttackName, AttackDice, _DamageType, _WeaponGroup, ListTraitPath, _ReachFeet);
            Attack.TechniqueName = _TechniqueName;
            Attack.ReplacesFist = _ReplacesFist;
            Attack.NeedsFreeHand = _NeedsFreeHand;
            Attack.OffersGrab = _OffersGrab;
            Attack.UsesBestProficiency = _UsesBestProficiency;
            Params.SpellCastContext.LastingSpell.ListUnarmedAttack.Add(new GivenUnarmedAttack(Attack));
            return _AttackName;
        }

        // The dice of a fist for a creature without an unarmed attack, or before the spell user chose a target.
        private static string GetOwnDice(PlayerCharacter Target)
        {
            if (Target == null || Target.Combat.UnarmedAttack == null)
            {
                return "1d4";
            }

            return Target.Combat.UnarmedAttack.Damage;
        }

        protected override BaseEffect DoCopy()
        {
            SpellUnarmedAttackEffect NewEffect = new SpellUnarmedAttackEffect(Params);
            NewEffect._AttackName = _AttackName;
            NewEffect._DamageDice = _DamageDice;
            NewEffect._DamageType = _DamageType;
            NewEffect._WeaponGroup = _WeaponGroup;
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._ReachFeet = _ReachFeet;
            NewEffect._ReplacesFist = _ReplacesFist;
            NewEffect._NeedsFreeHand = _NeedsFreeHand;
            NewEffect._OffersGrab = _OffersGrab;
            NewEffect._UsesBestProficiency = _UsesBestProficiency;
            NewEffect._TechniqueName = _TechniqueName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUnarmedAttackEffect CopyEffect = (SpellUnarmedAttackEffect)Copy;
            _AttackName = CopyEffect._AttackName;
            _DamageDice = CopyEffect._DamageDice;
            _DamageType = CopyEffect._DamageType;
            _WeaponGroup = CopyEffect._WeaponGroup;
            _TraitPaths = CopyEffect._TraitPaths;
            _ReachFeet = CopyEffect._ReachFeet;
            _ReplacesFist = CopyEffect._ReplacesFist;
            _NeedsFreeHand = CopyEffect._NeedsFreeHand;
            _OffersGrab = CopyEffect._OffersGrab;
            _UsesBestProficiency = CopyEffect._UsesBestProficiency;
            _TechniqueName = CopyEffect._TechniqueName;
        }

        #region Properties

        [Category("Attack")]
        [Description("Name of the attack, such as Claws.")]
        [DefaultValue("Claws")]
        public string AttackName
        {
            get
            {
                return _AttackName;
            }
            set
            {
                _AttackName = value;
            }
        }

        [Category("Attack")]
        [Description("Damage dice of the attack, such as 1d6. Empty for the dice of the target's own unarmed attack.")]
        [DefaultValue("1d6")]
        public string DamageDice
        {
            get
            {
                return _DamageDice;
            }
            set
            {
                _DamageDice = value;
            }
        }

        [Category("Attack")]
        [Description("Damage type of the attack.")]
        [DefaultValue("Slashing")]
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

        [Category("Attack")]
        [Description("Weapon group of the attack, such as Brawling or Flail.")]
        [DefaultValue(Weapon.WeaponGroups.Brawling)]
        public Weapon.WeaponGroups WeaponGroup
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

        [Category("Attack")]
        [Description("Paths of the traits of the attack under Life Sim/Traits, separated by |, such as the agile trait's.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Attack")]
        [Description("Reach of the attack, in feet.")]
        [DefaultValue(5)]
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

        [Category("Use")]
        [Description("True when the attack takes the place of the creature's fist, as one turned to wood.")]
        [DefaultValue(false)]
        public bool ReplacesFist
        {
            get
            {
                return _ReplacesFist;
            }
            set
            {
                _ReplacesFist = value;
            }
        }

        [Category("Use")]
        [Description("True when the creature needs a free hand to Strike with it.")]
        [DefaultValue(false)]
        public bool NeedsFreeHand
        {
            get
            {
                return _NeedsFreeHand;
            }
            set
            {
                _NeedsFreeHand = value;
            }
        }

        [Category("Use")]
        [Description("True when, after a hit with it, the creature can spend an action to Grapple the creature it struck, without a multiple attack penalty.")]
        [DefaultValue(false)]
        public bool OffersGrab
        {
            get
            {
                return _OffersGrab;
            }
            set
            {
                _OffersGrab = value;
            }
        }

        [Category("Use")]
        [Description("True when the creature Strikes with it with the best of its proficiencies in weapons and unarmed attacks.")]
        [DefaultValue(false)]
        public bool UsesBestProficiency
        {
            get
            {
                return _UsesBestProficiency;
            }
            set
            {
                _UsesBestProficiency = value;
            }
        }

        [Category("Use")]
        [DisplayName("Technique")]
        [Description("How the body strikes with it: a file of Weapon Techniques, such as Jaws, Claws or Slam. Brawling is a blow of the fist.")]
        [DefaultValue(WeaponTechnique.BareHandsName)]
        [TypeConverter(typeof(WeaponTechniqueNameConverter))]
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

        #endregion
    }
}
