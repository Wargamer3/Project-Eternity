using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shield the character holds stops more damage when it blocks with it. For Refresh Passive Bonuses.
    public sealed class PassiveShieldHardnessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Shield Hardness";

        private int _Hardness = 1;

        public PassiveShieldHardnessEffect()
            : base(Name, false)
        {
        }

        public PassiveShieldHardnessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Hardness = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Hardness);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ShieldHardnessBonus += _Hardness;
            return "Shield Hardness +" + _Hardness;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveShieldHardnessEffect NewEffect = new PassiveShieldHardnessEffect(Params);
            NewEffect._Hardness = _Hardness;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveShieldHardnessEffect CopyEffect = (PassiveShieldHardnessEffect)Copy;
            _Hardness = CopyEffect._Hardness;
        }

        #region Properties

        [Category("Shield")]
        [Description("What the Hardness of the shield it holds gains.")]
        [DefaultValue(1)]
        public int Hardness
        {
            get
            {
                return _Hardness;
            }

            set
            {
                _Hardness = value;
            }
        }

        #endregion
    }
}
