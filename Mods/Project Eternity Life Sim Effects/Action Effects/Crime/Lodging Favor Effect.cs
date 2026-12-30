using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The person opens their home to the speaker: nobody there takes them for an intruder.
    /// </summary>
    public sealed class LodgingFavorEffect : FavorEffect
    {
        public const string LodgingFavorEffectName = "Lodging Favor";

        public LodgingFavorEffect()
            : base(LodgingFavorEffectName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            LodgingFavorEffect LoadedEffect = new LodgingFavorEffect();
            LoadedEffect.ReadFavor(BR);
            return LoadedEffect;
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Host = Params.ActivationContext.Target;
            return HomeWalk.HasHome(Host) && !Params.ActivationContext.User.Lodging.IsWelcomeAt(WorkSchedule.GetPerson(Host).HomeLotId);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            ActivationContext.User.Lodging.Receive(WorkSchedule.GetPerson(ActivationContext.Target).HomeLotId, ActivationContext.FavorTerms.Hours);
        }
    }
}
