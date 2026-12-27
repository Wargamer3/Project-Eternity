using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action a character can use several times for free, each time on one of several creatures, until it does anything else (FreeActionOffer).
    public sealed class RepeatedFreeAction
    {
        private readonly string CapabilityPath;
        private readonly List<PlayerCharacter> ListTarget;
        private int UsesLeft;

        public RepeatedFreeAction(string CapabilityPath, List<PlayerCharacter> ListTarget, int Uses)
        {
            this.CapabilityPath = CapabilityPath;
            this.ListTarget = new List<PlayerCharacter>(ListTarget);
            UsesLeft = Uses;
        }

        // The character can use the action on each creature from now on.
        public void Open(PlayerCharacter ActionUser)
        {
            if (UsesLeft <= 0)
            {
                return;
            }

            ActionUser.Combat.RepeatedFreeAction = this;
            foreach (PlayerCharacter Target in ListTarget)
            {
                // What is left of the last action on the creature comes first.
                if (Target.CurrentHP > 0 && !ActionUser.Combat.HasFreeActionOffer(CapabilityPath, Target))
                {
                    ActionUser.Combat.OfferFreeAction(new FreeActionOffer(CapabilityPath, Target, 0, 0, null));
                }
            }
        }

        // The character used the action once, which closed every offer.
        public void Use(PlayerCharacter ActionUser)
        {
            UsesLeft--;
            Open(ActionUser);
        }
    }
}
