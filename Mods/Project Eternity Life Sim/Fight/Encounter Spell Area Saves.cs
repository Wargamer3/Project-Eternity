using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell that affects every creature of an area, or several creatures it targets. The damage is rolled once and each creature rolls its own save against it,
    /// one after the other; once a creature's save has its result, the creatures of the fight are asked about the damage it would take. The reactions used against
    /// the spell's damage hold for every creature it damages, as one that protects several of them. Once every creature took its damage, the creatures are asked
    /// about the damage each took, in a random order, as damage dealt to several creatures at once (EncounterAfterDamage). A target without an area needs the flat
    /// check against its concealment. Every save is against one effect (SaveEffect), so a reaction to one creature's save can help the others: a counteract of the spell
    /// before a save stops it for every creature still to save.
    /// </summary>
    public sealed class EncounterSpellAreaSaves : EncounterSequence
    {
        public enum Stages { StartSave, WaitForSave, WaitForLinkedSave, OfferDamageReactions, PlayFollowUps }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter SpellUser;
        private readonly CombatLogLine OpeningLine;
        private readonly string SpellName;
        private readonly StrikeRoll Roll;
        private readonly SpellDamageArea DamageArea;
        private readonly Dictionary<string, int> DicDamageByType;
        private readonly Dictionary<PlayerCharacter, SpellCreatureRoll> DicRollByCreature;
        private readonly List<PlayerCharacter> ListAreaTarget;
        private Stages Stage;
        private int Natural;
        private int NextTargetIndex;
        private PlayerCharacter SaveTarget;
        private DefensiveSave SpellSave;
        // The saves already rolled for the creatures that share their failed saves with one that saved before them.
        private readonly Dictionary<PlayerCharacter, DefensiveSave> DicLinkedSaveByCreature;
        private DefensiveSave LinkedSave;
        private int TotalDamage;
        private readonly DamageReactions Reactions;
        private readonly SaveEffect SpellEffect;
        private Dictionary<string, int> DicSavedDamage;
        private EncounterDamageReactionOffer DamageReactionOffer;
        private readonly List<EncounterSequence> ListFollowUpSequence;
        private int NextFollowUpIndex;

        public EncounterSpellAreaSaves(Skirmish Fight, PlayerCharacter SpellUser, CombatLogLine OpeningLine, string SpellName, StrikeRoll Roll, SpellDamageArea DamageArea,
            Dictionary<string, int> DicDamageByType, List<PlayerCharacter> ListAreaTarget, Dictionary<PlayerCharacter, SpellCreatureRoll> DicRollByCreature, int Natural)
        {
            this.DicRollByCreature = DicRollByCreature;
            this.Fight = Fight;
            this.SpellUser = SpellUser;
            this.OpeningLine = OpeningLine;
            this.SpellName = SpellName;
            this.Roll = Roll;
            this.DamageArea = DamageArea;
            this.DicDamageByType = DicDamageByType;
            this.ListAreaTarget = GetSaveOrder(ListAreaTarget, Roll.SpellOutcome.StopsAtCriticalSuccess);
            this.Natural = Natural;
            Reactions = new DamageReactions();
            SpellEffect = Fight.Spells.CreateSpellSaveEffect(SpellUser, SpellName, Roll, ListAreaTarget, Reactions);
            ListFollowUpSequence = new List<EncounterSequence>();
            DicLinkedSaveByCreature = new Dictionary<PlayerCharacter, DefensiveSave>();
            Stage = Stages.StartSave;
        }

        // The creatures whose reaction to their save can help or spare the others save first, but for a spell that goes from one creature to the next.
        private static List<PlayerCharacter> GetSaveOrder(List<PlayerCharacter> ListAreaTarget, bool KeepsOrder)
        {
            if (KeepsOrder)
            {
                return new List<PlayerCharacter>(ListAreaTarget);
            }

            List<PlayerCharacter> ListOrderedTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter AreaTarget in ListAreaTarget)
            {
                if (AreaTarget.Combat.SavesFirstInAreas)
                {
                    ListOrderedTarget.Add(AreaTarget);
                }
            }

            foreach (PlayerCharacter AreaTarget in ListAreaTarget)
            {
                if (!AreaTarget.Combat.SavesFirstInAreas)
                {
                    ListOrderedTarget.Add(AreaTarget);
                }
            }

            return ListOrderedTarget;
        }

        public override void PlayStages()
        {
            while (Stage != Stages.PlayFollowUps)
            {
                if (Stage == Stages.StartSave)
                {
                    StartNextSave();
                }

                if (Stage == Stages.WaitForSave)
                {
                    if (!SpellSave.HasResult())
                    {
                        return;
                    }

                    if (SpellSave.IsNegated())
                    {
                        Stage = Stages.StartSave;
                        continue;
                    }

                    StartLinkedSave();
                }

                if (Stage == Stages.WaitForLinkedSave)
                {
                    if (!LinkedSave.HasResult())
                    {
                        return;
                    }

                    if (!LinkedSave.IsNegated())
                    {
                        SpellSave.ShareFailure(LinkedSave);
                    }

                    StartDamageReactions();
                }

                if (Stage == Stages.OfferDamageReactions)
                {
                    DamageReactionOffer.PlayStages();
                    if (!DamageReactionOffer.IsComplete)
                    {
                        return;
                    }

                    int TargetDamage = Fight.Spells.ApplyAreaSpellSave(SpellUser, SpellSave, GetRoll(), DicSavedDamage, DamageArea, Reactions);
                    TotalDamage += TargetDamage;
                    AddAfterDamage(SpellSave.GetAffectedCreature(), SaveTarget, DicSavedDamage, TargetDamage);
                    foreach (PlayerCharacter SharingCreature in SpellSave.GetSharingCreatures())
                    {
                        int SharedDamage = Fight.Spells.ApplySharedSpellSave(SpellUser, SharingCreature, SpellSave, GetRoll(), GetRolledDamage(), Reactions);
                        TotalDamage += SharedDamage;
                        AddAfterDamage(SharingCreature, SharingCreature, Fight.Spells.GetSavedDamageByType(GetRoll(), SpellSave.GetResult(), GetRolledDamage(), SharingCreature), SharedDamage);
                    }

                    Stage = Stages.StartSave;
                }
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

            Fight.LastDamage = TotalDamage;
            IsComplete = true;
        }

        // Once every creature took its damage, the creatures of the fight are asked about the damage this one took, in a random order. DefendedCreature: the creature
        // whose defenses the damage went through, the target for a creature that took the outcome in its place.
        private void AddAfterDamage(PlayerCharacter DamagedCreature, PlayerCharacter DefendedCreature, Dictionary<string, int> DicDamageDealtByType, int DamageTaken)
        {
            if (DamageTaken <= 0)
            {
                return;
            }

            StrikeDegree Degree = SpellSave.GetResult().Degree;
            DamageEvent TakenDamage = new DamageEvent(SpellUser, DamagedCreature, LifeSimDamageContext.DamageKinds.Spell, DicDamageDealtByType, GetRoll(), SpellName, Reactions,
                Reactions.GetDamageTakenByType(DefendedCreature), DamageTaken, FightRoll.GetSpellPersistentTypes(GetRoll(), Degree, "CriticalFailure"));
            ListFollowUpSequence.Insert(RandomHelper.Next(ListFollowUpSequence.Count + 1), new EncounterAfterDamage(Fight, TakenDamage));
        }

        // The creatures of the fight are asked about the damage the creature would take, the creature first among those the spell threatens.
        private void StartDamageReactions()
        {
            DicSavedDamage = Fight.Spells.GetSavedDamageByType(GetRoll(), SpellSave.GetResult(), GetRolledDamage(), SaveTarget);
            List<PlayerCharacter> ListThreatenedCreature = new List<PlayerCharacter>();
            ListThreatenedCreature.Add(SaveTarget);
            foreach (PlayerCharacter AreaTarget in ListAreaTarget)
            {
                if (AreaTarget != SaveTarget)
                {
                    ListThreatenedCreature.Add(AreaTarget);
                }
            }

            DamageEvent WouldTakeDamage = new DamageEvent(SpellUser, ListThreatenedCreature, LifeSimDamageContext.DamageKinds.Spell, DicSavedDamage, GetRoll(), SpellName, Reactions);
            DamageReactionOffer = new EncounterDamageReactionOffer(Fight, EncounterDamageReactionOffer.DamageMoments.WouldTakeDamage, WouldTakeDamage);
            Stage = Stages.OfferDamageReactions;
        }

        private void StartNextSave()
        {
            if (NextTargetIndex == 0)
            {
                // The cast first, each target's save under it.
                Fight.Report(OpeningLine);
            }
            // A spell counteracted before a save affects no creature still to save, and one that jumps from creature to creature can stop at the last one.
            if (NextTargetIndex >= ListAreaTarget.Count || SpellEffect.Spell.Counteracted || HasStopped())
            {
                ListFollowUpSequence.AddRange(Reactions.ListFollowUpSequence);
                Stage = Stages.PlayFollowUps;
                return;
            }

            SaveTarget = ListAreaTarget[NextTargetIndex];
            NextTargetIndex++;
            if (SpellEffect.Reactions.SparesCreature(SaveTarget))
            {
                return;
            }

            string IgnoredTraitName = EffectImmunity.GetIgnoredTraitName(SaveTarget, GetRoll().ListSpellTraitPath, GetRoll().Packets);
            if (IgnoredTraitName.Length > 0)
            {
                EffectImmunity.ReportIgnoredEffect(Fight, SaveTarget, IgnoredTraitName);
                return;
            }
            if (DamageArea == null && SaveTarget != SpellUser && FightRoll.FailsFlatCheck(Fight, SpellUser, SaveTarget))
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" cast a spell at ").AddCombatant(SaveTarget).AddText(": ").AddCondition("flat check failed").AddText("."));
                return;
            }

            Stage = Stages.WaitForSave;
            if (DicLinkedSaveByCreature.Remove(SaveTarget, out DefensiveSave RolledSave))
            {
                SpellSave = RolledSave;
                return;
            }

            SpellSave = Fight.Spells.RollSpellSave(SpellEffect, SaveTarget, GetRoll(), Natural);
            Natural = RandomHelper.Next(20) + 1;
        }

        // A creature still to save that shares its failed saves with this one rolls its save now, before either of them suffers the effect.
        private void StartLinkedSave()
        {
            PlayerCharacter LinkedCreature = SaveTarget.ActiveSpells.GetFailedSavePartner(ListAreaTarget);
            bool IsStillToSave = LinkedCreature != null && ListAreaTarget.IndexOf(LinkedCreature) >= NextTargetIndex && !SpellEffect.Reactions.SparesCreature(LinkedCreature);
            if (!IsStillToSave || EffectImmunity.GetIgnoredTraitName(LinkedCreature, GetRoll().ListSpellTraitPath, GetRoll().Packets).Length > 0)
            {
                StartDamageReactions();
                return;
            }

            LinkedSave = Fight.Spells.RollSpellSave(SpellEffect, LinkedCreature, GetRoll(), Natural);
            Natural = RandomHelper.Next(20) + 1;
            DicLinkedSaveByCreature.Add(LinkedCreature, LinkedSave);
            Stage = Stages.WaitForLinkedSave;
        }

        private bool HasStopped()
        {
            return Roll.SpellOutcome.StopsAtCriticalSuccess && SpellSave != null && SpellSave.HasResult() && !SpellSave.IsNegated()
                && SpellSave.GetResult().Degree == StrikeDegree.CriticalSuccess;
        }

        // The roll and the damage by type of the creature that saves: its own when the spell does something more to it, or those of every creature.
        private StrikeRoll GetRoll()
        {
            SpellCreatureRoll CreatureRoll;
            if (DicRollByCreature.TryGetValue(SaveTarget, out CreatureRoll))
            {
                return CreatureRoll.Roll;
            }

            return Roll;
        }

        private Dictionary<string, int> GetRolledDamage()
        {
            SpellCreatureRoll CreatureRoll;
            if (DicRollByCreature.TryGetValue(SaveTarget, out CreatureRoll))
            {
                return CreatureRoll.DicDamageByType;
            }

            return DicDamageByType;
        }
    }
}
