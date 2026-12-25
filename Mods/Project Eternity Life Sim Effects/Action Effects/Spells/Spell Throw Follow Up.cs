using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell throws the creatures whose result matches, one after the other.
    public sealed class SpellThrowFollowUp : SpellFollowUp
    {
        private const int StepFeet = 5;

        private readonly string When;
        private readonly int DistanceFeet;
        private readonly int DieFaces;
        private readonly int FeetPerDie;

        public SpellThrowFollowUp(string When, int DistanceFeet, int DieFaces, int FeetPerDie)
        {
            this.When = When;
            this.DistanceFeet = DistanceFeet;
            this.DieFaces = DieFaces;
            this.FeetPerDie = FeetPerDie;
        }

        public override int GetAIDamage(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            if (!FightRoll.ConditionMatches(When, Degree))
            {
                return 0;
            }

            int MovedFeet = SpellUser.Combat.CombatEncounter.GetAIPushSteps(SpellUser, Creature, DistanceFeet / StepFeet, PracticeMath.ToUnits(StepFeet)) * StepFeet;
            if (MovedFeet == 0)
            {
                return 0;
            }

            return Math.Max(0, SpellUser.STR + MovedFeet / FeetPerDie * (DieFaces + 1) / 2);
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (LastingSpell.HasSaveResult(ReachedCreature, When))
                {
                    ListSequence.Add(new EncounterCreatureThrow(Fight, LastingSpell.SpellUser, ReachedCreature, DistanceFeet, DieFaces, FeetPerDie));
                }
            }

            return new EncounterOrderedSequences(ListSequence);
        }
    }
}
