using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Pieces of the rules played one after the other, each once the one before it is over, as the creatures a spell lets Escape. Complete at once when there are none.
    /// </summary>
    public sealed class EncounterOrderedSequences : EncounterSequence
    {
        private readonly List<EncounterSequence> ListSequence;
        private int NextSequenceIndex;

        public EncounterOrderedSequences(List<EncounterSequence> ListSequence)
        {
            this.ListSequence = ListSequence;
        }

        public override void PlayStages()
        {
            while (NextSequenceIndex < ListSequence.Count)
            {
                EncounterSequence NextSequence = ListSequence[NextSequenceIndex];
                // One that something else plays can be over already.
                if (!NextSequence.IsComplete)
                {
                    NextSequence.PlayStages();
                    if (!NextSequence.IsComplete)
                    {
                        return;
                    }
                }

                NextSequenceIndex++;
            }

            IsComplete = true;
        }
    }
}
