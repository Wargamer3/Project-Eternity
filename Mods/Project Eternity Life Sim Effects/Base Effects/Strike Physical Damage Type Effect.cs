using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The physical damage of the Strike is of another type instead, as a weapon that hits with force. Runs at the Before Strike Damage moment.
    public sealed class StrikePhysicalDamageTypeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Physical Damage Type";

        private string _DamageType = "Force";

        public StrikePhysicalDamageTypeEffect()
            : base(Name, false)
        {
        }

        public StrikePhysicalDamageTypeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (DamageTypeGroups.Covers(DamageTypeGroups.Physical, Roll.DamageType))
            {
                Roll.DamageType = _DamageType;
            }

            foreach (DamagePacket AddedDamage in Roll.Packets)
            {
                if (DamageTypeGroups.Covers(DamageTypeGroups.Physical, AddedDamage.Type))
                {
                    AddedDamage.Type = _DamageType;
                }
            }

            return _DamageType + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            StrikePhysicalDamageTypeEffect NewEffect = new StrikePhysicalDamageTypeEffect(Params);
            NewEffect._DamageType = _DamageType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikePhysicalDamageTypeEffect CopyEffect = (StrikePhysicalDamageTypeEffect)Copy;
            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Strike")]
        [Description("Type of damage the physical damage of the Strike becomes, such as Force.")]
        [DefaultValue("Force")]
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

        #endregion
    }
}
