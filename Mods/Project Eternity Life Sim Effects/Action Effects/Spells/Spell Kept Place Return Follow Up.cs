using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the action is back at once in the place the spell that grants the action keeps, when it is near enough and nothing takes that place.
    public sealed class SpellKeptPlaceReturnFollowUp : SpellFollowUp
    {
        private readonly int RangeFeet;

        public SpellKeptPlaceReturnFollowUp(int RangeFeet)
        {
            this.RangeFeet = RangeFeet;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            PlayerCharacter SpellUser = LastingSpell.SpellUser;
            ActiveSpell GrantingSpell = LastingSpell.SourceCastableSpell.GrantingSpell;
            if (GrantingSpell != null && GrantingSpell.KeptPlace != null)
            {
                Return(Fight, SpellUser, GrantingSpell.KeptPlace.GetPointFor(SpellUser), LastingSpell);
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        private void Return(Skirmish Fight, PlayerCharacter SpellUser, Vector3 Place, ActiveSpell ReturningSpell)
        {
            bool IsNear = Vector3.Distance(SpellUser.Position, Place) <= PracticeMath.ToUnits(RangeFeet);
            bool IsFree = Fight.Spells.IsSpaceFree(Place, CombatFrame.FrameOf(SpellUser), SpellUser, new List<PlayerCharacter>());
            if (!IsNear || !IsFree)
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" can't go back there: the place is too far or taken."));
                return;
            }

            GrantedTeleport.Teleport(SpellUser.Combat.CombatEncounter, SpellUser, Place, ReturningSpell);
        }
    }
}
