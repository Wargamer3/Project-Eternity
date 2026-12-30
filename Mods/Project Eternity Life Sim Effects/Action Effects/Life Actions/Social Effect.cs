using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A social exchange with the character the activation context targets.
    /// </summary>
    public class SocialEffect : ActionEffect
    {
        public const string SocialEffectName = "Social";

        private SocialKind _Kind;
        private string _RefusalLines = string.Empty;

        public SocialEffect()
            : base(SocialEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_Kind));
            BW.Write(_RefusalLines);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            SocialEffect LoadedEffect = new SocialEffect();

            LoadedEffect._Kind = (SocialKind)BR.ReadByte();
            LoadedEffect._RefusalLines = BR.ReadString();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        // Cuddling and going further need an intimate bond and a shared bed.
        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            PlayerCharacter User = ActivationContext.User;
            PlayerCharacter MetCharacter = ActivationContext.Target;
            if (!SocialStep.CanMeet(User, MetCharacter))
            {
                return false;
            }

            if (_Kind != SocialKind.Cuddle && _Kind != SocialKind.More)
            {
                return true;
            }

            if (!CharacterRelationship.IsIntimate(User.RelationshipWith(MetCharacter)))
            {
                return false;
            }

            MapInfo.PieceSelection NearbyPieces = User.SharedMapContex.CurrentMapInfo.SelectPieces(User.Position);

            return NearbyPieces != null && FurnitureUse.SharingBed(User, MetCharacter, NearbyPieces.Furniture);
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            PlayerCharacter User = ActivationContext.User;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();

            if (!LifePlan.AppendMeetingTravel(User, ActivationContext.Target, ListStep))
            {
                return;
            }

            ActivationContext.ListPlannedStep = ListStep;
            foreach (ActionEffect ActiveEffect in ActionToExecute.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            User.Orders.GiveOrder(ActionToExecute.Name, StanceSequence.Splice(User.Movement.CurrentPose, ListStep));
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;

            if (AttitudeRules.GetAttitude(ActivationContext.Target, ActivationContext.User) <= Attitudes.Unfriendly)
            {
                ActivationContext.ListPlannedStep.Add(new RefusedTalkStep(ActivationContext.User, ActivationContext.Target, _RefusalLines));
                return;
            }

            ActivationContext.ListPlannedStep.Add(new SocialStep(ActivationContext.User, ActivationContext.Target, _Kind));
        }

        #region Properties

        [Category("Social")]
        [Description("The kind of exchange the two characters have.")]
        [DefaultValue(SocialKind.Talk)]
        public SocialKind Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
            }
        }

        [Category("Social")]
        [Description("What someone unfriendly or hostile answers instead, one of the lines separated by |. Empty for nothing.")]
        [DefaultValue("")]
        public string RefusalLines
        {
            get
            {
                return _RefusalLines;
            }
            set
            {
                _RefusalLines = value;
            }
        }

        #endregion
    }
}
