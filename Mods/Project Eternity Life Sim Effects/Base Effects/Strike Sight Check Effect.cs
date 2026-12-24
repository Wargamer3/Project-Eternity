using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The flat check to target a creature the attacker doesn't see well is easier for the Strike, as for one that also follows a scent. The lowest difficulty is kept. Runs at
    // the Before Strike Roll moment.
    public sealed class StrikeSightCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Sight Check";

        private int _ConcealedDifficulty = 5;
        private int _HiddenDifficulty = 11;

        public StrikeSightCheckEffect()
            : base(Name, false)
        {
        }

        public StrikeSightCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConcealedDifficulty = BR.ReadInt32();
            _HiddenDifficulty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConcealedDifficulty);
            BW.Write(_HiddenDifficulty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Roll.LowerSightDifficulties(_ConcealedDifficulty, _HiddenDifficulty);
            return "Easier flat check";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeSightCheckEffect NewEffect = new StrikeSightCheckEffect(Params);
            NewEffect._ConcealedDifficulty = _ConcealedDifficulty;
            NewEffect._HiddenDifficulty = _HiddenDifficulty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeSightCheckEffect CopyEffect = (StrikeSightCheckEffect)Copy;
            _ConcealedDifficulty = CopyEffect._ConcealedDifficulty;
            _HiddenDifficulty = CopyEffect._HiddenDifficulty;
        }

        #region Properties

        [Category("Flat Check")]
        [Description("The difficulty against a concealed target, 5 for no change. 0 needs no check.")]
        [DefaultValue(5)]
        public int ConcealedDifficulty
        {
            get
            {
                return _ConcealedDifficulty;
            }
            set
            {
                _ConcealedDifficulty = value;
            }
        }

        [Category("Flat Check")]
        [Description("The difficulty against a hidden target, 11 for no change. 0 needs no check.")]
        [DefaultValue(11)]
        public int HiddenDifficulty
        {
            get
            {
                return _HiddenDifficulty;
            }
            set
            {
                _HiddenDifficulty = value;
            }
        }

        #endregion
    }
}
