using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReturnBattleOpponentToHandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Return Battle Opponent To Hand";

        private string _LeftAnimation = string.Empty;
        private string _RightAnimation = string.Empty;

        public ReturnBattleOpponentToHandEffect()
            : base(Name, false)
        {
        }

        public ReturnBattleOpponentToHandEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LeftAnimation = BR.ReadString();
            _RightAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LeftAnimation);
            BW.Write(_RightAnimation);
        }

        public override bool CanActivate()
        {
            SorcererStreetBattleContext Battle = Params.GlobalContext;
            if (!Battle.CanUseBattleEffects)
            {
                return false;
            }

            BattleCreatureInfo Attacker = Battle.SelfCreature;
            BattleCreatureInfo Opponent = Battle.OpponentCreature;
            return Attacker.FinalHP > 0 && Opponent.FinalHP > 0 && !Attacker.DisplacedFromBattle && !Opponent.DisplacedFromBattle;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;
            Opponent.DisplacedFromBattle = true;
            Opponent.ExitDestination = SorcererStreetBattleContext.BattleExitDestinations.Hand;
            BattleDisplacementAnimationHelper.QueueCreatureDisplacementAnimation(Params.GlobalContext, Opponent, _LeftAnimation, _RightAnimation);
            return "Return battle opponent to hand";
        }

        protected override BaseEffect DoCopy()
        {
            ReturnBattleOpponentToHandEffect NewEffect = new ReturnBattleOpponentToHandEffect(Params);

            NewEffect._LeftAnimation = _LeftAnimation;
            NewEffect._RightAnimation = _RightAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReturnBattleOpponentToHandEffect SourceEffect = (ReturnBattleOpponentToHandEffect)Copy;

            _LeftAnimation = SourceEffect._LeftAnimation;
            _RightAnimation = SourceEffect._RightAnimation;
        }

        #region Properties

        [Category("Animation")]
        [Description("The animation played when the displaced creature is on the left. Leave empty to play none.")]
        [DefaultValue("")]
        public string LeftAnimation
        {
            get
            {
                return _LeftAnimation;
            }
            set
            {
                _LeftAnimation = value;
            }
        }

        [Category("Animation")]
        [Description("The animation played when the displaced creature is on the right. Leave empty to play none.")]
        [DefaultValue("")]
        public string RightAnimation
        {
            get
            {
                return _RightAnimation;
            }
            set
            {
                _RightAnimation = value;
            }
        }

        #endregion
    }
}
