using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The damage a spell deals without an attack roll or a save, such as Force Barrage: the creatures of the fight are asked about it, then it is applied against
    /// the target's defenses and their reactions, and what the reactions do afterwards follows.
    /// </summary>
    public sealed class EncounterAutomaticDamage : EncounterSequence
    {
        public enum Stages { OfferDamageReactions, PlayFollowUps }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter Target;
        private readonly CombatLogLine OpeningLine;
        private readonly Dictionary<string, int> DicDamageByType;
        private readonly bool Nonlethal;
        private readonly DamageReactions Reactions;
        private readonly EncounterDamageReactionOffer DamageReactionOffer;
        private Stages Stage;
        private int NextFollowUpIndex;

        public EncounterAutomaticDamage(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target, string SpellName, CombatLogLine OpeningLine,
            Dictionary<string, int> DicDamageByType, bool Nonlethal)
        {
            this.Fight = Fight;
            this.Target = Target;
            this.OpeningLine = OpeningLine;
            this.DicDamageByType = DicDamageByType;
            this.Nonlethal = Nonlethal;
            Reactions = new DamageReactions();
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Target);
            DamageReactionOffer = new EncounterDamageReactionOffer(Fight, SpellUser, ListTarget, DicDamageByType, null, SpellName, Reactions);
            Stage = Stages.OfferDamageReactions;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferDamageReactions)
            {
                DamageReactionOffer.PlayStages();
                if (!DamageReactionOffer.IsComplete)
                {
                    return;
                }

                Fight.Spells.ApplyAutomaticDamage(Target, OpeningLine, DicDamageByType, Nonlethal, Reactions);
                Stage = Stages.PlayFollowUps;
            }

            while (NextFollowUpIndex < Reactions.ListFollowUpSequence.Count)
            {
                EncounterSequence FollowUpSequence = Reactions.ListFollowUpSequence[NextFollowUpIndex];
                FollowUpSequence.PlayStages();
                if (!FollowUpSequence.IsComplete)
                {
                    return;
                }

                NextFollowUpIndex++;
            }

            IsComplete = true;
        }
    }
}
