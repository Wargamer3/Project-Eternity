using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A jump of the character that ends beside a wall doesn't make it fall: it holds there until its next jump, for which the wall gives it the momentum.
    public sealed class PassiveWallHoldEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Wall Hold";

        private int _HoldsPerTurn = 1;

        public PassiveWallHoldEffect()
            : base(Name, false)
        {
        }

        public PassiveWallHoldEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HoldsPerTurn = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HoldsPerTurn);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.WallHolds.Allow(_HoldsPerTurn);
            return "Jumps off walls";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveWallHoldEffect NewEffect = new PassiveWallHoldEffect(Params);
            NewEffect._HoldsPerTurn = _HoldsPerTurn;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveWallHoldEffect CopyEffect = (PassiveWallHoldEffect)Copy;
            _HoldsPerTurn = CopyEffect._HoldsPerTurn;
        }

        #region Properties

        [Category("Jump")]
        [Description("How many times each turn it can do so. 0 for any number.")]
        [DefaultValue(1)]
        public int HoldsPerTurn
        {
            get
            {
                return _HoldsPerTurn;
            }

            set
            {
                _HoldsPerTurn = value;
            }
        }

        #endregion
    }
}
