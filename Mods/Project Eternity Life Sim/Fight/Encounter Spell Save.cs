using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell one creature saves against: its save is rolled with the reactions to it (DefensiveSave), then the creatures of the fight are asked about the damage
    /// it would deal, its damage and conditions are applied to the creature that takes the outcome, and to each creature that shares it, the creatures are asked
    /// about the damage each took (EncounterAfterDamage), and what the reactions do afterwards follows. A spell counteracted before the save does nothing.
    /// </summary>
    public sealed class EncounterSpellSave : EncounterSequence
    {
        public enum Stages { StartSave, WaitForSave, OfferDamageReactions, PlayFollowUps }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter SpellUser;
        private readonly PlayerCharacter Target;
        // What the log says first: the spell user casting the spell, or the spell reaching the creature again.
        private readonly CombatLogLine OpeningLine;
        private readonly string SpellName;
        private readonly StrikeRoll Roll;
        private readonly int Natural;
        private readonly DamageReactions Reactions;
        private Stages Stage;
        private DefensiveSave SpellSave;
        private Dictionary<string, int> DicDamageByType;
        private Dictionary<string, int> DicSavedDamage;
        private EncounterDamageReactionOffer DamageReactionOffer;
        private readonly List<EncounterSequence> ListFollowUpSequence;
        private int NextFollowUpIndex;

        public EncounterSpellSave(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target, CombatLogLine OpeningLine, string SpellName, StrikeRoll Roll, int Natural)
        {
            this.Fight = Fight;
            this.SpellUser = SpellUser;
            this.Target = Target;
            this.OpeningLine = OpeningLine;
            this.SpellName = SpellName;
            this.Roll = Roll;
            this.Natural = Natural;
            Reactions = new DamageReactions();
            ListFollowUpSequence = new List<EncounterSequence>();
            Stage = Stages.StartSave;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.StartSave)
            {
                string IgnoredTraitName = EffectImmunity.GetIgnoredTraitName(Target, Roll.ListSpellTraitPath, Roll.Packets);
                if (IgnoredTraitName.Length > 0)
                {
                    Fight.Report(OpeningLine);
                    EffectImmunity.ReportIgnoredEffect(Fight, Target, IgnoredTraitName);
                    IsComplete = true;
                    return;
                }

                List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
                ListTarget.Add(Target);
                SaveEffect SpellEffect = Fight.Spells.CreateSpellSaveEffect(SpellUser, SpellName, Roll, ListTarget, Reactions);
                SpellSave = Fight.Spells.RollSpellSave(SpellEffect, Target, Roll, Natural);
                Stage = Stages.WaitForSave;
            }

            if (Stage == Stages.WaitForSave)
            {
                if (!SpellSave.HasResult())
                {
                    return;
                }

                if (SpellSave.IsNegated())
                {
                    IsComplete = true;
                    return;
                }

                DicDamageByType = Fight.Spells.RollSpellSaveDamage(Roll);
                DicSavedDamage = Fight.Spells.GetSavedDamageByType(Roll, SpellSave.GetResult(), DicDamageByType, Target);
                List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
                ListTarget.Add(Target);
                DamageEvent WouldTakeDamage = new DamageEvent(SpellUser, ListTarget, LifeSimDamageContext.DamageKinds.Spell, DicSavedDamage, Roll, Roll.Save + " save", Reactions);
                DamageReactionOffer = new EncounterDamageReactionOffer(Fight, EncounterDamageReactionOffer.DamageMoments.WouldTakeDamage, WouldTakeDamage);
                Stage = Stages.OfferDamageReactions;
            }

            if (Stage == Stages.OfferDamageReactions)
            {
                DamageReactionOffer.PlayStages();
                if (!DamageReactionOffer.IsComplete)
                {
                    return;
                }

                Fight.Report(OpeningLine);
                Fight.LastDamage = Fight.Spells.ApplySpellSave(SpellUser, SpellSave, Roll, DicSavedDamage, Reactions);
                StrikeDegree Degree = SpellSave.GetResult().Degree;
                AddAfterDamage(SpellSave.GetAffectedCreature(), Target, Fight.LastDamage, Degree);
                foreach (PlayerCharacter SharingCreature in SpellSave.GetSharingCreatures())
                {
                    AddAfterDamage(SharingCreature, SharingCreature, Fight.Spells.ApplySharedSpellSave(SpellUser, SharingCreature, SpellSave, Roll, DicDamageByType, Reactions), Degree);
                }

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

        // The creatures of the fight are asked about the damage the creature took, once it took some. DefendedCreature: the creature whose defenses the damage went
        // through, the target for a creature that took the outcome in its place.
        private void AddAfterDamage(PlayerCharacter DamagedCreature, PlayerCharacter DefendedCreature, int DamageTaken, StrikeDegree Degree)
        {
            if (DamageTaken <= 0)
            {
                return;
            }

            DamageEvent TakenDamage = new DamageEvent(SpellUser, DamagedCreature, LifeSimDamageContext.DamageKinds.Spell, DicSavedDamage, Roll, Roll.Save + " save", Reactions,
                Reactions.GetDamageTakenByType(DefendedCreature), DamageTaken, FightRoll.GetSpellPersistentTypes(Roll, Degree, "CriticalFailure"));
            ListFollowUpSequence.Add(new EncounterAfterDamage(Fight, TakenDamage));
        }
    }
}
