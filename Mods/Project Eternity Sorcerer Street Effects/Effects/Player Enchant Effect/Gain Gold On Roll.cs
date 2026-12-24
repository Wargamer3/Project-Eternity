using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Gains gold each time any player rolls a value in the range.
    public sealed class GainGoldOnRollEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Gain Gold On Roll";

        private int _MinimumRoll;
        private int _MaximumRoll;
        private int _Gold;

        public GainGoldOnRollEffect()
            : base(Name, false)
        {
        }

        public GainGoldOnRollEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public GainGoldOnRollEffect(SorcererStreetBattleParams Params, int MinimumRoll, int MaximumRoll, int Gold)
            : base(Name, false, Params)
        {
            _MinimumRoll = MinimumRoll;
            _MaximumRoll = MaximumRoll;
            _Gold = Gold;
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumRoll = BR.ReadInt32();
            _MaximumRoll = BR.ReadInt32();
            _Gold = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumRoll);
            BW.Write(_MaximumRoll);
            BW.Write(_Gold);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player.PlayerAbilities Abilities = Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            Abilities.RewardedRollMinimum = _MinimumRoll;
            Abilities.RewardedRollMaximum = _MaximumRoll;
            Abilities.RollReward = _Gold;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new GainGoldOnRollEffect(Params, _MinimumRoll, _MaximumRoll, _Gold);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GainGoldOnRollEffect SourceEffect = (GainGoldOnRollEffect)Copy;
            _MinimumRoll = SourceEffect._MinimumRoll;
            _MaximumRoll = SourceEffect._MaximumRoll;
            _Gold = SourceEffect._Gold;
        }

        #region Properties

        [Category("Effects")]
        [Description("The lowest roll that gives gold.")]
        [DefaultValue(0)]
        public int MinimumRoll
        {
            get
            {
                return _MinimumRoll;
            }
            set
            {
                _MinimumRoll = value;
            }
        }

        [Category("Effects")]
        [Description("The highest roll that gives gold.")]
        [DefaultValue(0)]
        public int MaximumRoll
        {
            get
            {
                return _MaximumRoll;
            }
            set
            {
                _MaximumRoll = value;
            }
        }

        [Category("Effects")]
        [Description("The gold gained for each of these rolls.")]
        [DefaultValue(0)]
        public int Gold
        {
            get
            {
                return _Gold;
            }
            set
            {
                _Gold = value;
            }
        }

        #endregion
    }
}
