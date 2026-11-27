using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class MoveOpponentEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Move Opponent";

        private string _LeftAnimation = string.Empty;
        private string _RightAnimation = string.Empty;

        public MoveOpponentEffect()
            : base(Name, false)
        {
        }

        public MoveOpponentEffect(SorcererStreetBattleParams Params)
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
            SorcererStreetBattleContext Context = Params.GlobalContext;
            BattleCreatureInfo Attacker = Context.SelfCreature;
            BattleCreatureInfo Opponent = Context.OpponentCreature;

            return Context.CanUseBattleEffects && !Attacker.DisplacedFromBattle && !Opponent.DisplacedFromBattle;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;
            Opponent.DisplacedFromBattle = true;
            Opponent.ExitDestination = SorcererStreetBattleContext.BattleExitDestinations.VacantLand;
            Opponent.DamageReceived = 0;
            BattleDisplacementAnimationHelper.QueueCreatureDisplacementAnimation(Params.GlobalContext, Opponent, _LeftAnimation, _RightAnimation);
            return "Move opponent out of battle";
        }

        protected override BaseEffect DoCopy()
        {
            MoveOpponentEffect NewEffect = new MoveOpponentEffect(Params);

            NewEffect._LeftAnimation = _LeftAnimation;
            NewEffect._RightAnimation = _RightAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            MoveOpponentEffect SourceEffect = (MoveOpponentEffect)Copy;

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
