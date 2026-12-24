using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last Strike added to the spell is made with an object its user picks up and throws, as a boulder: a simple weapon that is there for this Strike alone. Runs at the
    // Spell Cast moment, after that Strike is added.
    public sealed class SpellStrikeThrownObjectEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Thrown Object";

        private string _ObjectName = "Boulder";
        private string _DamageDice = "1d10";
        private string _DamageType = "Bludgeoning";
        private int _RangeFeet = 20;
        private string _TraitPaths = "";

        public SpellStrikeThrownObjectEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeThrownObjectEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ObjectName = BR.ReadString();
            _DamageDice = BR.ReadString();
            _DamageType = BR.ReadString();
            _RangeFeet = BR.ReadInt32();
            _TraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ObjectName);
            BW.Write(_DamageDice);
            BW.Write(_DamageType);
            BW.Write(_RangeFeet);
            BW.Write(_TraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<SpellStrikeRules> ListStrike = Params.SpellCastContext.ListStrike;
            if (ListStrike.Count > 0)
            {
                ListStrike[ListStrike.Count - 1].ThrownObject = CreateObject();
            }

            return _ObjectName;
        }

        private Weapon CreateObject()
        {
            Weapon ThrownObject = new Weapon();
            ThrownObject.Name = _ObjectName;
            ThrownObject.Damage = _DamageDice;
            ThrownObject.DamageType = _DamageType;
            ThrownObject.WeaponGroup = Weapon.WeaponGroups.Club;
            ThrownObject.HandType = Weapon.HandTypes.OneHand;
            ThrownObject.WeaponCategory = Weapon.WeaponCategories.Simple;
            ThrownObject.WeaponType = Weapon.WeaponTypes.Range;
            ThrownObject.FarRange = _RangeFeet * PracticeMath.FeetToMeters;
            ThrownObject.NearRange = ThrownObject.FarRange;
            ThrownObject.ListTraits = new List<Trait>();
            ThrownObject.ListTraitsRelativePath.AddRange(_TraitPaths.Split('|'));
            return ThrownObject;
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeThrownObjectEffect NewEffect = new SpellStrikeThrownObjectEffect(Params);
            NewEffect._ObjectName = _ObjectName;
            NewEffect._DamageDice = _DamageDice;
            NewEffect._DamageType = _DamageType;
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeThrownObjectEffect CopyEffect = (SpellStrikeThrownObjectEffect)Copy;
            _ObjectName = CopyEffect._ObjectName;
            _DamageDice = CopyEffect._DamageDice;
            _DamageType = CopyEffect._DamageType;
            _RangeFeet = CopyEffect._RangeFeet;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Object")]
        [Description("What the object is called.")]
        [DefaultValue("Boulder")]
        public string ObjectName
        {
            get
            {
                return _ObjectName;
            }
            set
            {
                _ObjectName = value;
            }
        }

        [Category("Object")]
        [Description("The damage dice of the object.")]
        [DefaultValue("1d10")]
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

        [Category("Object")]
        [Description("The type of the damage of the object.")]
        [DefaultValue("Bludgeoning")]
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

        [Category("Object")]
        [Description("The range increment of the object, in feet.")]
        [DefaultValue(20)]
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

        [Category("Object")]
        [Description("The weapon traits of the object, separated by |, relative to Life Sim/Traits.")]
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

        #endregion
    }
}
