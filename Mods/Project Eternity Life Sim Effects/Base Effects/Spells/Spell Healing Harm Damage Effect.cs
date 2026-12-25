using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures that the healing of the spell harms take more damage with it, on the same save, as undead set alight.
    public sealed class SpellHealingHarmDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Healing Harm Damage";

        private string _DamageType = "Fire";
        private int _Flat = 0;
        private int _FlatPerRank = 1;
        private bool _IsPersistent = true;

        public SpellHealingHarmDamageEffect()
            : base(Name, false)
        {
        }

        public SpellHealingHarmDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _Flat = BR.ReadInt32();
            _FlatPerRank = BR.ReadInt32();
            _IsPersistent = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_Flat);
            BW.Write(_FlatPerRank);
            BW.Write(_IsPersistent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            DamagePacket AddedDamage = new DamagePacket();
            AddedDamage.Type = _DamageType;
            AddedDamage.Flat = _Flat + _FlatPerRank * Params.SpellCastContext.CastRank;
            AddedDamage.IsMagical = true;
            if (_IsPersistent)
            {
                AddedDamage.When = "Persistent";
                AddedDamage.PersistentWhen = "Success|Failure";
            }
            else
            {
                AddedDamage.Basic = true;
            }

            Params.SpellCastContext.HealingHarm.ListAddedDamage.Add(AddedDamage);
            return "Harms more";
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealingHarmDamageEffect NewEffect = new SpellHealingHarmDamageEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._Flat = _Flat;
            NewEffect._FlatPerRank = _FlatPerRank;
            NewEffect._IsPersistent = _IsPersistent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHealingHarmDamageEffect CopyEffect = (SpellHealingHarmDamageEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _Flat = CopyEffect._Flat;
            _FlatPerRank = CopyEffect._FlatPerRank;
            _IsPersistent = CopyEffect._IsPersistent;
        }

        #region Properties

        [Category("Healing")]
        [Description("Type of the added damage.")]
        [DefaultValue("Fire")]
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

        [Category("Healing")]
        [Description("Added damage.")]
        [DefaultValue(0)]
        public int Flat
        {
            get
            {
                return _Flat;
            }

            set
            {
                _Flat = value;
            }
        }

        [Category("Healing")]
        [Description("Added damage for each rank of the spell.")]
        [DefaultValue(1)]
        public int FlatPerRank
        {
            get
            {
                return _FlatPerRank;
            }

            set
            {
                _FlatPerRank = value;
            }
        }

        [Category("Healing")]
        [Description("The added damage is persistent. A creature takes it when the spell damages it.")]
        [DefaultValue(true)]
        public bool IsPersistent
        {
            get
            {
                return _IsPersistent;
            }

            set
            {
                _IsPersistent = value;
            }
        }

        #endregion
    }
}
