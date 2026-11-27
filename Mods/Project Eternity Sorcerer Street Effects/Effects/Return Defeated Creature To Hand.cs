using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReturnDefeatedCreatureToHandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Return Defeated Creature To Hand";

        private string _BattleAnimation = string.Empty;
        private string _LeftAnimation = string.Empty;
        private string _RightAnimation = string.Empty;

        public ReturnDefeatedCreatureToHandEffect()
            : base(Name, false)
        {
        }

        public ReturnDefeatedCreatureToHandEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BattleAnimation = BR.ReadString();
            _LeftAnimation = BR.ReadString();
            _RightAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BattleAnimation);
            BW.Write(_LeftAnimation);
            BW.Write(_RightAnimation);
        }

        public override bool CanActivate()
        {
            return Params.GlobalContext.SelfCreature.FinalHP <= 0;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo DefeatedCreature = LocalContext.SelfCreature;
            SorcererStreetBattleContext Context = Params.GlobalContext;
            if (!CanReturnDefeatedCreature(Context, DefeatedCreature))
            {
                return null;
            }

            // A defeated creature only gets one chance to go back to its owner's hand in a battle.
            DefeatedCreature.DefeatReturnAttempted = true;

            Player Owner = DefeatedCreature.Owner;
            if (Owner.ListCardInHand.Count >= 6)
            {
                QueueReturnAnimation(Context, DefeatedCreature);
                Context.AbilityPlayback.QueueBattleMessage(DefeatedCreature, "Hand full");
                return null;
            }

            CreatureCard Returned = (CreatureCard)DefeatedCreature.Creature.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            Returned.Enchant = null;
            Returned.ClearAbilities();
            Owner.ListCardInHand.Add(Returned);
            DefeatedCreature.DefeatReturnSucceeded = true;
            QueueReturnAnimation(Context, DefeatedCreature);
            BattleDisplacementAnimationHelper.QueueCreatureDisplacementAnimation(Context, DefeatedCreature, _LeftAnimation, _RightAnimation);
            return "Return Defeated Creature To Hand";
        }

        private bool CanReturnDefeatedCreature(SorcererStreetBattleContext Context, BattleCreatureInfo DefeatedCreature)
        {
            if (!Context.CanUseEndBattleEffects || DefeatedCreature.FinalHP > 0 || DefeatedCreature.DefeatReturnAttempted || SorcererStreetBattleContext.IsBattleParalyzed(DefeatedCreature))
            {
                return false;
            }

            // The creature only goes back from one of its own abilities, played once every reward has been given.
            if (Context.ActiveSkillActivation == null || Context.ActiveSkillSource == null)
            {
                return false;
            }

            if (!BattleSkillActivation.ActivationHasRequirement(Context.ActiveSkillActivation, ActionPanelBattleLateDefeatPhase.RequirementName))
            {
                return false;
            }

            return DefeatedCreature.Creature.ListActiveSkill.Contains(Context.ActiveSkillSource) && Context.ActiveSkillSource.CurrentSkillLevel.ListActivation.Contains(Context.ActiveSkillActivation);
        }

        private void QueueReturnAnimation(SorcererStreetBattleContext Context, BattleCreatureInfo DefeatedCreature)
        {
            if (_BattleAnimation.Length > 0)
            {
                Context.AbilityPlayback.QueueBattleAnimation(DefeatedCreature, _BattleAnimation);
            }
        }

        protected override BaseEffect DoCopy()
        {
            ReturnDefeatedCreatureToHandEffect NewEffect = new ReturnDefeatedCreatureToHandEffect(Params);

            NewEffect._BattleAnimation = _BattleAnimation;
            NewEffect._LeftAnimation = _LeftAnimation;
            NewEffect._RightAnimation = _RightAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReturnDefeatedCreatureToHandEffect SourceEffect = (ReturnDefeatedCreatureToHandEffect)Copy;

            _BattleAnimation = SourceEffect._BattleAnimation;
            _LeftAnimation = SourceEffect._LeftAnimation;
            _RightAnimation = SourceEffect._RightAnimation;
        }

        #region Properties

        [Category("Animation")]
        [Description("The animation played on the defeated creature when its return is attempted. Leave empty to play none.")]
        [DefaultValue("")]
        public string BattleAnimation
        {
            get
            {
                return _BattleAnimation;
            }
            set
            {
                _BattleAnimation = value;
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
