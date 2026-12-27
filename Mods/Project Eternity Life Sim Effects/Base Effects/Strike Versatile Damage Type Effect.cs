using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeVersatileDamageTypeEffect : LifeSimEffect
    {
        public enum DamageTypes { Slashing, Piercing, Bludgeoning, Fire, Vitality }

        public const string Name = "Life Sim Strike Versatile Damage Type";

        private DamageTypes _DamageType = DamageTypes.Slashing;

        public StrikeVersatileDamageTypeEffect()
            : base(Name, false)
        {
        }

        public StrikeVersatileDamageTypeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = (DamageTypes)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            string VersatileType = _DamageType.ToString();
            Roll.ListVersatileType.Add(VersatileType);
            if (Roll.RequestedType == VersatileType)
            {
                Roll.DamageType = VersatileType;
            }

            return "Versatile " + VersatileType;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeVersatileDamageTypeEffect NewEffect = new StrikeVersatileDamageTypeEffect(Params);

            NewEffect._DamageType = _DamageType;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeVersatileDamageTypeEffect CopyEffect = (StrikeVersatileDamageTypeEffect)Copy;

            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Strike")]
        [Description("Damage type the attacker can ask for instead of the weapon's own.")]
        [DefaultValue(DamageTypes.Slashing)]
        public DamageTypes DamageType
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

        #endregion
    }
}
