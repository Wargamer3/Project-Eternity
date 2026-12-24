using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A flying target of the Strike stops flying and falls. Runs once the Strike hit.
    public sealed class StrikeGroundsTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Grounds Target";

        private bool _LandsGently = false;

        public StrikeGroundsTargetEffect()
            : base(Name, false)
        {
        }

        public StrikeGroundsTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LandsGently = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LandsGently);
        }

        public override bool CanActivate()
        {
            return OverworldEncounter.IsHoldingFlight(Params.BattleContext.Opponent);
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Target = Params.BattleContext.Opponent;
            Target.Combat.Flight.Ground(Target, _LandsGently);
            return "Grounded";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeGroundsTargetEffect NewEffect = new StrikeGroundsTargetEffect(Params);
            NewEffect._LandsGently = _LandsGently;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeGroundsTargetEffect CopyEffect = (StrikeGroundsTargetEffect)Copy;
            _LandsGently = CopyEffect._LandsGently;
        }

        #region Properties

        [Category("Fall")]
        [Description("The fall deals no damage.")]
        [DefaultValue(false)]
        public bool LandsGently
        {
            get
            {
                return _LandsGently;
            }
            set
            {
                _LandsGently = value;
            }
        }

        #endregion
    }
}
