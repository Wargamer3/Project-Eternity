using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Something the people of a town can tell: one of them when they are asked, or all of them to someone who spends hours to Gather Information.
    /// </summary>
    public abstract class InformationEffect : FavorEffect
    {
        protected InformationEffect(string EffectTypeName)
            : base(EffectTypeName)
        {
        }

        // The lines the asker learns. IsTrue: false for someone who gets it all wrong. None when there is nothing to know.
        public abstract List<string> GetNews(PlayerCharacter Asker, int Town, bool IsTrue);

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Asker = Params.ActivationContext.User;
            int Town = TownLife.GetTownAround(Asker);
            return Town >= 0 && GetNews(Asker, Town, true).Count > 0;
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            PlayerCharacter Asker = ActivationContext.User;
            foreach (string NewsLine in GetNews(Asker, TownLife.GetTownAround(Asker), ActivationContext.IsInformationTrue))
            {
                Asker.Logs.AddLog(NewsLine);
                TownLife.ShowMessage(Asker, NewsLine);
            }
        }
    }
}
