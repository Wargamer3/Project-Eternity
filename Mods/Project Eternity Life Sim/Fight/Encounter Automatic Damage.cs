using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The damage a spell or a weapon deals without an attack roll or a save, such as Force Barrage or the arc of a shock weapon: the creatures of the fight are asked about it, then it is applied against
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
        // What the damage comes with against the target's defenses, such as the types whose resistance it ignores.
        private readonly StrikeRoll DamageRoll;
        private readonly LifeSimDamageContext.DamageKinds DamageKind;
        private readonly DamageReactions Reactions;
        private readonly EncounterDamageReactionOffer DamageReactionOffer;
        private readonly PlayerCharacter SpellUser;
        private readonly string SpellName;
        private readonly List<EncounterSequence> ListFollowUpSequence;
        private Stages Stage;
        private int NextFollowUpIndex;

        public EncounterAutomaticDamage(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target, string SpellName, CombatLogLine OpeningLine,
            Dictionary<string, int> DicDamageByType, bool Nonlethal, StrikeRoll DamageRoll)
        {
            this.Fight = Fight;
            this.SpellUser = SpellUser;
            this.SpellName = SpellName;
            this.Target = Target;
            this.OpeningLine = OpeningLine;
            this.DicDamageByType = DicDamageByType;
            this.Nonlethal = Nonlethal;
            this.DamageRoll = DamageRoll;
            DamageKind = LifeSimDamageContext.DamageKinds.Strike;
            if (DamageRoll.DealsSpellDamage)
            {
                DamageKind = LifeSimDamageContext.DamageKinds.Spell;
            }

            Reactions = new DamageReactions();
            ListFollowUpSequence = new List<EncounterSequence>();
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Target);
            DamageEvent WouldTakeDamage = new DamageEvent(SpellUser, ListTarget, DamageKind, DicDamageByType, DamageRoll, SpellName, Reactions);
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

                int DamageTaken = Fight.Spells.ApplyAutomaticDamage(Target, OpeningLine, DicDamageByType, Nonlethal, DamageRoll, Reactions);
                if (DamageTaken > 0)
                {
                    SpellUser.Combat.NoteHurt(Target);
                }

                ListFollowUpSequence.Add(new EncounterAfterDamage(Fight, new DamageEvent(SpellUser, Target, DamageKind, DicDamageByType, DamageRoll, SpellName, Reactions,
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
