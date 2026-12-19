using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the character a Hardness of its own.
    public sealed class PassiveHardnessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Hardness";

        private int _Hardness;

        public PassiveHardnessEffect()
            : base(Name, false)
        {
        }

        public PassiveHardnessEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.RaiseHardness(_Hardness);

            return "Hardness " + _Hardness;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveHardnessEffect NewEffect = new PassiveHardnessEffect(Params);

            NewEffect._Hardness = _Hardness;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveHardnessEffect CopyEffect = (PassiveHardnessEffect)Copy;

            _Hardness = CopyEffect._Hardness;
        }

        #region Properties

        [Category("Defense")]
        [Description("Damage prevented by the target's own Hardness, without a Shield Block reaction.")]
        [DefaultValue(0)]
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
