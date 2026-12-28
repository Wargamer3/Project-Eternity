using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell that killed nobody turns back: its user uses an action on itself and on every creature of the area the action can target.
    public sealed class SpellBacklashFollowUp : SpellFollowUp
    {
        private readonly string ActionPath;

        public SpellBacklashFollowUp(string ActionPath)
        {
            this.ActionPath = ActionPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (ReachedCreature.CurrentHP <= 0)
                {
                    return new EncounterOrderedSequences(ListSequence);
                }
            }

            // Whether the action can target a creature is prepared as a cast of its own, while the spell is still the one being cast.
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            PlayerCharacter SpellUser = LastingSpell.SpellUser;
            SpellDamageArea CastArea = LastingSpell.CastArea;
            int CastRank = SpellCastContext.CastRank;
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            foreach (PlayerCharacter Body in new List<PlayerCharacter>(Fight.Bodies))
            {
                CastableSpell Backlash = new CastableSpell(SpellUser, new Spell(ActionPath), string.Empty, null, CastRank, false);
                Backlash.FollowedSpell = LastingSpell;
                bool IsCaught = Body != SpellUser && Body.CurrentHP > 0 && CastArea != null && CastArea.Contains(Body) && Backlash.CanTarget(Fight, Body, 0);
                if (Body == SpellUser || IsCaught)
                {
                    ListSequence.Add(new EncounterFollowUpAction(Fight, Backlash, Body));
                }
            }

            SpellCasts.EndNestedCast();
            return new EncounterOrderedSequences(ListSequence);
        }
    }
}
