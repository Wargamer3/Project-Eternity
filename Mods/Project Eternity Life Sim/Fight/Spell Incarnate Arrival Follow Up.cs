using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The being the spell calls appears where the spell was aimed, and takes its first actions.
    public sealed class SpellIncarnateArrivalFollowUp : SpellFollowUp
    {
        private readonly IncarnateRules Rules;

        public SpellIncarnateArrivalFollowUp(IncarnateRules Rules)
        {
            this.Rules = Rules;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell CallingSpell = SpellCastContext.LastingSpell;
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(SpellCastContext.Target);
            Vector3 Point = CallingSpell.SourceCastableSpell.GetCastArea(ListTarget, SpellCastContext).Origin;
            IncarnateBeing.Call(CallingSpell.SpellUser.Combat.CombatEncounter, CallingSpell, Rules, Point);
            return new EncounterIncarnateActions(Fight, CallingSpell, Rules.ListArrivalPath, CallingSpell.Being.Body, false);
        }
    }
}
