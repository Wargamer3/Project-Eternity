using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The damage a spell deals without an attack roll or a save, such as Force Barrage: the creatures of the fight are asked about it, then it is applied against
    /// the target's defenses and their reactions, the creatures are asked about the damage it took (EncounterAfterDamage), and what the reactions do afterwards follows.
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
        private readonly PlayerCharacter SpellUser;
        private readonly string SpellName;
        private readonly List<EncounterSequence> ListFollowUpSequence;
        private Stages Stage;
        private int NextFollowUpIndex;

        public EncounterAutomaticDamage(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target, string SpellName, CombatLogLine OpeningLine,
            Dictionary<string, int> DicDamageByType, bool Nonlethal)
        {
            this.Fight = Fight;
            this.SpellUser = SpellUser;
            this.SpellName = SpellName;
            this.Target = Target;
            this.OpeningLine = OpeningLine;
            this.DicDamageByType = DicDamageByType;
            this.Nonlethal = Nonlethal;
            Reactions = new DamageReactions();
            ListFollowUpSequence = new List<EncounterSequence>();
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Target);
            DamageEvent WouldTakeDamage = new DamageEvent(SpellUser, ListTarget, LifeSimDamageContext.DamageKinds.Spell, DicDamageByType, null, SpellName, Reactions);
            DamageReactionOffer = new EncounterDamageReactionOffer(Fight, EncounterDamageReactionOffer.DamageMoments.WouldTakeDamage, WouldTakeDamage);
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

                int DamageTaken = Fight.Spells.ApplyAutomaticDamage(Target, OpeningLine, DicDamageByType, Nonlethal, Reactions);
                ListFollowUpSequence.Add(new EncounterAfterDamage(Fight, new DamageEvent(SpellUser, Target, LifeSimDamageContext.DamageKinds.Spell, DicDamageByType, null, SpellName, Reactions,
                    Reactions.GetDamageTakenByType(Target), DamageTaken, new List<string>())));
                ListFollowUpSequence.AddRange(Reactions.ListFollowUpSequence);
                Stage = Stages.PlayFollowUps;
            }

            if (!Reactions.AreHurtsTaken())
            {
                return;
            }

            while (NextFollowUpIndex < ListFollowUpSequence.Count)
            {
                EncounterSequence FollowUpSequence = ListFollowUpSequence[NextFollowUpIndex];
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
