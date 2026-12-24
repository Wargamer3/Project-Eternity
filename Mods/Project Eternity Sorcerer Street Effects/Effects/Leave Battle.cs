using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class LeaveBattleEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent }

        public static string Name = "Sorcerer Street Leave Battle";

        private const int HandLimit = 6;

        private Targets _Target = Targets.Opponent;
        private SorcererStreetBattleContext.BattleExitDestinations _Destination = SorcererStreetBattleContext.BattleExitDestinations.VacantLand;

        private string _LeftAnimation = string.Empty;
        private string _RightAnimation = string.Empty;

        public LeaveBattleEffect()
            : base(Name, false)
        {
        }

        public LeaveBattleEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _Destination = (SorcererStreetBattleContext.BattleExitDestinations)BR.ReadByte();
            _LeftAnimation = BR.ReadString();
            _RightAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_Destination);
            BW.Write(_LeftAnimation);
            BW.Write(_RightAnimation);
        }

        public override bool CanActivate()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            BattleCreatureInfo Attacker = Context.SelfCreature;
            BattleCreatureInfo Opponent = Context.OpponentCreature;

            if (_Destination == SorcererStreetBattleContext.BattleExitDestinations.OpposingHand && GetReceivingPlayer(Attacker, Opponent).ListCardInHand.Count >= HandLimit)
            {
                return false;
            }

            return Context.CanUseBattleEffects && !Attacker.DisplacedFromBattle && !Opponent.DisplacedFromBattle;
        }

        private Player GetReceivingPlayer(BattleCreatureInfo SelfCreature, BattleCreatureInfo Opponent)
        {
            if (_Target == Targets.Self)
            {
                return Opponent.Owner;
            }

            return SelfCreature.Owner;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo DisplacedCreature = LocalContext.OpponentCreature;
            if (_Target == Targets.Self)
            {
                DisplacedCreature = LocalContext.SelfCreature;
            }

            DisplacedCreature.DisplacedFromBattle = true;
            DisplacedCreature.ExitDestination = _Destination;
            DisplacedCreature.DamageReceived = 0;
            BattleDisplacementAnimationHelper.QueueCreatureDisplacementAnimation(Params.GlobalContext, DisplacedCreature, _LeftAnimation, _RightAnimation);
            if (_Destination == SorcererStreetBattleContext.BattleExitDestinations.Hand)
            {
                return "Forced Return";
            }

            if (_Destination == SorcererStreetBattleContext.BattleExitDestinations.OpposingHand)
            {
                return "Charm";
            }

            return "Forced Movement";
        }

        protected override BaseEffect DoCopy()
        {
            LeaveBattleEffect NewEffect = new LeaveBattleEffect(Params);

            NewEffect._Target = _Target;
            NewEffect._Destination = _Destination;
            NewEffect._LeftAnimation = _LeftAnimation;
            NewEffect._RightAnimation = _RightAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            LeaveBattleEffect SourceEffect = (LeaveBattleEffect)Copy;

            _Target = SourceEffect._Target;
            _Destination = SourceEffect._Destination;
            _LeftAnimation = SourceEffect._LeftAnimation;
            _RightAnimation = SourceEffect._RightAnimation;
        }

        #region Properties

        [Category("Effect")]
        [Description("Which creature leaves the battle.")]
        [DefaultValue(Targets.Opponent)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Effect")]
        [Description("Where the creature goes when it leaves the battle: a vacant land, its owner's hand, or the hand of the player it was fighting.")]
        [DefaultValue(SorcererStreetBattleContext.BattleExitDestinations.VacantLand)]
        public SorcererStreetBattleContext.BattleExitDestinations Destination
        {
            get
            {
                return _Destination;
            }
            set
            {
                _Destination = value;
            }
        }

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
