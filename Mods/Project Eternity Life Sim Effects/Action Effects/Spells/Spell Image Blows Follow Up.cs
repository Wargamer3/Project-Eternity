using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each image of the spell hurts one foe beside it, without a roll: the one with the fewest Hit Points left.
    public sealed class SpellImageBlowsFollowUp : SpellFollowUp
    {
        // They hurry: they move one after the other.
        private const float Pace = 2.5f;
        // How many of them reach a foe in an average fight, for the computer.
        private const int AIBlowCount = 3;

        private readonly int DiceCount;
        private readonly int DieFaces;
        private readonly string DamageType;
        private readonly int MoveFeet;

        public SpellImageBlowsFollowUp(int DiceCount, int DieFaces, string DamageType, int MoveFeet)
        {
            this.DiceCount = DiceCount;
            this.DieFaces = DieFaces;
            this.DamageType = DamageType;
            this.MoveFeet = MoveFeet;
        }

        public override int GetAIDamage(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            return DiceCount * (DieFaces + 1) / 2 * AIBlowCount;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell CallingSpell = SpellCastContext.LastingSpell;
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            if (MoveFeet > 0)
            {
                ListSequence.Add(new EncounterGrantedMoves(CallingSpell.SpellUser.Combat.CombatEncounter, GetMoves(Fight, CallingSpell)));
            }

            ListSequence.Add(new EncounterImageBlows(Fight, CallingSpell, DiceCount, DieFaces, DamageType));
            return new EncounterOrderedSequences(ListSequence);
        }

        // Each image that has no foe beside it goes toward the nearest one.
        private List<GrantedMove> GetMoves(Skirmish Fight, ActiveSpell CallingSpell)
        {
            GrantedMoveRules MoveRules = new GrantedMoveRules();
            MoveRules.Mover = GrantedMoveRules.Movers.Images;
            MoveRules.AllowedMoves = GrantedMoveRules.Moves.Stride;
            MoveRules.Distance = GrantedMoveRules.Distances.Feet;
            MoveRules.DistanceFeet = MoveFeet;
            MoveRules.Destination = GrantedMoveRules.Destinations.TowardNearestEnemy;
            MoveRules.ProvokesReactions = false;
            MoveRules.Pace = Pace;
            List<GrantedMove> ListMove = new List<GrantedMove>();
            foreach (PlayerCharacter Image in CallingSpell.ListSummoned)
            {
                if (Image.CurrentHP > 0 && EncounterImageBlows.GetVictim(Fight, Image) == null)
                {
                    ListMove.Add(new GrantedMove(Image, CallingSpell, null, null, null, null, MoveRules));
                }
            }

            return ListMove;
        }
    }
}
