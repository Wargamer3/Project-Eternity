using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Gains gold each time the player rolls the dice.
    /// </summary>
    public sealed class GainGoldOnOwnRollEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Gain Gold On Own Roll";

        private int _Gold = 50;

        public GainGoldOnOwnRollEffect()
            : this(null)
        {
        }

        public GainGoldOnOwnRollEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Gold = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Gold);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player.PlayerAbilities Abilities = Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            Abilities.RewardedRollMinimum = 0;
            Abilities.RewardedRollMaximum = int.MaxValue;
            Abilities.RollReward = _Gold;
            Abilities.RewardsOwnRollsOnly = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            GainGoldOnOwnRollEffect NewEffect = new GainGoldOnOwnRollEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GainGoldOnOwnRollEffect Source = (GainGoldOnOwnRollEffect)Copy;
            _Gold = Source._Gold;
        }

        #region Properties

        [Category("Effects")]
        [Description("The gold gained with each roll.")]
        [DefaultValue(50)]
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
