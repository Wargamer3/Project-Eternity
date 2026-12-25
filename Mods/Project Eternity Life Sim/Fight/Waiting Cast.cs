using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell that was cast but waits, as one sown in the ground, until a creature comes near. It isn't saved: the spell is lost with the session.
    public sealed class WaitingCast
    {
        private readonly CastableSpell WaitingSpell;
        private readonly int CastRank;
        private readonly int ActionsSpent;

        public WaitingCast(CastableSpell WaitingSpell, int CastRank, int ActionsSpent)
        {
            this.WaitingSpell = WaitingSpell;
            this.CastRank = CastRank;
            this.ActionsSpent = ActionsSpent;
        }

        // The spell takes effect on the creature that came near.
        public void Release(Skirmish Fight, PlayerCharacter EnteringCreature)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(EnteringCreature);
            WaitingSpell.Release(Fight, ListTarget, CastRank, ActionsSpent);
        }
    }
}
