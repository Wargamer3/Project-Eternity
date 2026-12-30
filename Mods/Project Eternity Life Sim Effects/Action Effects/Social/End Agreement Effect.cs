using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The user lets someone who agreed to something for them go. It takes no check.
    /// </summary>
    public sealed class EndAgreementEffect : ActionEffect
    {
        public const string EndAgreementEffectName = "End Agreement";

        public EndAgreementEffect()
            : base(EndAgreementEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EndAgreementEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter HelpingPerson = Params.ActivationContext.Target;
            return HelpingPerson != null && HelpingPerson.Agreement.IsOwedTo(Params.ActivationContext.User);
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            PlayerCharacter HelpingPerson = Params.ActivationContext.Target;
            if (Companions.IsHired(HelpingPerson))
            {
                Companions.Dismiss(HelpingPerson);
                return;
            }

            HelpingPerson.Agreement.End();
            Params.ActivationContext.User.Logs.AddLog(HelpingPerson.Name + " is free to go.");
        }

        public override void ActivateAutomatedAction()
        {
        }
    }
}
