using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action deals the damage a hit with one of its user's attacks would, as a beast that tramples its foes. Runs at the Spell Cast moment.
    public sealed class SpellWeaponDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Weapon Damage";

        private string _Attack = "Best";
        private string _DamageType = "";
        private string _When = "Hit";
        private bool _Basic = true;
        private int _DiceDivisor = 1;

        public SpellWeaponDamageEffect()
            : base(Name, false)
        {
        }

        public SpellWeaponDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Attack = BR.ReadString();
            _DamageType = BR.ReadString();
            _When = BR.ReadString();
            _Basic = BR.ReadBoolean();
            _DiceDivisor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Attack);
            BW.Write(_DamageType);
            BW.Write(_When);
            BW.Write(_Basic);
            BW.Write(_DiceDivisor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            foreach (DamagePacket HitDamage in SpellWeaponDamage.GetDamage(SpellUser, SpellWeaponDamage.GetAttack(SpellUser, _Attack)))
            {
                HitDamage.Count /= _DiceDivisor;
                HitDamage.Flat /= _DiceDivisor;
                HitDamage.When = _When;
                HitDamage.Basic = _Basic;
                if (_DamageType.Length > 0)
                {
                    HitDamage.Type = _DamageType;
                }

                SpellCastContext.ListDamage.Add(HitDamage);
            }

            return "Weapon damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellWeaponDamageEffect NewEffect = new SpellWeaponDamageEffect(Params);
            NewEffect._Attack = _Attack;
            NewEffect._DamageType = _DamageType;
            NewEffect._When = _When;
            NewEffect._Basic = _Basic;
            NewEffect._DiceDivisor = _DiceDivisor;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWeaponDamageEffect CopyEffect = (SpellWeaponDamageEffect)Copy;
            _Attack = CopyEffect._Attack;
            _DamageType = CopyEffect._DamageType;
            _When = CopyEffect._When;
            _Basic = CopyEffect._Basic;
            _DiceDivisor = CopyEffect._DiceDivisor;
        }

        #region Properties

        [Category("Damage")]
        [Description("First for the attack its user holds first, Second for the other one, Best for the one that deals the most. Or the names of an attack of its body, separated by |, as Hoof.")]
        [DefaultValue("Best")]
        public string Attack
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

        [Category("Damage")]
        [Description("The type of all the damage. Empty for the types of the attack.")]
        [DefaultValue("")]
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

        [Category("Damage")]
        [Description("When the damage is dealt, as for any damage of a spell.")]
        [DefaultValue("Hit")]
        public string When
        {
            get
            {
                return _When;
            }

            set
            {
                _When = value;
            }
        }

        [Category("Damage")]
        [Description("The save against it is a basic one.")]
        [DefaultValue(true)]
        public bool Basic
        {
            get
            {
                return _Basic;
            }

            set
            {
                _Basic = value;
            }
        }

        [Category("Damage")]
        [Description("2 for half the damage, dice and bonus.")]
        [DefaultValue(1)]
        public int DiceDivisor
        {
            get
            {
                return _DiceDivisor;
            }

            set
            {
                _DiceDivisor = value;
            }
        }

        #endregion
    }
}
