using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Sustain whose cost is paid, of a spell that takes another of its options instead of acting again.
    public sealed class EncounterSpellOptionChange : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly ActiveSpell SustainedSpell;
        private readonly string Choice;
        // The rounds the change costs the spell, as one that loses its hold.
        private readonly int LostRounds;
        // The spell with its new option, and what its Sustain does then. Null until it changed.
        private ActiveSpell ChangedSpell;
        private readonly List<EncounterSequence> ListStartedSequence;
        private EncounterOrderedSequences FollowUps;

        public EncounterSpellOptionChange(Skirmish Fight, ActiveSpell SustainedSpell, string Choice)
            : this(Fight, SustainedSpell, Choice, 0)
        {
        }

        public EncounterSpellOptionChange(Skirmish Fight, ActiveSpell SustainedSpell, string Choice, int LostRounds)
        {
            this.LostRounds = LostRounds;
            this.Fight = Fight;
            this.SustainedSpell = SustainedSpell;
            this.Choice = Choice;
            ListStartedSequence = new List<EncounterSequence>();
        }

        private void ShortenChangedSpell()
        {
            ChangedSpell.RoundsLeft -= LostRounds;
            if (ChangedSpell.RoundsLeft <= 0)
            {
                ChangedSpell.SpellUser.ActiveSpells.EndSpell(ChangedSpell);
            }
        }

        public override void PlayStages()
        {
            if (ChangedSpell == null)
            {
                ChangedSpell = SustainedSpell.SourceCastableSpell.ChangeOptions(Fight, SustainedSpell, Choice);
                if (LostRounds > 0)
                {
                    ShortenChangedSpell();
                }

                if (ChangedSpell.RepeatsOnSustain && ChangedSpell.SpellUser.ActiveSpells.IsLasting(ChangedSpell))
                {
                    ChangedSpell.SourceCastableSpell.RepeatOnSustain(Fight, ChangedSpell, new SustainOrder(), ListStartedSequence);
                }
            }

            foreach (EncounterSequence StartedSequence in ListStartedSequence)
            {
                if (!StartedSequence.IsComplete)
                {
                    return;
                }
            }

            if (FollowUps == null)
            {
                FollowUps = ChangedSpell.SourceCastableSpell.CreateSustainFollowUps(Fight, ChangedSpell, new SustainOrder());
            }

            FollowUps.PlayStages();
            IsComplete = FollowUps.IsComplete;
        }
    }
}
