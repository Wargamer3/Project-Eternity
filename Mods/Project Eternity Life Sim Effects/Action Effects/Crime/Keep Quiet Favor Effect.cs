using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A witness forgets what they saw the speaker do.
    /// </summary>
    public sealed class KeepQuietFavorEffect : FavorEffect
    {
        public const string KeepQuietFavorEffectName = "Keep Quiet Favor";

        public KeepQuietFavorEffect()
            : base(KeepQuietFavorEffectName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            KeepQuietFavorEffect LoadedEffect = new KeepQuietFavorEffect();
            LoadedEffect.ReadFavor(BR);
            return LoadedEffect;
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            TownPerson Witness = WorkSchedule.GetPerson(Params.ActivationContext.Target);
            return Witness != null && TownLife.Book.Crimes.HasReport(Witness.Id);
        }

        public override void ActivateAutomatedAction()
        {
            TownLife.Book.Crimes.Silence(Params.ActivationContext.Target.TownPersonId);
        }
    }
}
