using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class PlayBattleAnimationEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent }

        public static string Name = "Sorcerer Street Play Battle Animation";

        private Targets _Target;
        private string _AnimationPath;
        private int _CardArtworkChangeFrame = -1;

        public PlayBattleAnimationEffect()
            : this(null)
        {
        }

        public PlayBattleAnimationEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _AnimationPath = "Sorcerer Street/Default";
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _AnimationPath = BR.ReadString();
            _CardArtworkChangeFrame = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write(_AnimationPath);
            BW.Write(_CardArtworkChangeFrame);
        }

        public override bool CanActivate()
        {
            return Params.GlobalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo AnimatedCreature = LocalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                AnimatedCreature = LocalContext.OpponentCreature;
            }

            Params.GlobalContext.AbilityPlayback.QueueAnimation(new CreatureAbilityAnimation(AnimatedCreature, _AnimationPath, _CardArtworkChangeFrame));

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            PlayBattleAnimationEffect NewEffect = new PlayBattleAnimationEffect(Params);
            NewEffect._Target = _Target;
            NewEffect._AnimationPath = _AnimationPath;
            NewEffect._CardArtworkChangeFrame = _CardArtworkChangeFrame;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PlayBattleAnimationEffect CopiedEffect = (PlayBattleAnimationEffect)Copy;
            _Target = CopiedEffect._Target;
            _AnimationPath = CopiedEffect._AnimationPath;
            _CardArtworkChangeFrame = CopiedEffect._CardArtworkChangeFrame;
        }

        #region Properties

        [Category("Animation"),
        Description("The animation played on the selected combatant."),
        DefaultValue("Sorcerer Street/Default")]
        public string AnimationPath
        {
            get
            {
                return _AnimationPath;
            }
            set
            {
                _AnimationPath = value;
            }
        }

        [Category("Animation"),
        Description("The combatant on whom the animation plays."),
        DefaultValue(Targets.Self)]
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

        [Category("Animation"),
        Description("The frame that shows the creature's current card artwork. Use -1 to leave the standing card unchanged."),
        DefaultValue(-1)]
        public int CardArtworkChangeFrame
        {
            get
            {
                return _CardArtworkChangeFrame;
            }
            set
            {
                _CardArtworkChangeFrame = value;
            }
        }

        #endregion
    }
}
